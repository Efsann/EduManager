namespace EduManager.UI;

// The menu keeps native scrolling, tab traversal and ScrollControlIntoView.
// Clip only the system scrollbar and expose the same range through a narrow rail.
internal sealed class NavigationViewport : Panel
{
    private readonly FlowLayoutPanel menu;
    private readonly Panel rail = new() { Width = 9, Dock = DockStyle.Right, Cursor = Cursors.Hand, TabStop = false };
    public NavigationViewport(FlowLayoutPanel menu)
    {
        this.menu = menu;
        BackColor = Design.Sidebar;
        Margin = Padding.Empty;
        Dock = DockStyle.Fill;
        menu.Dock = DockStyle.None;
        menu.Location = Point.Empty;
        Controls.AddRange([rail, menu]);
        rail.BringToFront();
        menu.Scroll += (_, _) => rail.Invalidate();
        menu.MouseWheel += (_, _) => rail.Invalidate();
        menu.Layout += (_, _) => rail.Invalidate();
        menu.ControlAdded += (_, e) => { if (e.Control != null) e.Control.GotFocus += (_, _) => rail.Invalidate(); };
        rail.Paint += (_, e) =>
        {
            if (!menu.VerticalScroll.Visible || Height < 32) return;
            var (top, size) = Thumb();
            using var brush = new SolidBrush(Color.FromArgb(101, 119, 155));
            e.Graphics.FillRectangle(brush, 2, top, 4, size);
        };
        int anchor = 0;
        rail.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            var (top, size) = Thumb();
            anchor = e.Y >= top && e.Y <= top + size ? e.Y - top : size / 2;
            MoveTo(e.Y - anchor);
        };
        rail.MouseMove += (_, e) => { if (rail.Capture && e.Button == MouseButtons.Left) MoveTo(e.Y - anchor); };
    }

    private (int Top, int Size) Thumb()
    {
        int full = Math.Max(Height, menu.DisplayRectangle.Height);
        int h = Math.Max(26, Height * Height / Math.Max(1, full));
        return (-menu.AutoScrollPosition.Y * (Height - h) / Math.Max(1, full - Height), h);
    }

    private void MoveTo(int y)
    {
        int range = menu.DisplayRectangle.Height - Height;
        if (range <= 0) return;
        menu.AutoScrollPosition = new Point(0, Math.Clamp(y * range / Math.Max(1, Height - Thumb().Size), 0, range));
        rail.Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (menu != null) menu.Size = new Size(Width + SystemInformation.VerticalScrollBarWidth, Height);
        rail?.Invalidate();
    }
}
