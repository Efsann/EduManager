using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm : Form
{
    private DesktopHost host = null!;
    private SchoolService Service => host.Service;
    private Role Role => host.Session.Current?.Role ?? Role.Student;
    private IReadOnlyList<Choice> reportOptions = [];
    private TablePage? tablePage;
    private string current = "Dashboard";
    private bool busy;
    private bool compact;
    private readonly ToolTip tips = Ui.CreateTips();
    private readonly System.Windows.Forms.Timer dashboardTimer = new() { Interval = 60000 };
    private readonly System.Windows.Forms.Timer slide = new() { Interval = 15 };
    private readonly ActionButton alerts = Ui.Button("");
    private readonly Label home = new Label { Cursor = Cursors.Hand, AutoEllipsis = true };
    private readonly ActionButton finder = Ui.Button("");
    private readonly Button language = Ui.Button("");
    private readonly Button theme = Ui.Button("");
    private readonly ActionButton user = Ui.Button("");
    private readonly Label profile = Ui.Label("", 9, true);
    private readonly FlowLayoutPanel topActions = Ui.Flow();
    private readonly Label mark = Ui.Label("EduManager", 14, true);
    private readonly Button toggle = new NavButton { Glyph = "\uE700", Compact = true };
    private readonly PictureBox logo = new() { Image = Ui.Logo(), SizeMode = PictureBoxSizeMode.Zoom };
    private readonly ContextMenuStrip userMenu = new();
    private SchoolInfo school = null!;

    public MainForm() => InitializeComponent();

    public MainForm(DesktopHost desktopHost) : this()
    {
        host = desktopHost;
        Icon = new Icon(typeof(Ui).Assembly.GetManifestResourceStream("EduManager.UI.Resources.EduManager.ico")!);
        Font = Ui.Font();
        KeyPreview = true;
        KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.K) { e.SuppressKeyPress = true; await RunAsync(SearchDialogAsync); }
        };
        ConfigureShell();
        stage.Paint += (_, e) =>
        {
            if (!busy || stage.Controls.Count > 0) return;
            TextRenderer.DrawText(e.Graphics, Ui.T("Loading"), Font, stage.ClientRectangle, Ui.Muted, Design.Center);
        };
        refresh.Click += async (_, _) => await RunAsync(RefreshAsync);
        logout.Click += (_, _) => { if (Ui.Confirm(this, "SignOutConfirm")) Close(); };
        Shown += async (_, _) =>
        {
            Design.ApplyFrame(this);
            await RunAsync(async () =>
            {
                school = await Service.SchoolAsync();
                if (school.Profile.Logo != null)
                {
                    var old = logo.Image;
                    logo.Image = RecordEditors.ReadImage(school.Profile.Logo);
                    old?.Dispose();
                }
                await NavigateAsync("Dashboard");
            });
            dashboardTimer.Start();
        };
        FormClosing += (_, args) => args.Cancel = busy;
        FormClosed += (_, _) =>
        {
            dashboardTimer.Dispose();
            slide.Dispose();
            tips.Dispose();
            userMenu.Dispose();
            logo.Image?.Dispose();
        };
        dashboardTimer.Tick += async (_, _) =>
        {
            if (WindowState != FormWindowState.Minimized && !busy) await RunAsync(current == "Dashboard" ? RefreshAsync : RefreshAlertsAsync);
        };
        ApplyTheme();
    }

    private void ConfigureShell()
    {
        sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sidebar.RowStyles[0].Height = 66;
        sidebar.Controls.Remove(navigation);
        sidebar.Controls.Add(new NavigationViewport(navigation), 0, 1);
        navigation.Margin = Padding.Empty;
        navigation.Padding = new Padding(8, 0, 0, 0);
        brandHeader.Margin = Padding.Empty;
        brandHeader.Resize += (_, _) => UpdateNavSize();
        sidebar.RowStyles[2].Height = 83;
        sidebar.Padding = Padding.Empty;
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = Padding.Empty };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebar.Controls.Remove(logout);
        profile.Dock = DockStyle.Fill;
        profile.TextAlign = ContentAlignment.MiddleLeft;
        profile.AutoSize = false;
        profile.AutoEllipsis = true;
        profile.Margin = new Padding(16, 2, 6, 0);
        bottom.Controls.Add(profile, 0, 0);
        bottom.Controls.Add(logout, 0, 1);
        sidebar.Controls.Add(bottom, 0, 2);
        logo.SetBounds(10, 14, 32, 32);
        mark.Location = new Point(44, 16);
        mark.Font = Ui.Font(12, FontStyle.Bold);
        mark.ForeColor = Color.White;
        brandHeader.Controls.AddRange([logo, mark, toggle]);
        toggle.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        toggle.SetBounds(brandHeader.Width - 40, 12, 36, 36);
        long transition = 0;
        float origin = 0;
        toggle.Click += (_, _) =>
        {
            compact = !compact;
            transition = Environment.TickCount64;
            origin = shell.ColumnStyles[0].Width;
            slide.Start();
        };
        slide.Tick += (_, _) =>
        {
            var target = compact ? 76 * DeviceDpi / 96f : Math.Max(242, 216 * DeviceDpi / 96f);
            var elapsed = Math.Clamp((Environment.TickCount64 - transition) / 130f, 0, 1);
            shell.ColumnStyles[0].Width = target + (origin - target) * (1 - elapsed) * (1 - elapsed);
            if (elapsed >= 1) slide.Stop();
            UpdateNavSize();
        };
        navigation.SizeChanged += (_, _) => UpdateNavSize();
        header.Controls.Clear();
        header.ColumnCount = 2;
        header.RowStyles.Clear();
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.ColumnStyles.Clear();
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        title.RowStyles.Add(new RowStyle(SizeType.Absolute, Math.Max(21, (int)(18 * DeviceDpi / 96f))));
        header.Padding = new Padding(18, 5, 14, 6);
        title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        title.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        home.AutoSize = false;
        home.Margin = Padding.Empty;
        home.Dock = DockStyle.Fill;
        home.Font = Ui.Font(8.5f);
        home.Click += async (_, _) => await RunAsync(() => NavigateAsync("Dashboard"));
        home.TextAlign = ContentAlignment.MiddleLeft;
        title.Controls.Add(home, 0, 0);
        title.Controls.Add(heading, 0, 1);
        header.Controls.Add(title, 0, 0);
        topActions.WrapContents = false;
        topActions.Anchor = AnchorStyles.Right;
        heading.Margin = Padding.Empty;
        heading.AutoSize = false;
        heading.TextAlign = ContentAlignment.MiddleLeft;
        foreach (var button in new[] { finder, alerts, theme, language, refresh, user })
        {
            button.Margin = new Padding(5, 0, 0, 0);
            button.MinimumSize = new Size(37, 36);
            button.AutoSize = false;
            button.Size = button.MinimumSize;
            button.Padding = Padding.Empty;
            button.FlatStyle = FlatStyle.Flat;
            button.Cursor = Cursors.Hand;
            topActions.Controls.Add(button);
        }
        finder.Symbol = Design.Symbol("Search");
        alerts.Symbol = Design.Symbol("Notifications");
        user.Avatar = true;
        foreach (var item in new[] { theme, refresh, language, user }) ((ActionButton)item).Quiet = true;
        finder.Width = 172;
        alerts.Width = 73;
        language.Width = 44;
        user.Width = 37;
        theme.Font = refresh.Font = Design.IconFont();
        refresh.Text = "\uE72C";
        alerts.Click += async (_, _) => await RunAsync(() => NavigateAsync("Notifications"));
        finder.Click += async (_, _) => await RunAsync(SearchDialogAsync);
        language.Click += async (_, _) => await RunAsync(() => SwitchAsync(true));
        theme.Click += async (_, _) => await RunAsync(() => SwitchAsync(false));
        user.Click += (_, _) => userMenu.Show(user, new Point(0, user.Height));
        header.Controls.Add(topActions, 1, 0);
        header.Resize += (_, _) =>
        {
            finder.Width = header.Width < 850 ? 94 : 187;
            finder.Text = header.Width < 850 ? "Ctrl+K" : $"{Ui.T("Search")}     Ctrl+K";
        };
        shell.ColumnStyles[0].Width = Math.Max(242, 216 * DeviceDpi / 96f);
    }

    private async Task SwitchAsync(bool changeLanguage)
    {
        var filter = tablePage?.Filter;
        var mode = tablePage?.Mode;
        var showWeek = tablePage?.IsWeekly == true;
        var role = host.Options;
        host.Save(role with { PersonalAppearance = true, Language = changeLanguage ? role.Language == "az" ? "en" : "az" : role.Language,
            Dark = changeLanguage ? role.Dark : !role.Dark });
        var advanced = tablePage?.Expanded == true;
        var selected = tablePage?.Selected?.Id;
        var week = tablePage?.FirstDay;
        var list = tablePage?.IsNoticeList == true;
        SuspendLayout();
        try { ApplyTheme(); }
        finally { ResumeLayout(true); }
        await NavigateAsync(current, filter, mode);
        tablePage?.RestoreView(advanced, week, list, showWeek, selected);
        if (current is not ("Dashboard" or "Notifications")) await RefreshAlertsAsync();
    }

    private void ApplyTheme()
    {
        Design.ApplyFrame(this);
        Text = Ui.T("OnlineSchool");
        BackColor = workspace.BackColor = stage.BackColor = Ui.Background;
        header.BackColor = Ui.Surface;
        heading.Font = Ui.Font(Design.PageTitle, FontStyle.Bold);
        heading.ForeColor = Ui.TextColor;
        notification.ForeColor = Ui.Muted;
        notification.Font = Ui.Font(9f);
        notification.AutoEllipsis = true;
        notification.Text = "";
        sidebar.BackColor = Design.Sidebar;
        logout.FlatStyle = FlatStyle.Flat;
        logout.Font = new Font("Segoe UI Semibold", 9.5f);
        logout.BackColor = Color.FromArgb(38, 52, 86);
        logout.ForeColor = Color.White;
        logout.FlatAppearance.BorderSize = 0;
        logout.Cursor = Cursors.Hand;
        profile.ForeColor = Color.FromArgb(194, 207, 234);
        foreach (var button in topActions.Controls.OfType<Button>()) Ui.PaintButton(button, button == user);
        finder.BackColor = Ui.Background;
        finder.ForeColor = Ui.Muted;
        finder.AccessibleName = Ui.T("SearchAll");
        theme.AccessibleName = Ui.T("Appearance");
        refresh.AccessibleName = Ui.T("Refresh");
        language.AccessibleName = Ui.T("Language");
        toggle.AccessibleName = Ui.T("ToggleNav");
        user.AccessibleName = host.Session.Current!.Username;
        language.Text = host.Options.Language == "az" ? "EN" : "AZ";
        finder.Text = header.Width < 850 ? "Ctrl+K" : $"{Ui.T("Search")}     Ctrl+K";
        theme.Text = Ui.Dark ? "\uE706" : "\uE708";
        user.Text = Design.Initials(host.Session.Current!.Username);
        tips.SetToolTip(user, host.Session.Current.Username);
        tips.SetToolTip(refresh, Ui.T("Refresh"));
        tips.SetToolTip(theme, Ui.T("Appearance"));
        tips.SetToolTip(language, Ui.T("Language"));
        tips.SetToolTip(alerts, Ui.T("Notifications"));
        tips.SetToolTip(toggle, Ui.T("ToggleNav"));
        tips.SetToolTip(logout, Ui.T("Logout"));
        userMenu.Items.Clear();
        userMenu.BackColor = Ui.Surface;
        userMenu.ForeColor = Ui.TextColor;
        userMenu.Renderer = new ToolStripProfessionalRenderer(new MenuColors());
        userMenu.ShowImageMargin = false;
        userMenu.Items.Add(Ui.T("Settings"), null, async (_, _) => await RunAsync(() => NavigateAsync("Settings")));
        userMenu.Items.Add(Ui.T("ChangePassword"), null, async (_, _) => await RunAsync(ChangePasswordAsync));
        userMenu.Items.Add(Ui.T("Logout"), null, (_, _) => logout.PerformClick());
        reportOptions = new[] { Module.Students, Module.ClassStatistics, Module.Teachers, Module.Grades, Module.GradeStatistics,
            Module.Attendance, Module.AttendanceStatistics, Module.Exams, Module.Homework, Module.Loans, Module.Rankings }
            .Select(x => new Choice((int)x, Ui.T(x.ToString()))).ToArray();
        BuildNavigation();
        NativeTheme.Apply(sidebar);
    }

    private void UpdateNavSize()
    {
        navigation.SuspendLayout();
        logo.Visible = mark.Visible = !compact;
        toggle.Left = compact ? Math.Max(0, (brandHeader.Width - toggle.Width) / 2) : brandHeader.Width - toggle.Width - 3;
        ((ActionButton)logout).Symbol = compact ? "" : Design.Symbol("Logout");
        logout.Text = compact ? "↪" : Ui.T("Logout");
        logout.AccessibleName = Ui.T("Logout");
        profile.TextAlign = compact ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
        profile.Margin = compact ? Padding.Empty : new Padding(16, 2, 6, 0);
        profile.Text = compact ? Design.Initials(host.Session.Current!.Username) : $"{host.Session.Current!.Username}  ·  {Ui.T(Role.ToString())}";
        foreach (var item in navigation.Controls.OfType<NavButton>())
        {
            item.Compact = compact;
            item.Width = Math.Max(38, sidebar.ClientSize.Width - 23);
            item.Invalidate();
        }
        foreach (var label in navigation.Controls.OfType<Label>()) label.Visible = !compact;
        navigation.ResumeLayout(true);
    }

    private void BuildNavigation()
    {
        navigation.SuspendLayout();
        foreach (var old in navigation.Controls.Cast<Control>().ToArray()) old.Dispose();
        NavItem("Dashboard", "\uE80F");
        NavItem("Announcements", "\uE789");
        NavItem("Calendar", "\uE787");
        if (Role == Role.Administrator)
        {
            Section("School");
            NavItem("Students", "\uE77B");
            NavItem("Teachers", "\uE716");
            NavItem("Classes", "\uE8A7");
            NavItem("Subjects", "\uE82D");
        }
        Section("Learning");
        if (Role != Role.Student) NavItem("Assignments", "\uE8FD");
        NavItem("Grades", "\uE9D9");
        NavItem("Attendance", "\uE73E");
        NavItem("Timetable", "\uE823");
        NavItem("Exams", "\uE70F");
        NavItem("Homework", "\uE8A5");
        Section("Operations");
        NavItem("Events", "\uE8BF");
        if (Role == Role.Administrator) NavItem("Books", "\uE736");
        if (Role != Role.Teacher) NavItem("Loans", "\uE8C8");
        if (Role == Role.Administrator)
        {
            NavItem("Reports", "\uE9D2");
            NavItem("Accounts", "\uE72E");
            NavItem("Audit", "\uE9F5");
        }
        NavItem("Settings", "\uE713");
        navigation.ResumeLayout();
        UpdateNavSize();
    }

    private void Section(string key)
    {
        var label = Ui.Label(Ui.T(key), 8, true);
        label.ForeColor = Color.FromArgb(149, 166, 203);
        label.Margin = new Padding(11, 11, 0, 5);
        navigation.Controls.Add(label);
    }

    private void NavItem(string key, string glyph)
    {
        var button = new NavButton { Text = Ui.T(key), Tag = key, Glyph = glyph, AccessibleName = Ui.T(key) };
        button.Click += async (_, _) => await RunAsync(() => NavigateAsync(key));
        tips.SetToolTip(button, Ui.T(key));
        navigation.Controls.Add(button);
    }

    private async Task NavigateAsync(string page, Filter? initial = null, Module? report = null)
    {
        current = page;
        notification.Text = "";
        heading.Text = Ui.T(page);
        home.BackColor = Ui.Surface;
        home.ForeColor = Ui.Muted;
        home.Text = page == "Dashboard" ? school.Name : Ui.T("Dashboard") + "   /   " + school.Name;
        tips.SetToolTip(home, Ui.T("Dashboard"));
        foreach (var row in navigation.Controls.OfType<NavButton>())
        {
            row.SelectedPage = Equals(row.Tag, page);
            if (row.SelectedPage && (row.Top < 0 || row.Bottom > navigation.ClientSize.Height)) navigation.ScrollControlIntoView(row);
            row.Invalidate();
        }
        foreach (var control in stage.Controls.Cast<Control>().ToArray()) control.Dispose();
        tablePage = null;
        if (page == "Dashboard") { await DashboardAsync(); await RefreshAlertsAsync(); return; }
        if (page == "Settings") { await SettingsAsync(); NativeTheme.Apply(stage); return; }
        if (page == "Calendar") { await CalendarAsync(); return; }
        if (page == "Notifications") { await NotificationPageAsync(); return; }
        var module = page == "Reports" ? report ?? Module.Students : Enum.Parse<Module>(page);
        var lists = page != "Reports" && module is Module.Audit or Module.Accounts or Module.Teachers or Module.Classes or Module.Subjects or Module.Events or Module.Announcements
            ? new Lookups([], [], [], [], [], [], []) : await Service.GetLookupsAsync();
        var table = new TablePage(module, lists, Role, page == "Reports" ? reportOptions : [], initial, school.Profile.Year);
        tablePage = table;
        table.ApplyFilter += async (_, _) => await RunAsync(LoadTableAsync);
        table.ReportChanged += async (_, _) => await RunAsync(LoadTableAsync);
        table.OpenRecord += async (_, _) => await RunAsync(() => HandleAsync(table.Mode switch
        {
            Module.Announcements or Module.Exams or Module.Homework or Module.Events => "View",
            Module.Students or Module.Teachers or Module.Classes => "Profile",
            _ => "Edit"
        }));
        table.Command += async key => await RunAsync(() => HandleAsync(key));
        stage.Controls.Add(table);
        await LoadTableAsync();
    }

    private async Task RefreshAlertsAsync()
    {
        var count = (await Service.NotificationsAsync()).Count(x => !x.Read);
        alerts.Text = count.ToString(Ui.Culture);
        alerts.Width = Math.Max(66, TextRenderer.MeasureText(alerts.Text, alerts.Font).Width + 36);
        alerts.AccessibleName = Ui.T("Notifications") + " " + count;
        alerts.ForeColor = count == 0 ? Ui.Muted : Ui.Accent;
        alerts.BackColor = count == 0 ? Ui.Surface : Design.Tint;
    }

    private async Task RefreshAsync()
    {
        if (current == "Dashboard") { await DashboardAsync(); await RefreshAlertsAsync(); }
        else if (tablePage != null) await LoadTableAsync();
        else await NavigateAsync(current);
    }

    private async Task LoadTableAsync()
    {
        var page = tablePage!;
        var filter = page.Filter;
        var data = await Service.GetTableAsync(page.Mode, filter);
        if (page.IsDisposed) return;
        page.Render(data);
        NativeTheme.Apply(page);
        notification.Text = Ui.T("Rows", data.Rows.Count);
        if (page.Mode == Module.Grades && data.Rows.Count > 0)
        {
            var scores = data.Rows.Select(x => (int)x.Values[5]!).ToArray();
            notification.Text += $"    ·    {Ui.T("Average")}   {Ui.Display(scores.Average())}    ·    {Ui.T("Minimum")}   {scores.Min()}    ·    {Ui.T("Maximum")}   {scores.Max()}";
        }
        else if (page.Mode == Module.Attendance)
        {
            var summary = AttendanceSummary.From(data.Rows.Select(x => (AttendanceStatus)x.Values[4]!));
            notification.Text += $"    ·    {Ui.T("AttendanceRate")}  {Ui.Display(summary.Rate == null ? null : Math.Round(summary.Rate.Value, 1))}    ·    {Ui.T("Present")} {summary.Present}    ·    {Ui.T("Absent")} {summary.Absent}    ·    {Ui.T("Late")} {summary.Late}    ·    {Ui.T("Excused")} {summary.Excused}";
        }
        if (filter != page.Filter) await LoadTableAsync();
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (busy || IsDisposed) return;
        busy = true;
        refresh.Enabled = logout.Enabled = false;
        progress.Visible = true;
        try { await action(); }
        catch (Exception error) { Ui.Error(this, error); }
        finally
        {
            busy = false;
            refresh.Enabled = logout.Enabled = true;
            progress.Visible = false;
            stage.Invalidate();
            if (host.Session.Current == null) Close();
        }
    }
}
