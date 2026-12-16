using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal sealed partial class TablePage : UserControl
{
    private readonly DirectoryGrid grid = new();
    private readonly EmptyPanel empty = new();
    private readonly Panel content = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly FlowLayoutPanel filters = Ui.Flow();
    private readonly FlowLayoutPanel actions = Ui.Flow();
    private readonly TextBox search = new() { Width = 197 };
    private readonly Dictionary<string, ComboBox> choices = [];
    private readonly Dictionary<string, DateTimePicker> dates = [];
    private readonly Role role;
    private readonly Lookups lookups;
    private readonly bool reports;
    private bool weekly;
    private readonly int academicYear;
    private DateOnly monday = DateOnly.FromDateTime(DateTime.Today).AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
    private readonly System.Windows.Forms.Timer debounce = new() { Interval = 320 };
    private readonly List<Button> selectionActions = [];
    private readonly TextBox room = new() { Width = 94, BorderStyle = BorderStyle.FixedSingle };
    
    private readonly ToolTip tips = Ui.CreateTips();
    private int hovered = -1;
    private bool initializing = true;
    private DataRow? weeklySelection;

    public event EventHandler? ApplyFilter;
    public event EventHandler? ReportChanged;
    public event EventHandler? OpenRecord;
    public event Action<string>? Command;
    public Module Mode { get; private set; }
    public DataRow? Selected => weekly ? weeklySelection : feed ? chosenNotice : grid.CurrentRow?.Tag as DataRow;
    public TableData? Data { get; private set; }
    private Control? weeklyBoard;

    public TablePage(Module mode, Lookups source, Role role, IReadOnlyList<Choice> reportOptions, Filter? initial, int academicYear)
    {
        this.academicYear = academicYear;
        Mode = mode;
        lookups = source;
        this.role = role;
        reports = reportOptions.Count > 0;
        feed = mode == Module.Announcements;
        Dock = DockStyle.Fill;
        Font = Ui.Font(9.5f);
        BackColor = Ui.Background;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var lead = inventory;
        lead.Dock = DockStyle.Fill;
        if (reports)
        {
            var report = Combo(reportOptions, 205);
            var panel = Labeled("ReportType", report);
            panel.Margin = new Padding(0, 0, 12, 8);
            fixedFilters.Controls.Add(panel);
            report.SelectedIndex = Math.Max(0, reportOptions.ToList().FindIndex(x => x.Id == (int)mode));
            report.SelectedIndexChanged += (_, _) =>
            {
                if (report.SelectedItem is not Choice option) return;
                Mode = (Module)option.Id;
                search.Clear();
                BuildFilters(null);
                ReportChanged?.Invoke(this, EventArgs.Empty);
            };
        }
        search.PlaceholderText = Ui.T("Search");
        search.AccessibleName = Ui.T("Search");
        search.Text = initial?.Search ?? "";
        search.BorderStyle = BorderStyle.FixedSingle;
        search.BackColor = Ui.Surface;
        search.ForeColor = Ui.TextColor;
        search.KeyDown += (_, args) =>
        {
            if (args.KeyCode != Keys.Enter) return;
            args.SuppressKeyPress = true;
            ApplyFilter?.Invoke(this, EventArgs.Empty);
        };
        fixedFilters.Controls.Add(Labeled("Search", new InputFrame(search, Design.Symbol("Search"))));

        filters.Dock = DockStyle.Fill;
        actions.Dock = DockStyle.Fill;
        ConfigureFilters();
        debounce.Tick += (_, _) => { debounce.Stop(); ApplyFilter?.Invoke(this, EventArgs.Empty); };
        Disposed += (_, _) => { debounce.Dispose(); tips.Dispose(); exportMenu.Dispose(); };
        search.TextChanged += (_, _) => QueueFilter();
        room.TextChanged += (_, _) => QueueFilter();
        BuildFilters(initial);
        BuildActions();

        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.Resize += (_, _) => AdjustLeadingColumns();
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.SortCompare += (_, e) =>
        {
            if (grid.Rows[e.RowIndex1].Tag is not DataRow a || grid.Rows[e.RowIndex2].Tag is not DataRow b) return;
            var left = a.Values[e.Column.Index];
            var right = b.Values[e.Column.Index];
            e.SortResult = left is IComparable comparable && right != null && left.GetType() == right.GetType() && left is not Enum
                ? comparable.CompareTo(right) : string.Compare(Ui.Display(left), Ui.Display(right), false, Ui.Culture);
            e.Handled = true;
        };
        grid.CellDoubleClick += (_, args) =>
        {
            if (args.RowIndex >= 0 && !reports && CanOpen()) OpenRecord?.Invoke(this, EventArgs.Empty);
        };
        Ui.StyleGrid(grid);
        grid.SelectionChanged += (_, _) => SyncActions();
        grid.CurrentCellChanged += (_, _) => SyncActions();
        grid.CellMouseEnter += (_, e) =>
        {
            if (hovered == e.RowIndex) return;
            var old = hovered;
            hovered = e.RowIndex;
            if (old >= 0 && old < grid.Rows.Count) grid.InvalidateRow(old);
            if (hovered >= 0) grid.InvalidateRow(hovered);
        };
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || grid.Rows[e.RowIndex].Tag is not DataRow row || e.CellStyle == null) return;
            if (e.RowIndex == hovered) e.CellStyle.BackColor = Design.Tint;
            var value = row.Values[e.ColumnIndex];
            if (value is GradeBand or AttendanceStatus or WorkState or bool)
                e.CellStyle.ForeColor = value switch
                {
                    GradeBand.NeedsImprovement or AttendanceStatus.Absent or WorkState.Cancelled or false => Design.Danger,
                    GradeBand.Satisfactory or AttendanceStatus.Late or WorkState.Pending => Design.Amber,
                    GradeBand.Good or WorkState.Planned or AttendanceStatus.Excused => Ui.Accent,
                    _ => Design.Good
                };
        };
        grid.CellPainting += DrawAvatar;
        grid.CellPainting += DrawStatus;
        grid.MouseLeave += (_, _) => { hovered = -1; grid.Invalidate(); };

        empty.Dock = DockStyle.Fill;
        empty.Visible = false;
        content.Controls.Add(grid);
        content.Controls.Add(empty);
        content.BackColor = Ui.Surface;
        layout.Controls.Add(lead, 0, 0);
        layout.Controls.Add(filters, 0, 1);
        layout.Controls.Add(actions, 0, 2);
        content.MinimumSize = new Size(100, 142);
        layout.Controls.Add(content, 0, 3);
        Controls.Add(layout);
        initializing = false;
        SyncActions();
    }

    public Filter Filter => new(Search: search.Text, ClassId: Pick("Class"), SubjectId: Pick("Subject"), StudentId: Pick("Student"),
        AssignmentId: Pick("Assignment"), From: Date("From"), To: Date("To"), Active: Pick("Status") is int value ? value == 1 : null,
        Overdue: Pick("Overdue") == 1, TeacherId: Pick("Teacher"), Day: Pick("Day"), BookId: Pick("Book"),
        Gender: Pick("Gender") is int gender ? (Gender)(gender - 1) : null,
        Assessment: Pick("Assessment") is int type ? (AssessmentType)(type - 1) : null,
        Room: Mode == Module.Timetable && room.Text.Trim().Length > 0 ? room.Text.Trim().ToUpperInvariant() : null,
        Term: Pick("Term"), Year: academicYear, Category: Pick("Category") is int n ? lookups.Categories[n - 1] : null);

    public string FilterSummary()
    {
        var entries = choices.Where(x => Pick(x.Key) != null).Select(x => $"{Ui.T(x.Key)} · {x.Value.Text}").ToList();
        entries.AddRange(dates.Where(x => x.Value.Checked).Select(x => $"{Ui.T(x.Key)} · {x.Value.Text}"));
        if (search.Text.Trim().Length != 0) entries.Add($"{Ui.T("Search")} · {search.Text.Trim()}");
        if (!string.IsNullOrWhiteSpace(Filter.Room)) entries.Add($"{Ui.T("Classroom")} · {Filter.Room}");
        return entries.Count > 0 ? string.Join("    /    ", entries) : Ui.T("AllRecords");
    }

    public void Render(TableData data)
    {
        Data = data;
        grid.SuspendLayout();
        UpdateFilterLabel();
        hovered = -1;
        InventorySummary(data);
        grid.Rows.Clear();
        grid.Columns.Clear();
        foreach (var heading in data.Headers)
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = heading, HeaderText = Ui.T(heading),
                SortMode = DataGridViewColumnSortMode.Automatic, MinimumWidth = Math.Max(TextRenderer.MeasureText(Ui.T(heading), grid.ColumnHeadersDefaultCellStyle.Font).Width + 29, heading switch
                {
                    "Level" => 177,
                    "Day" or "Guardian" or "Notes" or "Author" or "ISBN" or "Category" or "Phone" or "GuardianPhone" => 174,
                    "Supervisor" or "Specialization" or "Assessment" or "Subject" or "Student" or "Teacher" => 183,
                    "Title" or "BookTitle" => 277,
                    "Email" => 243,
                    "FirstName" or "LastName" or "RegistrationNumber" or "Status" => 142,
                    "Active" => 96,
                    "Class" or "Score" or "Count" => 72,
                    _ => 112
                }),
                FillWeight = heading is "Student" or "Subject" or "BookTitle" or "Title" ? 135 : 100 });
        if (Mode == Module.Announcements) grid.Columns["Body"]!.Visible = false;
        if (Mode is Module.Students or Module.Teachers or Module.Books)
            grid.Columns[0].DefaultCellStyle.Padding = new Padding(39, 0, 3, 0);
        if (Mode == Module.Grades)
        {
            grid.Columns["Score"]!.DisplayIndex = 4;
            grid.Columns["Level"]!.DisplayIndex = 5;
        }
        if (Mode == Module.Students)
        {
            grid.Columns["RegistrationNumber"]!.DisplayIndex = 2;
            grid.Columns["Active"]!.DisplayIndex = 4;
        }
        if (Mode == Module.Teachers)
        {
            grid.Columns["Specialization"]!.DisplayIndex = 2;
            grid.Columns["Active"]!.DisplayIndex = 3;
        }
        var active = Array.IndexOf(data.Headers, "Active");
        foreach (var row in data.Rows)
        {
            var values = row.Values.Select(Ui.Display).Cast<object>().ToArray();
            if (active >= 0 && row.Values[active] is bool enabled)
                values[active] = Ui.T(enabled ? "Active" : "Inactive");
            if (Mode == Module.Audit)
            {
                values[2] = Ui.T(values[2].ToString() switch { "SignIn" => "SignInLog", "Deleted" => "DeletedLog", var key => key! });
                values[3] = Ui.T(values[3].ToString()!);
            }
            var index = grid.Rows.Add(values);
            grid.Rows[index].Tag = row;
        }
        grid.ColumnHeadersHeight = Math.Max(40, grid.Font.Height + 19);
        // Leave the next field entirely beyond the scroll edge instead of showing half its heading.
        AdjustLeadingColumns();
        grid.ClearSelection();
        grid.CurrentCell = null;
        grid.ResumeLayout();
        UpdateDisplay();
        SyncActions();
    }

    private bool fitting;
    private void AdjustLeadingColumns()
    {
        if (fitting || grid.Columns.Count == 0 || grid.Width < 400 || grid.IsDisposed) return;
        fitting = true;
        try
        {
            var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToArray();
            var width = grid.ClientSize.Width - (grid.Rows.Count * grid.RowTemplate.Height + grid.ColumnHeadersHeight >
                grid.ClientSize.Height - SystemInformation.HorizontalScrollBarHeight ? SystemInformation.VerticalScrollBarWidth : 0);
            var remaining = width;
            var visible = 0;
            bool full = false;
            foreach (var column in columns)
            {
                column.Tag ??= column.MinimumWidth;
                int natural = (int)column.Tag;
                if (column.MinimumWidth != natural) column.MinimumWidth = natural;
                if (!full && remaining >= natural) { remaining -= natural; visible++; }
                else full = true;
            }
            if (visible >= columns.Length || visible < 2 || remaining < 2) return;
            for (int i = 0; i < visible; i++)
            {
                int extra = remaining / (visible - i);
                columns[i].MinimumWidth += extra;
                remaining -= extra;
            }
        }
        finally { fitting = false; }
    }

    public void SelectId(int id)
    {
        var row = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(x => x.Tag is DataRow data && data.Id == id);
        if (row == null) return;
        grid.CurrentCell = row.Cells[0];
        row.Selected = true;
        if (!row.Displayed) grid.FirstDisplayedScrollingRowIndex = row.Index;
    }

    private void QueueFilter()
    {
        if (initializing || IsDisposed) return;
        debounce.Stop();
        debounce.Start();
    }

    private void SyncActions()
    {
        foreach (var action in selectionActions)
        {
            var row = Selected;
            action.Enabled = row != null;
            if (action.Tag is "Archive")
            {
                var active = row == null || row.Values[Mode == Module.Books ? 7 : Mode == Module.Students ? 9 : 4] is true;
                action.Text = Ui.T(active ? "Archive" : "Unarchive");
            }
            if (row != null && action.Tag is "Return" or "Extend") action.Enabled = row.Values[4] == null;
            if (row != null && action.Tag is "Results" or "CancelWork") action.Enabled = row.Values[4] is not WorkState.Cancelled;
        }
    }

    public void ToggleWeekly()
    {
        if (Mode == Module.Announcements) feed = !feed;
        else weekly = !weekly;
        BuildActions();
        UpdateDisplay();
    }

    public bool Expanded => expanded;
    public bool IsNoticeList => Mode == Module.Announcements && !feed;
    public DateOnly FirstDay => monday;

    public void RestoreView(bool showFilters, DateOnly? firstDay, bool showList, bool showWeek, int? selection)
    {
        if (showFilters) { expanded = true; ShowFilters(); }
        if (firstDay != null) monday = firstDay.Value;
        if (showWeek || showList)
        {
            weekly = showWeek;
            feed = false;
            BuildActions();
        }
        if (showWeek || showList || (feed && selection.HasValue)) UpdateDisplay(selection);
        if (selection.HasValue && !feed && !weekly) SelectId(selection.Value);
    }

    public void ChooseFilter(Filter filter)
    {
        search.Text = filter.Search;
        BuildFilters(filter);
    }

    private bool CanOpen() => Mode is Module.Announcements or Module.Exams or Module.Homework or Module.Events ||
        role == Role.Administrator && Mode is Module.Students or Module.Teachers or Module.Classes or Module.Subjects or
            Module.Assignments or Module.Grades or Module.Attendance or Module.Timetable or Module.Books or Module.Accounts ||
        role == Role.Teacher && Mode is Module.Grades or Module.Attendance;

    private void UpdateDisplay(int? selection = null)
    {
        weeklyBoard?.Dispose();
        weeklyBoard = null;
        weeklySelection = null;
        chosenNotice = null;
        grid.Visible = !weekly && !feed && Data?.Rows.Count > 0;
        empty.Visible = Data?.Rows.Count == 0;
        SyncActions();
        if ((weekly || feed) && Data?.Rows.Count > 0)
        {
            var week = feed ? AnnouncementsBoard(selection) : WeeklyBoard(selection);
            weeklyBoard = week;
            content.Controls.Add(week);
            week.BringToFront();
            NativeTheme.Apply(week);
        }
        if (empty.Visible) empty.BringToFront();
    }


    private void DrawAvatar(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != 0 || Mode is not (Module.Students or Module.Teachers or Module.Books) ||
            grid.Rows[e.RowIndex].Tag is not DataRow row || e.Graphics == null) return;
        e.Paint(e.CellBounds, DataGridViewPaintParts.All);
        var name = Mode == Module.Books ? row.Values[0]?.ToString() : $"{row.Values[0]} {row.Values[1]}";
        var rect = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 27) / 2, 27, 27);
        var ink = Design.AvatarColor(name ?? "");
        var state = e.Graphics.Save();
        e.Graphics.SetClip(e.ClipBounds, System.Drawing.Drawing2D.CombineMode.Intersect);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var circle = new SolidBrush(Design.Mix(Ui.Surface, ink, Ui.Dark ? .19f : .11f));
        e.Graphics.FillEllipse(circle, rect);
        using var font = Ui.Font(8, FontStyle.Bold);
        TextRenderer.DrawText(e.Graphics, Design.Initials(name ?? ""), font, rect, ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        e.Graphics.Restore(state);
        e.Handled = true;
    }

    private void DrawStatus(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is not { } g || e.CellStyle is not { } style ||
            grid.Rows[e.RowIndex].Tag is not DataRow row || row.Values[e.ColumnIndex] is not (AttendanceStatus or GradeBand or WorkState or bool)) return;
        var color = row.Values[e.ColumnIndex] is bool overdue && grid.Columns[e.ColumnIndex].Name == "Overdue"
            ? overdue ? Design.Danger : Ui.Muted : style.ForeColor;
        e.Paint(e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
        var text = e.FormattedValue?.ToString() ?? "";
        using var font = new Font("Segoe UI Semibold", 8.6f);
        int width = Math.Min(e.CellBounds.Width - 12, TextRenderer.MeasureText(text, font).Width + 13);
        if (width < 6) return;
        var bounds = new Rectangle(e.CellBounds.Left + 7, e.CellBounds.Top + (e.CellBounds.Height - 26) / 2, width, 26);
        var state = g.Save();
        g.SetClip(e.ClipBounds, System.Drawing.Drawing2D.CombineMode.Intersect);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var pill = Design.Rounded(bounds, 7);
        using var fill = new SolidBrush(Design.Mix(Ui.Surface, color, Ui.Dark ? .15f : .09f));
        g.FillPath(fill, pill);
        TextRenderer.DrawText(g, text, font, bounds, color, Design.Center | TextFormatFlags.PreserveGraphicsClipping);
        g.Restore(state);
        e.Handled = true;
    }
}
