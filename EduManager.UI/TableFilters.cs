using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal sealed partial class TablePage : UserControl
{
    private readonly FlowLayoutPanel fixedFilters = Ui.Flow();
    private readonly ActionButton extra = Ui.Button(Ui.T("MoreFilters"), false, Design.Symbol("Filters"));
    private readonly ActionButton clear = Ui.Button(Ui.T("Reset"));
    private bool expanded;
    private readonly List<Control> advanced = [];
    private readonly ContextMenuStrip exportMenu = new();

    private void ConfigureFilters()
    {
        extra.Click += (_, _) => { expanded = !expanded; ShowFilters(); };
        clear.Click += (_, _) =>
        {
            search.Clear();
            BuildFilters(null);
            ApplyFilter?.Invoke(this, EventArgs.Empty);
        };
        using var label = Ui.Font(8.5f, FontStyle.Bold);
        foreach (var button in new[] { extra, clear })
            button.Margin = new Padding(0, label.Height + 3, 7, 7);
        exportMenu.BackColor = Ui.Surface;
        exportMenu.ForeColor = Ui.TextColor;
        exportMenu.ShowImageMargin = false;
        exportMenu.Renderer = new ToolStripProfessionalRenderer(new MenuColors());
        exportMenu.Font = Font;
        inventory.Margin = Padding.Empty;
        filters.BackColor = Ui.Surface;
        fixedFilters.WrapContents = true;
        filters.SizeChanged += (_, _) => fixedFilters.MaximumSize = new Size(Math.Max(220, filters.ClientSize.Width - 25), 0);
        filters.Padding = new Padding(12, 9, 4, 3);
        actions.Padding = new Padding(0, 9, 0, 3);
    }

    private void BuildFilters(Filter? initial)
    {
        initializing = true;
        filters.SuspendLayout();
        filters.Controls.Remove(fixedFilters);
        filters.Controls.Remove(extra);
        filters.Controls.Remove(clear);
        advanced.Clear();
        room.Parent?.Controls.Remove(room);
        foreach (var control in filters.Controls.Cast<Control>().ToArray()) control.Dispose();
        filters.Controls.Add(fixedFilters);
        choices.Clear();
        dates.Clear();
        var module = Mode;
        if (module == Module.Books) AddChoice("Category", lookups.Categories.Select((x, index) => new Choice(index + 1, x)), lookups.Categories.ToList().IndexOf(initial?.Category ?? "") + 1);
        if (module == Module.Students)
            AddChoice("Gender", Enum.GetValues<Gender>().Select(x => new Choice((int)x + 1, Ui.Display(x))), initial?.Gender == null ? null : (int)initial.Gender + 1);
        if (module == Module.Grades)
        {
            AddChoice("Assessment", Enum.GetValues<AssessmentType>().Select(x => new Choice((int)x + 1, Ui.Display(x))),
                initial?.Assessment == null ? null : (int)initial.Assessment + 1);
            AddChoice("Term", [new(1, Ui.T("FirstTerm")), new(2, Ui.T("SecondTerm"))], initial?.Term);
        }
        if (module == Module.Timetable)
        {
            room.Text = initial?.Room ?? "";
            Design.StyleInput(room);
            filters.Controls.Add(Labeled("Classroom", new InputFrame(room)));
        }
        if (module is Module.Exams or Module.Homework or Module.Students or Module.Assignments or Module.Grades or Module.Attendance or Module.Timetable or Module.Loans or
            Module.ClassStatistics or Module.GradeStatistics or Module.AttendanceStatistics or Module.Rankings)
            AddChoice("Class", lookups.Classes, initial?.ClassId);
        if (module is Module.Exams or Module.Homework or Module.Assignments or Module.Grades or Module.Attendance or Module.Timetable or
            Module.GradeStatistics or Module.AttendanceStatistics or Module.Rankings)
            AddChoice("Subject", lookups.Subjects, initial?.SubjectId);
        if (role != Role.Student && (reports && module is Module.Exams or Module.Homework || module is Module.Grades or Module.Attendance or Module.Loans or Module.GradeStatistics or Module.AttendanceStatistics or Module.Rankings))
            AddChoice("Student", lookups.Students.Select(x => new Choice(x.Id, x.Label)), initial?.StudentId);
        if (role == Role.Administrator && module is (Module.Assignments or Module.Timetable or Module.Grades or Module.Exams or Module.Homework))
            AddChoice("Teacher", lookups.Teachers, initial?.TeacherId);
        if (module == Module.Timetable)
            AddChoice("Day", Enumerable.Range(1, 5).Select(x => new Choice(x, Ui.T(((DayOfWeek)x).ToString()))), initial?.Day);
        if (module is Module.Students or Module.Teachers or Module.Accounts or Module.Books or Module.Loans or Module.Exams or Module.Homework || module == Module.Announcements && role == Role.Administrator)
            AddChoice("Status", [new(1, Ui.T("Active")), new(2, Ui.T("Inactive"))], initial?.Active is bool status ? status ? 1 : 2 : null);
        if (module == Module.Loans)
        {
            if (role == Role.Administrator) AddChoice("Book", lookups.Books, initial?.BookId);
            AddChoice("Overdue", [new(1, Ui.T("Overdue"))], initial?.Overdue == true ? 1 : null);
        }
        if (reports && module == Module.ClassStatistics || module is Module.Events or Module.Exams or Module.Homework or Module.Grades or Module.Attendance or Module.Loans or Module.Announcements or Module.Audit or
            Module.GradeStatistics or Module.AttendanceStatistics or Module.Rankings)
        {
            AddDate("From", initial?.From);
            AddDate("To", initial?.To);
        }
        initializing = false;
        debounce.Stop();
        if (initial?.AssignmentId is int assignment && module is Module.Grades or Module.Attendance)
            AddChoice("Assignment", lookups.Assignments.Select(x => new Choice(x.Id, x.Label)), assignment);

        var groups = filters.Controls.Cast<Control>().Where(c => c != fixedFilters).OrderBy(c => c.Tag switch
        {
            "Class" => 0, "Subject" => 1, "Status" => 2, "Student" => 3, "Assignment" => 4, _ => 5
        }).ToList();
        int visible = reports ? 2 : 3;
        for (var i = 0; i < groups.Count; i++)
        {
            filters.Controls.SetChildIndex(groups[i], i + 1);
            if (i >= visible) advanced.Add(groups[i]);
        }
        if (advanced.Count > 0)
        {
            filters.Controls.Add(extra);
            filters.Controls.SetChildIndex(extra, visible + 1);
        }
        filters.Controls.Add(clear);
        filters.Controls.SetChildIndex(clear, Math.Min(groups.Count, visible) + (advanced.Count > 0 ? 2 : 1));
        ShowFilters();
        filters.ResumeLayout(true);
    }

    private void ShowFilters()
    {
        filters.SuspendLayout();
        foreach (var control in advanced) control.Visible = expanded;
        UpdateFilterLabel();
        filters.ResumeLayout(true);
    }

    private void UpdateFilterLabel()
    {
        if (advanced.Count == 0) return;
        var used = advanced.Count(c => c.Tag is string key && (Pick(key) != null || Date(key) != null ||
            key == "Classroom" && !string.IsNullOrWhiteSpace(room.Text)));
        extra.Text = Ui.T("MoreFilters") + (used > 0 ? $" ({used})" : "");
        Ui.PaintButton(extra, expanded || used > 0);
        tips.SetToolTip(extra, FilterSummary());
    }

    private void BuildActions()
    {
        selectionActions.Clear();
        foreach (var control in actions.Controls.Cast<Control>().ToArray()) control.Dispose();
        exportMenu.Items.Clear();
        if (reports)
        {
            foreach (var key in new[] { "Analytics", "ExportCsv", "ExportExcel", "ExportPdf", "PrintPreview", "Print" }) AddAction(key, () => Command?.Invoke(key), key == "Analytics");
            return;
        }
        if (Mode == Module.Announcements) AddAction(feed ? "ShowList" : "NewsFeed", ToggleWeekly);
        if (weekly)
        {
            AddAction("Previous", () => { monday = monday.AddDays(-7); UpdateDisplay(); });
            AddAction("CurrentWeek", () => { monday = DateOnly.FromDateTime(DateTime.Today).AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7)); UpdateDisplay(); });
            AddAction("Next", () => { monday = monday.AddDays(7); UpdateDisplay(); });
        }
        var keys = Mode switch
        {
            Module.Students when role == Role.Administrator => new[] { "Add", "Edit", "Profile", "Archive", "Delete", "StudentAccount" },
            Module.Teachers when role == Role.Administrator => new[] { "Add", "Edit", "Profile", "Archive", "Delete", "TeacherAccount", "Assignments", "Timetable" },
            Module.Classes when role == Role.Administrator => new[] { "Add", "Edit", "Profile", "Delete" },
            Module.Books when role == Role.Administrator => new[] { "Add", "Edit", "Archive", "LoanHistory", "Delete" },
            Module.Events when role == Role.Administrator => new[] { "Add", "View", "Edit", "Delete" },
            Module.Exams or Module.Homework when role != Role.Student => new[] { "Add", "View", "Edit", "Results", "CancelWork" },
            Module.Events or Module.Exams or Module.Homework => new[] { "View" },
            Module.Subjects or Module.Assignments when role == Role.Administrator => new[] { "Add", "Edit", "Delete" },
            Module.Grades when role != Role.Student => new[] { "Add", "Bulk", "Edit", "Delete" },
            Module.Attendance when role != Role.Student => new[] { "Session", "Edit" },
            Module.Timetable when role == Role.Administrator => new[] { "Add", "Edit", "Delete", weekly ? "ShowList" : "WeeklyView" },
            Module.Timetable => new[] { weekly ? "ShowList" : "WeeklyView" },
            Module.Loans when role == Role.Administrator => new[] { "Borrow", "Return", "Extend" },
            Module.Announcements when role == Role.Administrator => new[] { "Add", "Edit", "Delete", "View" },
            Module.Announcements => new[] { "View" },
            Module.Accounts when role == Role.Administrator => new[] { "Add", "Edit" },
            _ => Array.Empty<string>()
        };
        foreach (var key in keys) AddAction(key, () => Command?.Invoke(key), key is "Add" or "Session" or "Borrow");
        if (Mode is Module.Grades or Module.Attendance or Module.Exams or Module.Homework) AddAction("Analytics", () => Command?.Invoke("Analytics"));
        if (Mode is Module.Students or Module.Teachers or Module.Timetable or Module.Grades or Module.Books or Module.Attendance)
        {
            foreach (var key in new[] { "ExportCsv", "ExportExcel", "Print" })
            {
                var item = exportMenu.Items.Add(Ui.T(key), null, (_, _) => Command?.Invoke(key));
                item.Padding = new Padding(12, 7, 12, 7);
                item.ForeColor = Ui.TextColor;
            }
            AddAction("ExportMenu", () =>
            {
                var target = actions.Controls.Cast<Button>().First(b => Equals(b.Tag, "ExportMenu"));
                exportMenu.Show(target, new Point(0, target.Height + 2));
            });
        }
        SyncActions();
    }

    private void AddAction(string key, Action action, bool primary = false)
    {
        var button = Ui.Button(Ui.T(key), primary, primary || key is "ExportMenu" or "Analytics" or "WeeklyView" or "Bulk" or "ShowList" ? Design.Symbol(key) : "");
        button.Tag = key;
        button.Padding = new Padding(6, 0, 6, 0);
        if (key is "Delete" or "CancelWork") button.ForeColor = Design.Danger;
        if (key is "View" or "Profile" or "Edit" or "Delete" or "Archive" or "TeacherAccount" or "StudentAccount" or "Assignments"
            or "Timetable" or "Results" or "CancelWork" or "LoanHistory" or "Extend" or "Return") selectionActions.Add(button);
        button.Click += (_, _) => action();
        actions.Controls.Add(button);
    }

    private static ComboBox Combo(IEnumerable<Choice> options, int width)
    {
        var box = new SchoolCombo { DropDownWidth = Math.Max(width, 250), DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = nameof(Choice.Label),
            Width = width, BackColor = Ui.Surface, ForeColor = Ui.TextColor };
        Design.StyleInput(box);
        foreach (var option in options) box.Items.Add(option);
        return box;
    }

    private void AddChoice(string key, IEnumerable<Choice> source, int? selected)
    {
        var box = Combo(new[] { new Choice(0, Ui.T("All")) }.Concat(source), key switch { "Assignment" => 315, "Class" => 167, "Student" or "Teacher" or "Subject" => 168, "Gender" or "Status" => 124, _ => 156 });
        box.SelectedIndex = Math.Max(0, box.Items.Cast<Choice>().ToList().FindIndex(x => x.Id == selected));
        box.SelectedIndexChanged += (_, _) => QueueFilter();
        choices.Add(key, box);
        filters.Controls.Add(Labeled(key, box));
    }

    private void AddDate(string key, DateOnly? value)
    {
        var picker = new SchoolDatePicker { Width = 162, EmptyMessage = "All", ShowCheckBox = true, Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy", Value = (value ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue) };
        picker.Checked = value != null;
        Design.StyleInput(picker);
        picker.ValueChanged += (_, _) => QueueFilter();
        dates.Add(key, picker);
        filters.Controls.Add(Labeled(key, picker));
    }

    private int? Pick(string key) => choices.TryGetValue(key, out var control) && control.SelectedItem is Choice { Id: > 0 } option
        ? option.Id : null;
    private DateOnly? Date(string key) => dates.TryGetValue(key, out var picker) && picker.Checked ? DateOnly.FromDateTime(picker.Value) : null;

    private static FlowLayoutPanel Labeled(string key, Control control)
    {
        var panel = Ui.Flow(vertical: true);
        panel.Tag = key;
        panel.Margin = new Padding(0, 0, 10, 8);
        var title = Ui.Label(Ui.T(key), 8.5f, bold: true, muted: true);
        title.Margin = new Padding(0, 0, 0, 3);
        control.AccessibleName = Ui.T(key);
        control.Margin = Padding.Empty;
        panel.Controls.Add(title);
        panel.Controls.Add(control);
        return panel;
    }
}


