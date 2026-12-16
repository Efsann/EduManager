namespace EduManager.UI;

partial class LoginForm
{
    private TableLayoutPanel layout = null!;
    private BrandPanel brand = null!;
    private Panel loginPane = null!;
    private TableLayoutPanel fields = null!;
    private Label welcome = null!;
    private Label intro = null!;
    private Label usernameLabel = null!;
    private Label passwordLabel = null!;
    private Label status = null!;
    private InputFrame accountFrame = null!;
    private InputFrame passwordFrame = null!;
    private TextBox username = null!;
    private TextBox password = null!;
    private Button signIn = null!;
    private Button connection = null!;
    private Button language = null!;
    private ActivityLine progress = null!;

    private void InitializeComponent()
    {
        layout = new TableLayoutPanel();
        brand = new BrandPanel();
        loginPane = new Panel();
        fields = new TableLayoutPanel();
        welcome = new Label();
        intro = new Label();
        usernameLabel = new Label();
        passwordLabel = new Label();
        status = new Label();
        username = new TextBox();
        password = new TextBox();
        accountFrame = new InputFrame(username, "\uE77B") { TabIndex = 0 };
        passwordFrame = new InputFrame(password, "\uE72E") { TabIndex = 0 };
        signIn = new ActionButton();
        connection = new ActionButton();
        language = new ActionButton();
        progress = new ActivityLine();
        SuspendLayout();
        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        layout.RowCount = 1;
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        brand.Dock = DockStyle.Fill;
        brand.Margin = Padding.Empty;
        loginPane.Dock = DockStyle.Fill;
        loginPane.Margin = Padding.Empty;
        loginPane.AutoScroll = true;
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        FlowLayoutPanel options = new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Margin = Padding.Empty };
        options.Controls.Add(connection);
        options.Controls.Add(language);
        foreach (Control control in new Control[] { welcome, intro, usernameLabel, accountFrame, passwordLabel, passwordFrame, signIn, status, progress, options })
        {
            control.Dock = DockStyle.Top;
            fields.Controls.Add(control, 0, fields.RowCount++);
        }
        options.Controls.Add(theme);
        options.Controls.Add(demo);
        fields.Controls.Remove(passwordFrame);
        var passwordRow = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty };
        passwordRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        passwordRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        passwordRow.Controls.Add(passwordFrame, 0, 0);
        passwordRow.Controls.Add(reveal, 1, 0);
        passwordFrame.Dock = DockStyle.Top;
        reveal.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        reveal.Margin = new Padding(6, 0, 0, 0);
        fields.Controls.Add(passwordRow, 0, 5);
        fields.SetRow(signIn, 7);
        fields.SetRow(status, 8);
        fields.SetRow(progress, 9);
        fields.SetRow(options, 10);
        fields.RowCount = 11;
        var rememberRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 0, 0, 10) };
        rememberRow.Controls.Add(remember);
        rememberRow.Controls.Add(caps);
        fields.Controls.Add(rememberRow, 0, 6);
        password.UseSystemPasswordChar = true;
        username.MaxLength = 64;
        password.MaxLength = 150;
        progress.Height = 4;
        progress.Visible = false;
        loginPane.Controls.Add(fields);
        layout.Controls.Add(brand, 0, 0);
        layout.Controls.Add(loginPane, 1, 0);
        Controls.Add(layout);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(936, 554);
        MinimumSize = new Size(800, 550);
        StartPosition = FormStartPosition.CenterScreen;
        AcceptButton = signIn;
        ResumeLayout();
    }
}

