using System.Drawing.Drawing2D;
using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm
{
    private async Task DashboardAsync()
    {
        var data = await Service.GetDashboardAsync();
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Ui.Background };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = false,
            ColumnCount = 1, Margin = Padding.Empty, Padding = new Padding(0, 0, 10, 0) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var insights = await Service.InsightsAsync();
        var admin = Role == Role.Administrator;
        var student = Role == Role.Student;
        int Px(int size) => (int)Math.Round(size * DeviceDpi / 96d);
        void Section(Control control, int height)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(height)));
            layout.Controls.Add(control, 0, layout.RowCount++);
            layout.Height += Px(height);
        }
        layout.Height = 0;
        var quick = Ui.Flow();
        quick.Dock = DockStyle.Fill;
        void Shortcut(string key, Func<Task> action, bool primary = false)
        {
            var button = Ui.Button(Ui.T(key), primary, Design.Symbol(key));
            button.Click += async (_, _) => await RunAsync(action);
            quick.Controls.Add(button);
        }
        async Task Add(Module mode)
        {
            if (await RecordEditors.EditAsync(this, Service, mode, 0, new())) await AfterSave();
        }
        async Task AfterSave()
        {
            await RefreshAsync();
            notification.Text = Ui.T("Saved");
        }
        if (admin)
        {
            Shortcut("NewStudent", () => Add(Module.Students), true);
            Shortcut("NewTeacher", () => Add(Module.Teachers));
        }
        if (!student)
        {
            Shortcut("NewGrade", async () => { if (await ResultsEditorAsync(null)) await AfterSave(); }, !admin);
            Shortcut("Session", async () => { if (await AttendanceEditor.ShowAsync(this, Service, null, Today)) await AfterSave(); });
        }
        if (admin) Shortcut("NewNotice", () => Add(Module.Announcements));
        if (student) Shortcut("Grades", () => NavigateAsync("Grades"), true);
        if (!admin) Shortcut("Homework", () => NavigateAsync("Homework"));
        Shortcut("Timetable", () => NavigateAsync("Timetable"));
        if (!admin) Shortcut("Calendar", () => NavigateAsync("Calendar"));
        Section(quick, 39);
        var first = Grid(admin ? 5 : student ? 3 : 4, Px(89));
        var second = Grid(student ? 3 : 4, Px(68));
        void Metric(TableLayoutPanel row, string label, object? value, string glyph, string page, string hint, Color color, Filter? filter = null)
        {
            var tile = new MetricTile(Ui.T(label), Ui.Display(value), glyph, hint, color, row == second);
            tile.Click += async (_, _) => await RunAsync(() => NavigateAsync(page, filter));
            tips.SetToolTip(tile, tile.AccessibleName);
            tile.Disposed += (_, _) => tips.SetToolTip(tile, null);
            row.Controls.Add(tile);
        }
        string Percent(double? rate) => rate == null ? "—" : Ui.Display(Math.Round(rate.Value, 1)) + "%";
        var year = $"{school.Profile.Year} / {school.Profile.Year + 1}";
        if (admin)
        {
            Metric(first, "ActiveStudents", data.Students, "\uE77B", "Students", Ui.T("Students"), Ui.Accent, new(Active: true));
            Metric(first, "ActiveTeachers", data.Teachers, "\uE716", "Teachers", Ui.T("Teachers"), Design.Good, new(Active: true));
        }
        if (!student)
        {
            Metric(first, "Classes", data.Classes, "\uE8A7", admin ? "Classes" : "Assignments", year, Design.Amber);
            Metric(first, "Subjects", data.Subjects, "\uE82D", admin ? "Subjects" : "Assignments", year, Ui.Accent);
        }
        if (!admin) Metric(first, "TodayLessons", insights.Schedule.Rows.Count, "\uE823", "Timetable", Ui.T("Today"), Ui.Accent);
        if (student) Metric(first, "OverallAttendance", Percent(insights.Rate), "\uE73E", "Attendance", Ui.T("AttendanceHistory"), Design.Good);
        else Metric(first, "AttendanceToday", Percent(data.Today.Rate), "\uE73E", "Attendance", Ui.Display(Today), Design.Good, new(From: Today, To: Today));
        Metric(student ? first : second, "Average", data.AverageGrade, "\uE9D9", "Grades", Ui.T("GradesHint"), Ui.Accent);
        Metric(second, "UpcomingExams", insights.ExamCount, "\uE70F", "Exams", Ui.T("Calendar"), Design.Amber, new(From: Today, Active: true));
        if (Role == Role.Teacher)
        {
            Metric(second, "PendingGrades", insights.PendingGrades, "\uE8A5", "Homework", Ui.T("PendingWork"), Design.Amber, new(Active: true, To: Today));
            Metric(second, "AttendanceTasks", insights.AttendanceTasks, "\uE73A", "Attendance", Ui.T("Today"), Design.Good, new(From: Today, To: Today));
        }
        else
        {
            Metric(second, "ActiveLoans", insights.LoanCount, "\uE736", "Loans", Ui.T("Library"), Design.Good, new(Active: true));
            Metric(second, "OverdueBooks", insights.OverdueCount, "\uE7BA", "Loans", Ui.T("Library"), Design.Danger, new(Overdue: true));
        }
        Section(first, 89);
        Section(second, 68);

        void Pair(Control left, Control right, int height = 211)
        {
            var grid = Grid(2, Px(height));
            grid.Controls.Add(left);
            grid.Controls.Add(right);
            Section(grid, height);
        }
        Control Upcoming(string name, Module module) => ListCard(name, insights.Upcoming.Where(x => x.Module == module)
            .Select(x => $"{Ui.Display(x.Start)}    ·    {x.Title}"));
        var schedule = ListCard("TodayLessons", insights.Schedule.Rows.Select(x => $"{Ui.Display(x.Values[1])}    ·    {x.Values[3]}    ·    {x.Values[5]}    ·    {x.Values[6]}"));
        if (!admin) Pair(schedule, Upcoming("Deadlines", Module.Homework), 181);
        Pair(ChartCard("WeeklyAttendance", data.WeeklyAttendance, 100),
            student ? ChartCard("RecentGrades", insights.RecentGrades.Reverse().ToArray(), 100) :
            ChartCard("GradeDistribution", data.GradeDistribution, Math.Max(1, data.GradeDistribution.Max(x => x.Value))));
        Pair(AnnouncementCard(data.Announcements), Upcoming("UpcomingExams", Module.Exams));
        Pair(ChartCard("Monthly", insights.Monthly, 100), ChartCard("BySubject", insights.BySubject, 100));
        if (!student)
        {
            Pair(ChartCard("ByClass", insights.ByClass, 100), admin ?
                ChartCard("EnrollmentTrend", insights.Enrollment, Math.Max(1, insights.Enrollment.Max(x => x.Value))) : Upcoming("UpcomingEvents", Module.Events));
            Pair(ListCard("TopStudents", data.Rankings.Select(x => $"{x.Label}   ·   {Ui.Display(x.Value)}")),
                ListCard("AttendanceAttention", insights.Attention));
        }
        if (admin)
        {
            Pair(schedule, Upcoming("Deadlines", Module.Homework));
            Pair(ListCard("RecentStudents", data.RecentStudents), ListCard("OverdueBooks", data.Overdue));
            Section(Upcoming("UpcomingEvents", Module.Events), 183);
        }
        if (student) Pair(ListCard("BorrowedBooks", insights.Borrowed), Upcoming("UpcomingEvents", Module.Events));
        void FitActions()
        {
            var height = Math.Max(Px(39), quick.GetPreferredSize(new Size(Math.Max(320, scroll.ClientSize.Width - 20), 0)).Height + 3);
            if (height == layout.RowStyles[0].Height) return;
            layout.RowStyles[0].Height = height;
            layout.Height = layout.RowStyles.Cast<RowStyle>().Sum(x => (int)x.Height);
        }
        scroll.Resize += (_, _) => FitActions();
        var oldScroll = stage.Controls.OfType<Panel>().FirstOrDefault();
        scroll.Controls.Add(layout);
        stage.Controls.Add(scroll);
        scroll.BringToFront();
        FitActions();
        NativeTheme.Apply(scroll);
        if (oldScroll != null && oldScroll != scroll)
        {
            var oldPosition = oldScroll.AutoScrollPosition;
            oldScroll.Dispose();
            scroll.AutoScrollPosition = new Point(-oldPosition.X, -oldPosition.Y);
        }
        notification.Text = $"{Today.ToString("dddd, dd MMMM yyyy", Ui.Culture)}   ·   {Ui.T("DbReady")}   ·   {Ui.T(Role.ToString())}   ·   {school.Profile.Year}/{school.Profile.Year + 1}   ·   {Ui.T("Term")} {school.Profile.Term}";
    }

    private static TableLayoutPanel Grid(int columns, int rowHeight, int rows = 1)
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = Padding.Empty };
        SetGrid(grid, columns, rows, rowHeight);
        return grid;
    }

    private static void SetGrid(TableLayoutPanel grid, int columns, int rows, int rowHeight)
    {
        grid.ColumnCount = columns;
        grid.RowCount = rows;
        grid.ColumnStyles.Clear();
        grid.RowStyles.Clear();
        grid.Height = rowHeight * rows;
        for (var i = 0; i < columns; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        for (var i = 0; i < rows; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
    }

    internal static Control ChartCard(string title, IReadOnlyList<ChartPoint> points, double maximum)
    {
        var card = new SurfaceCard { Height = 234, Dock = DockStyle.Fill, Padding = new Padding(12, 10, 12, 7) };
        var plot = new BarChart(points, maximum, title) { Dock = DockStyle.Fill, AccessibleName = Ui.T(title) };
        var name = Ui.Label(Ui.T(title) + (title is "WeeklyAttendance" or "Monthly" ? "  (%)" : ""), 10.5f, bold: true);
        name.AutoSize = false;
        name.Dock = DockStyle.Top;
        name.Height = 35;
        card.Controls.Add(plot);
        card.Controls.Add(name);
        return card;
    }

    private Control AnnouncementCard(IReadOnlyList<Announcement> rows)
    {
        var (card, list) = ListSurface("RecentAnnouncements");
        if (rows.Count == 0) list.Controls.Add(Ui.Label(Ui.T("NoData"), muted: true));
        foreach (var item in rows)
        {
            var itemButton = Ui.Button($"{Ui.Display(item.PublishedOn)}   {item.Title}");
            itemButton.AutoSize = false;
            list.Resize += (_, _) => itemButton.Width = Math.Max(98, list.ClientSize.Width - 20);
            itemButton.Width = Math.Max(98, list.ClientSize.Width - 20);
            tips.SetToolTip(itemButton, item.Title);
            itemButton.Disposed += (_, _) => tips.SetToolTip(itemButton, null);
            itemButton.Click += async (_, _) => await RunAsync(() => ShowAnnouncementAsync(item.Id));
            list.Controls.Add(itemButton);
        }
        return card;
    }

    private static Control ListCard(string title, IEnumerable<string> rows)
    {
        var (card, list) = ListSurface(title);
        var values = rows.ToArray();
        if (values.Length == 0) list.Controls.Add(Ui.Label(Ui.T("NoData"), muted: true));
        foreach (var row in values)
        {
            var label = Ui.Label(row, 9.5f);
            void Fit() => label.MaximumSize = new Size(Math.Max(140, list.ClientSize.Width - 22), 0);
            list.Resize += (_, _) => Fit();
            Fit();
            label.Margin = new Padding(0, 0, 0, 7);
            list.Controls.Add(label);
        }
        return card;
    }

    private static (SurfaceCard, FlowLayoutPanel) ListSurface(string title)
    {
        var card = new SurfaceCard { Height = 212, Dock = DockStyle.Fill, Padding = new Padding(13, 9, 13, 7) };
        var list = Ui.Flow(vertical: true);
        list.AutoSize = false;
        list.AutoScroll = true;
        list.WrapContents = false;
        list.Dock = DockStyle.Fill;
        var name = Ui.Label(Ui.T(title), 10.5f, bold: true);
        name.AutoSize = false;
        name.Dock = DockStyle.Top;
        name.Height = 33;
        card.Controls.Add(list);
        card.Controls.Add(name);
        return (card, list);
    }
}

internal sealed class MetricTile : Button
{
    private readonly string label, value, glyph, hint;
    private readonly Color color;
    private readonly bool compact;
    private bool hover;
    public MetricTile(string label, string value, string glyph, string hint, Color color, bool compact)
    {
        this.label = label;
        this.compact = compact;
        this.value = value;
        this.glyph = glyph;
        this.hint = hint;
        this.color = color;
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        Margin = new Padding(0, 0, 10, 10);
        Cursor = Cursors.Hand;
        AccessibleName = $"{label} · {value} · {hint}";
        MouseEnter += (_, _) => { hover = true; Invalidate(); };
        MouseLeave += (_, _) => { hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 30 || Height < 30) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Ui.Background);
        using var shape = Design.Rounded(new Rectangle(1, 1, Width - 3, Height - 3));
        using var bg = new SolidBrush(hover ? Design.Mix(Ui.Surface, color, .055f) : Ui.Surface);
        using var border = new Pen(hover || Focused ? color : Ui.Border);
        g.FillPath(bg, shape);
        g.DrawPath(border, shape);
        int Px(int n) => (int)(n * DeviceDpi / 96f);
        var showIcon = Width > Px(132);
        var iconSize = Px(compact ? 27 : 30);
        var rect = new Rectangle(Width - iconSize - Px(11), (Height - iconSize) / 2, iconSize, iconSize);
        var textWidth = (showIcon ? rect.Left : Width) - Px(15);
        using var small = new Font("Segoe UI Semibold", Width < Px(175) ? 8.4f : 9.2f);
        using var number = Ui.Font(compact ? 14f : 17f, FontStyle.Bold);
        using var symbol = Design.IconFont(compact ? 10 : 12);
        var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        var top = (Height - small.Height - number.Height - 4) / 2;
        var labelWidth = TextRenderer.MeasureText(label, small).Width;
        if (labelWidth > textWidth + 4)
        {
            showIcon = !compact && Width > Px(139) && TextRenderer.MeasureText(value, number).Width < textWidth;
            rect.Y = top + small.Height;
            textWidth = Width - Px(18);
        }
        var twoLines = labelWidth > textWidth + 4;
        var titleHeight = small.Height;
        if (twoLines)
        {
            showIcon = false;
            titleHeight *= 2;
            top = (Height - titleHeight - number.Height - 4) / 2;
        }
        var labelFlags = twoLines ? TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding : flags;
        TextRenderer.DrawText(g, label, small, new Rectangle(Px(11), top, textWidth, titleHeight), Ui.Muted, labelFlags);
        TextRenderer.DrawText(g, value, number, new Rectangle(Px(10), top + titleHeight + 3, textWidth, number.Height), Ui.TextColor, flags);
        if (!showIcon) return;
        using var chip = Design.Rounded(rect, 9);
        using var tint = new SolidBrush(Design.Mix(Ui.Surface, color, .12f));
        g.FillPath(tint, chip);
        TextRenderer.DrawText(g, glyph, symbol, rect, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

internal sealed class SurfaceCard : Panel
{
    public SurfaceCard(bool interactive = false)
    {
        DoubleBuffered = true;
        if (interactive)
        {
            SetStyle(ControlStyles.Selectable, true);
            AccessibleRole = AccessibleRole.ListItem;
            TabStop = true;
            GotFocus += (_, _) => Invalidate();
            LostFocus += (_, _) => Invalidate();
        }
        BackColor = Ui.Surface;
        Margin = new Padding(0, 0, 10, 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 16 || Height <= 16) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Design.Rounded(new RectangleF(.5f, .5f, Width - 1.5f, Height - 1.5f), 8);
        using var border = new Pen(Ui.Border);
        e.Graphics.DrawPath(border, path);
        if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -5, -5), Ui.TextColor, BackColor);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 16 || Height <= 16) return;
        using var rounded = new GraphicsPath();
        rounded.AddArc(0, 0, 16, 16, 180, 90);
        rounded.AddArc(Width - 16, 0, 16, 16, 270, 90);
        rounded.AddArc(Width - 16, Height - 16, 16, 16, 0, 90);
        rounded.AddArc(0, Height - 16, 16, 16, 90, 90);
        rounded.CloseFigure();
        var old = Region;
        Region = new Region(rounded);
        old?.Dispose();
    }
}
