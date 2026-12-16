using System.Drawing.Drawing2D;
using EduManager.Business;

namespace EduManager.UI;

internal sealed class BarChart : Control
{
    private readonly IReadOnlyList<ChartPoint> points;
    private readonly double maximum;
    private readonly string kind;
    private int hovered = -1;
    private bool Ring => kind == "GradeDistribution" && Width >= 315 && Height >= 122;
    private bool Attendance => kind is "WeeklyAttendance" or "Monthly";
    public BarChart(IReadOnlyList<ChartPoint> points, double maximum, string kind)
    {
        this.points = points;
        this.maximum = Math.Max(1, maximum);
        this.kind = kind;
        var tip = Ui.CreateTips();
        MouseLeave += (_, _) => { hovered = -1; Invalidate(); };
        MouseMove += (_, args) =>
        {
            if (points.Count == 0) return;
            var index = Ring ? DistributionHit(args.Location) : Math.Clamp((args.X - 4) * points.Count / Math.Max(1, Width - 8), 0, points.Count - 1);
            if (hovered == index) return;
            hovered = index;
            Invalidate();
            if (index < 0) { tip.SetToolTip(this, null); return; }
            var item = points[index];
            tip.SetToolTip(this, item.Label + "   ·   " + Ui.Display(double.IsNaN(item.Value) ? null : item.Value));
        };
        Disposed += (_, _) => tip.Dispose();
        DoubleBuffered = true;
        BackColor = Ui.Surface;
        AccessibleDescription = string.Join(", ", points.Select(x => $"{x.Label} {Ui.Display(double.IsNaN(x.Value) ? null : x.Value)}"));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 80 || Height < 60) return;
        if (points.All(x => double.IsNaN(x.Value)) || kind == "GradeDistribution" && points.Sum(x => x.Value) == 0)
        {
            TextRenderer.DrawText(e.Graphics, Ui.T("NoData"), Font, ClientRectangle, Ui.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            return;
        }
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Ring) { Distribution(g); return; }
        using var grid = new Pen(Ui.Border) { DashStyle = DashStyle.Dash };
        using var font = Ui.Font(8.2f);
        var top = font.Height + 6;
        var baseline = Height - font.Height - 10;
        var height = baseline - top;
        if (height <= 0) return;
        for (var i = 0; i < 4; i++)
        {
            var y = baseline - height * i / 3;
            g.DrawLine(grid, 4, y, Width - 5, y);
        }
        var step = (Width - 8f) / points.Count;
        for (var i = 0; i < points.Count; i++)
        {
            var item = points[i];
            var x = 4 + i * step;
            var valid = !double.IsNaN(item.Value);
            var fraction = valid ? Math.Clamp(item.Value / maximum, 0, 1) : 0;
            var barHeight = (float)(height * fraction);
            var barWidth = Math.Clamp(step * 0.49f, 8, 46);
            if (barHeight > 0)
            {
                using var column = Design.Rounded(new RectangleF(x + (step - barWidth) / 2, baseline - barHeight, barWidth, barHeight), 4);
                var ink = Attendance ? Design.Good : Ui.Accent;
                using var brush = new SolidBrush(hovered == i || i == points.Count - 1 ? ink : Design.Mix(ink, Ui.Surface, .23f));
                g.FillPath(brush, column);
            }
            var caption = item.Label;
            if (step < 90 && caption.Length > 7 && !caption.Contains('.'))
            {
                var words = caption.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                caption = words.Length > 1 ? Design.Initials(caption) : caption[..3];
            }
            if (step < 28 && i % (int)Math.Ceiling(32 / step) != 0) continue;
            TextRenderer.DrawText(g, caption, font, new Rectangle((int)x, baseline + 4, (int)step, font.Height + 5), Ui.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, valid ? Ui.Display(Math.Round(item.Value, step < 48 ? 0 : 1)) : "—", font,
                new Rectangle((int)x, baseline - (int)barHeight - top, (int)step, top), Ui.TextColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        }
    }

    private (int Diameter, int Left) RingLayout()
    {
        int diameter = Math.Min(Height - 12, Width * 38 / 100);
        int left = (Width - diameter - Math.Min(237, Width / 2)) / 3;
        return (diameter, left);
    }
    private int DistributionHit(Point mouse)
    {
        var (d, left) = RingLayout();
        if (mouse.X >= d + 2 * left) return Math.Min(points.Count - 1, mouse.Y * points.Count / Height);
        int x = mouse.X - left - d / 2;
        int y = mouse.Y - Height / 2;
        var radius = Math.Sqrt(x * x + y * y);
        if (radius < d / 2 - Math.Max(12, d / 8) || radius > d / 2 + 2) return -1;
        var fraction = (Math.Atan2(y, x) / (2 * Math.PI) + 1.25) % 1;
        double value = fraction * points.Sum(p => p.Value);
        for (int i = 0; i < points.Count; i++)
            if ((value -= points[i].Value) < 0) return i;
        return -1;
    }

    private void Distribution(Graphics g)
    {
        var colors = new[] { Design.Danger, Design.Amber, Ui.Accent, Design.Good };
        var total = points.Sum(p => p.Value);
        var (diameter, left) = RingLayout();
        int stroke = Math.Max(12, diameter / 8);
        var circle = new Rectangle(left + stroke / 2, (Height - diameter + stroke) / 2, diameter - stroke, diameter - stroke);
        float angle = -90;
        using var big = Ui.Font(diameter > 130 ? 15 : 12, FontStyle.Bold);
        using var small = Ui.Font(9f);
        using var bold = new Font("Segoe UI Semibold", 9.2f);
        TextRenderer.DrawText(g, Ui.Display(total), big, circle, Ui.TextColor, Design.Center);
        int x = diameter + 2 * left;
        int end = Width - left;
        int row = Height / points.Count;
        for (int i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var color = colors[i % colors.Length];
            float span = (float)(point.Value * 360 / total);
            using var arc = new Pen(color, stroke + (hovered == i ? 3 : 0));
            if (span > 0) g.DrawArc(arc, circle, angle, Math.Max(span - 1.8f, span * .88f));
            angle += span;
            int y = row * i;
            using var dot = new SolidBrush(color);
            g.FillEllipse(dot, x, y + row / 2 - 5, 10, 10);
            var format = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter;
            TextRenderer.DrawText(g, point.Label, small, new Rectangle(x + 18, y, end - x - 25, row), Ui.Muted, format);
            var percent = Width > 410 ? $"   ·   {Ui.Display(Math.Round(100 * point.Value / total))}%" : "";
            TextRenderer.DrawText(g, Ui.Display(point.Value) + percent, bold, new Rectangle(x + 65, y, end - x - 65, row),
                Ui.TextColor, format | TextFormatFlags.Right);
        }
    }
}

