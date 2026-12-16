using System.Drawing.Drawing2D;
using EduManager.Business;
using EduManager.DataAccess;

namespace EduManager.UI;

internal partial class LoginForm : Form
{
    private DesktopHost? host;
    private bool busy;
    private readonly Button theme = Ui.Button("");
    private readonly Button reveal = Ui.Button("");
    private readonly Button demo = Ui.Button("");
    private readonly CheckBox remember = new() { AutoSize = true };
    private readonly Label caps = Ui.Label("", 9, true);
    private string? validation;
    public LoginForm() => InitializeComponent();

    public LoginForm(DesktopHost host) : this()
    {
        this.host = host;
        Text = "EduManager";
        Icon = new Icon(typeof(Ui).Assembly.GetManifestResourceStream("EduManager.UI.Resources.EduManager.ico")!);
        Font = Ui.Font(10);
        username.Text = host.Options.RememberedUsername;
        remember.Checked = username.Text.Length > 0;
        username.TabIndex = 0;
        password.TabIndex = 1;
        reveal.TabIndex = 2;
        remember.TabIndex = 3;
        signIn.TabIndex = 4;
        reveal.Click += (_, _) =>
        {
            password.UseSystemPasswordChar = !password.UseSystemPasswordChar;
            reveal.Text = Ui.T(password.UseSystemPasswordChar ? "Reveal" : "Conceal");
            password.Focus();
        };
        password.KeyUp += (_, _) => caps.Visible = IsKeyLocked(Keys.CapsLock);
        password.Enter += (_, _) => caps.Visible = IsKeyLocked(Keys.CapsLock);
        password.Leave += (_, _) => caps.Visible = false;
        theme.Click += (_, _) =>
        {
            try { host.Save(host.Options with { Dark = !Ui.Dark, PersonalAppearance = true }); ApplyTheme(); }
            catch (Exception error) { Ui.Error(this, error); }
        };
        demo.Click += async (_, _) =>
        {
            if (!Ui.Confirm(this, "DemoConfirm")) return;
            await ExecuteAsync(() => host.ConnectAsync(this, host.Options with
                { Server = SqlSchool.LocalDb, Database = "SchoolDB_Demo2", TrustCertificate = false }, true, true));
        };
        signIn.Click += async (_, _) => await DoLoginAsync();
        connection.Click += async (_, _) => await ExecuteAsync(() => ChangeConnectionAsync(this, host));
        language.Click += (_, _) =>
        {
            try { host.Save(host.Options with { Language = host.Options.Language == "az" ? "en" : "az", PersonalAppearance = true }); ApplyTheme(); }
            catch (Exception error) { Ui.Error(this, error); }
        };
        loginPane.Resize += (_, _) => PositionFields();
        Shown += async (_, _) =>
        {
            var area = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            CenterToScreen();
            if (!string.IsNullOrWhiteSpace(host.Options.Server))
                await ExecuteAsync(() => host.ConnectAsync(this, host.Options, persist: false));
        };
        FormClosing += (_, args) => args.Cancel = busy;
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        Design.ApplyFrame(this);
        loginPane.BackColor = Ui.Surface;
        remember.Text = Ui.T("Remember");
        remember.ForeColor = Ui.TextColor;
        caps.Text = Ui.T("Caps");
        caps.ForeColor = Design.Amber;
        caps.Visible = password.Focused && IsKeyLocked(Keys.CapsLock);
        theme.Text = Ui.T(Ui.Dark ? "Light" : "Dark");
        demo.Text = Ui.T("DemoSetup");
        demo.Visible = host!.Database == null || host.Options.Database != "SchoolDB_Demo2";
        reveal.Text = Ui.T(password.UseSystemPasswordChar ? "Reveal" : "Conceal");
        reveal.MinimumSize = new Size(76, passwordFrame.Height);
        ((ActionButton)signIn).Symbol = Design.Symbol("SignIn");
        reveal.Margin = new Padding(6, 0, 0, 0);
        Ui.PaintButton(reveal, false);
        Ui.PaintButton(theme, false);
        Ui.PaintButton(demo, false);
        welcome.Text = Ui.T("Welcome");
        welcome.Font = Ui.Font(21, FontStyle.Bold);
        intro.Text = Ui.T("LoginDescription");
        usernameLabel.Text = username.AccessibleName = Ui.T("Username");
        passwordLabel.Text = password.AccessibleName = Ui.T("Password");
        signIn.Text = Ui.T("SignIn");
        connection.Text = Ui.T("Database");
        language.Text = host!.Options.Language == "az" ? "English" : "Azərbaycanca";
        foreach (var label in new[] { welcome, intro, usernameLabel, passwordLabel, status })
        {
            label.AutoSize = true;
            label.ForeColor = label == intro || label == status ? Ui.Muted : Ui.TextColor;
            label.Margin = new Padding(0, 0, 0, label == intro ? 18 : 5);
        }
        usernameLabel.Font = passwordLabel.Font = new Font("Segoe UI Semibold", 9.5f);
        username.AccessibleName = usernameLabel.Text;
        password.AccessibleName = passwordLabel.Text;
        foreach (var frame in new[] { accountFrame, passwordFrame })
        {
            frame.Palette();
            frame.Margin = new Padding(0, 0, 0, 11);
            frame.Height = Math.Max(39, (int)(35 * DeviceDpi / 96f));
        }
        reveal.MinimumSize = new Size(74, passwordFrame.Height);
        foreach (var button in new[] { signIn, connection, language, theme, demo })
        {
            button.FlatStyle = FlatStyle.Flat;
            button.Cursor = Cursors.Hand;
            button.AutoSize = true;
            button.MinimumSize = new(72, button == signIn ? 44 : 36);
            button.Padding = Padding.Empty;
            button.Font = new Font("Segoe UI Semibold", button == signIn ? 10.5f : 9);
            button.Margin = new Padding(0, 0, button == signIn || button == demo ? 0 : 8, 8);
            Ui.PaintButton(button, button == signIn);
        }
        RefreshStatus();
        NativeTheme.Apply(loginPane);
        brand.Invalidate();
        PositionFields();
    }

    private void PositionFields()
    {
        var padding = (int)(30 * DeviceDpi / 96.0);
        int preferred = Math.Max(432, (int)(386 * DeviceDpi / 96.0));
        int target = Math.Max(240, Math.Min(preferred, loginPane.ClientSize.Width - padding * 2));
        fields.MinimumSize = new Size(target, 0);
        fields.MaximumSize = new Size(target, 0);
        fields.Width = target;
        intro.MaximumSize = status.MaximumSize = new Size(fields.Width, 0);
        fields.Left = Math.Max(10, (loginPane.ClientSize.Width - fields.Width) / 2);
        fields.Top = Math.Max(8, (loginPane.ClientSize.Height - fields.Height) / 2);
    }

    private void RefreshStatus()
    {
        status.Font = Ui.Font(9);
        status.Padding = new Padding(9, 6, 9, 6);
        status.Margin = new Padding(0, 2, 0, 12);
        status.ForeColor = validation != null ? Design.Danger : host!.Database != null ? Design.Good : Ui.Muted;
        status.BackColor = Design.Mix(Ui.Surface, status.ForeColor, Ui.Dark ? .13f : .075f);
        status.AccessibleRole = AccessibleRole.Alert;
        status.Text = validation ?? (busy ? Ui.T("Loading") : host!.Database == null ? Ui.T("DbRequired") : $"{Ui.T("DbReady")}   ·   {host.Options.Database}");
        progress.Visible = busy;
        demo.Enabled = theme.Enabled = reveal.Enabled = remember.Enabled = !busy;
        signIn.Enabled = connection.Enabled = language.Enabled = username.Enabled = password.Enabled = !busy;
    }

    private async Task ExecuteAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        validation = null;
        RefreshStatus();
        try { await action(); }
        catch (Exception error) { validation = Ui.Message(error); }
        finally { busy = false; ApplyTheme(); }
    }

    private async Task DoLoginAsync()
    {
        if (busy) return;
        if (host!.Database is null)
        {
            await ExecuteAsync(() => ChangeConnectionAsync(this, host));
            if (host.Database is null || string.IsNullOrWhiteSpace(username.Text) || password.Text.Length == 0) return;
        }
        SessionInfo? session = null;
        await ExecuteAsync(async () => session = await host.Service.LoginAsync(username.Text, password.Text));
        password.Clear();
        password.UseSystemPasswordChar = true;
        reveal.Text = Ui.T("Reveal");
        if (session is null) return;
        try { host.Save(host.Options with { RememberedUsername = remember.Checked ? username.Text.Trim() : "" }); }
        catch (Exception error) { Ui.Error(this, error); }
        if (!remember.Checked) username.Clear();
        Hide();
        try
        {
            using var main = new MainForm(host);
            main.ShowDialog();
        }
        finally
        {
            host.Session.Logout();
            Show();
            ApplyTheme();
            ActiveControl = username;
        }
    }

    internal static async Task<bool> ChangeConnectionAsync(IWin32Window owner, DesktopHost host)
    {
        var options = host.Options;
        using var dialog = new EditDialog("DatabaseSetup") { ClientSize = new Size(560, 410) };
        dialog.Note(Ui.T("SetupHint"));
        dialog.AddText("Server", string.IsNullOrWhiteSpace(options.Server) ? SqlSchool.LocalDb : options.Server);
        dialog.AddText("Database", options.Database);
        dialog.Check("TrustCertificate", options.TrustCertificate);
        var detect = Ui.Button(Ui.T("Detect"));
        detect.Click += async (_, _) =>
        {
            detect.Enabled = false;
            try
            {
                var server = await SqlSchool.DetectAsync();
                if (server != null) dialog.SetText("Server", server);
                MessageBox.Show(dialog, Ui.T(server == null ? "DbNotDetected" : "DbDetected"), "EduManager");
            }
            catch (Exception error) { Ui.Error(dialog, error); }
            finally { if (!detect.IsDisposed) detect.Enabled = true; }
        };
        dialog.Action(detect);
        dialog.Submit = async () =>
        {
            var server = dialog.Value("Server").Trim();
            if (server.Length == 0) throw new SchoolException(Ui.Az("FieldRequired"), Ui.En("FieldRequired"));
            if (!await host.ConnectAsync(dialog, options with
                { Server = server, Database = dialog.Value("Database").Trim(), TrustCertificate = dialog.Checked("TrustCertificate") }, true))
                throw new SchoolException(Ui.Az("DbRequired"), Ui.En("DbRequired"));
        };
        return await Task.FromResult(dialog.ShowDialog(owner) == DialogResult.OK);
    }
}

internal sealed class BrandPanel : Panel
{
    private readonly Image logo = Ui.Logo();
    public BrandPanel() => DoubleBuffered = true;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 1 || Height < 1) return;
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Ui.Navy);
        var x = Math.Clamp(Width / 10, 25, 70);
        var y = Height / 8;
        var textWidth = Width - x * 2;
        var size = Math.Clamp(Width / 8, 42, 72);
        graphics.DrawImage(logo, x, y, size, size);
        y += size + 14;
        using var name = Ui.Font(Math.Min(27, textWidth * 96f / DeviceDpi / 9), FontStyle.Bold);
        using var heading = new Font("Segoe UI Semibold", 14f);
        using var copy = Ui.Font(10.5f);
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        void Line(string text, Font font, Color color, int space)
        {
            var area = TextRenderer.MeasureText(graphics, text, font, new Size(textWidth, 0), flags);
            TextRenderer.DrawText(graphics, text, font, new Rectangle(x, y, textWidth, area.Height + 3), color, flags);
            y += area.Height + space;
        }
        Line("EduManager", name, Color.White, 8);
        Line(Ui.T("BrandLine"), heading, Color.FromArgb(166, 182, 255), 16);
        Line(Ui.T("BrandDescription"), copy, Color.FromArgb(210, 220, 244), 20);
        var scale = Math.Min(Width / 460f, (Height - y) / 190f);
        if (scale < .4f) return;
        // A simple campus elevation, drawn at the device scale.
        graphics.TranslateTransform(Width / 2f, Height - scale * 186);
        graphics.ScaleTransform(scale, scale);
        using var line = new Pen(Color.FromArgb(121, 140, 213), 1.6f);
        using var window = new SolidBrush(Color.FromArgb(47, 63, 108));
        using var accent = new SolidBrush(Color.FromArgb(100, 211, 201));
        graphics.DrawLine(line, -185, 150, 185, 150);
        foreach (var side in new[] { -154, 56 })
        {
            graphics.FillRectangle(window, side, 65, 98, 85);
            graphics.DrawRectangle(line, side, 65, 98, 85);
            for (var i = 0; i < 4; i++)
                for (var j = 0; j < 2; j++)
                {
                    var left = side + 12 + i * 21;
                    if ((i + j + side) % 4 == 0) graphics.FillRectangle(accent, left, 79 + j * 32, 11, 18);
                    else graphics.DrawRectangle(line, left, 79 + j * 32, 11, 18);
                }
        }
        graphics.DrawLines(line, new Point[] { new(-56, 150), new(-56, 54), new(0, 23), new(56, 54), new(56, 150) });
        graphics.DrawLine(line, 0, 23, 0, 0);
        graphics.FillPolygon(accent, new Point[] { new(0, 0), new(25, 6), new(0, 13) });
        graphics.DrawEllipse(line, -14, 49, 28, 28);
        graphics.DrawLines(line, new Point[] { new(0, 54), new(0, 63), new(7, 66) });
        graphics.DrawRectangle(line, -20, 102, 40, 48);
        graphics.DrawLine(line, 0, 102, 0, 150);
        graphics.DrawLine(line, -56, 88, 56, 88);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) logo.Dispose();
        base.Dispose(disposing);
    }
}


