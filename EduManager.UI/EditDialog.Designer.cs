namespace EduManager.UI;

partial class EditDialog
{
    private TableLayoutPanel layout = null!;
    private Panel scroller = null!;
    private TableLayoutPanel fields = null!;
    private FlowLayoutPanel footer = null!;
    private Button save = null!;
    private Button cancel = null!;

    private void InitializeComponent()
    {
        layout = new TableLayoutPanel();
        scroller = new Panel();
        fields = new TableLayoutPanel();
        footer = new FlowLayoutPanel();
        save = new ActionButton();
        cancel = new ActionButton();
        SuspendLayout();
        layout.ColumnCount = 1;
        layout.RowCount = 2;
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 57));
        layout.Dock = DockStyle.Fill;
        scroller.Dock = DockStyle.Fill;
        scroller.AutoScroll = true;
        scroller.Padding = new Padding(18, 6, 18, 6);
        fields.Dock = DockStyle.Top;
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.ColumnCount = 2;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        scroller.Controls.Add(fields);
        footer.Dock = DockStyle.Fill;
        footer.Margin = Padding.Empty;
        footer.FlowDirection = FlowDirection.RightToLeft;
        footer.WrapContents = false;
        footer.Padding = new Padding(12, 9, 12, 4);
        footer.Controls.Add(save);
        footer.Controls.Add(cancel);
        layout.Controls.Add(scroller, 0, 0);
        layout.Controls.Add(footer, 0, 1);
        Controls.Add(layout);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(560, 530);
        MinimumSize = new Size(440, 350);
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ResumeLayout();
    }
}

