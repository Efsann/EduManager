using System.Drawing.Drawing2D;

namespace EduManager.UI;

// Keep the actual edit control, IME, caret and keyboard semantics inside the focus ring.
internal sealed class InputFrame : Panel
{
    private readonly TextBox input;
    private readonly string icon;

    public InputFrame(TextBox input, string icon = "")
    {
        var initialWidth = input.Width;
        this.input = input;
        this.icon = icon;
        DoubleBuffered = true;
        Margin = Padding.Empty;
        TabStop = false;
        input.BorderStyle = BorderStyle.None;
        input.Margin = Padding.Empty;
        input.Dock = DockStyle.None;
        Controls.Add(input);
        input.GotFocus += (_, _) => Invalidate();
        input.LostFocus += (_, _) => Invalidate();
        input.FontChanged += (_, _) => PerformLayout();
        Click += (_, _) => input.Focus();
        Width = initialWidth;
        Height = input.Multiline ? input.Height + 16 : Math.Max(36, input.PreferredHeight + 13);
        Palette();
    }

    public void Palette()
    {
        input.ForeColor = Ui.TextColor;
        input.BackColor = Ui.Surface;
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (input == null) return;
        var x = icon.Length == 0 ? 10 : 34;
        input.SetBounds(x, input.Multiline ? 7 : Math.Max(2, (Height - input.PreferredHeight) / 2),
            Math.Max(1, Width - x - 9), input.Multiline ? Math.Max(1, Height - 14) : input.PreferredHeight);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 10 || Height < 6) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Ui.Surface);
        using var path = Design.Rounded(new RectangleF(1, 1, Width - 3, Height - 3), 7);
        using var fill = new SolidBrush(Ui.Surface);
        using var pen = new Pen(ContainsFocus ? Ui.Accent : Design.InputBorder, ContainsFocus ? 2 : 1);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
        if (icon.Length == 0) return;
        using var font = Design.IconFont(10);
        TextRenderer.DrawText(g, icon, font, new Rectangle(1, 0, 33, Height), ContainsFocus ? Ui.Accent : Ui.Muted, Design.Center);
    }
}

internal sealed class ActivityLine : Control
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 32 };
    private int step;
    public ActivityLine()
    {
        DoubleBuffered = true;
        AccessibleRole = AccessibleRole.ProgressBar;
        timer.Tick += (_, _) => { step = (step + 2) % 170; Invalidate(); };
    }
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        timer.Enabled = Visible;
        if (Visible) { step = 0; AccessibleName = Ui.T("Loading"); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Design.Tint);
        using var brush = new SolidBrush(Ui.Accent);
        var x = Math.Abs(step - 85) * Width / 116;
        e.Graphics.FillRectangle(brush, x, 0, Width * .28f, Height);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class DirectoryGrid : DataGridView
{
    public DirectoryGrid() => DoubleBuffered = true;
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!Ui.Dark || !HorizontalScrollBar.Visible || !VerticalScrollBar.Visible) return;
        using var fill = new SolidBrush(Ui.Background);
        e.Graphics.FillRectangle(fill, VerticalScrollBar.Left, HorizontalScrollBar.Top, VerticalScrollBar.Width, HorizontalScrollBar.Height);
    }
}

internal sealed class EmptyPanel : Control
{
    public EmptyPanel()
    {
        DoubleBuffered = true;
        BackColor = Ui.Surface;
        AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = Ui.T("Empty") + " " + Ui.T("NoMatching");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var mark = Height > 120;
        var y = Math.Max(0, (Height - (mark ? 112 : 55)) / 2);
        if (mark)
        {
            using var brush = new SolidBrush(Design.Tint);
            var r = new Rectangle((Width - 48) / 2, y, 48, 48);
            g.FillEllipse(brush, r);
            using var icon = Design.IconFont(15);
            TextRenderer.DrawText(g, "\uE721", icon, r, Ui.Accent, Design.Center);
            y += 56;
        }
        using var title = Ui.Font(11, FontStyle.Bold);
        using var copy = Ui.Font(9.5f);
        TextRenderer.DrawText(g, Ui.T("Empty"), title, new Rectangle(0, y, Width, 28), Ui.TextColor, Design.Center);
        TextRenderer.DrawText(g, Ui.T("NoMatching"), copy, new Rectangle(0, y + 29, Width, 25), Ui.Muted, Design.Center);
    }
}

