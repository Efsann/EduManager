namespace EduManager.UI;

partial class ProfileForm
{
    private Panel tabs = null!;
    private FlowLayoutPanel strip = null!;
    private SurfaceCard header = null!;
    private Label picture = null!;
    private Label title = null!;
    private Label sub = null!;
    private FlowLayoutPanel actions = null!;

    private void InitializeComponent()
    {
        tabs = new Panel();
        strip = new FlowLayoutPanel();
        header = new SurfaceCard();
        picture = new Label();
        title = new Label();
        sub = new Label();
        actions = new FlowLayoutPanel();
        var gap = new Panel();
        SuspendLayout();
        tabs.Dock = DockStyle.Fill;
        strip.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        strip.FlowDirection = FlowDirection.TopDown;
        strip.Margin = Padding.Empty;
        strip.WrapContents = false;
        strip.AutoScroll = true;
        strip.Dock = DockStyle.Left;
        strip.Width = 174;
        strip.Padding = new Padding(0, 0, 0, 4);
        gap.Dock = DockStyle.Top;
        gap.Height = 12;
        header.Dock = DockStyle.Top;
        header.Height = 96;
        header.Padding = new Padding(13);
        picture.Dock = DockStyle.Left;
        picture.Width = 74;
        picture.TextAlign = ContentAlignment.MiddleCenter;
        title.Location = new Point(105, 15);
        title.AutoEllipsis = true;
        title.UseMnemonic = false;
        title.BackColor = Color.Transparent;
        sub.Location = new Point(107, 55);
        sub.AutoEllipsis = true;
        sub.UseMnemonic = false;
        sub.BackColor = Color.Transparent;
        header.Controls.AddRange(new Control[] { picture, title, sub });
        actions.AutoSize = true;
        actions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Margin = Padding.Empty;
        actions.Padding = new Padding(0, 10, 0, 0);
        actions.Dock = DockStyle.Bottom;
        ClientSize = new Size(1010, 604);
        MinimumSize = new Size(720, 430);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(18);
        AutoScaleMode = AutoScaleMode.Dpi;
        Controls.AddRange(new Control[] { tabs, strip, gap, header, actions });
        ResumeLayout();
    }
}
