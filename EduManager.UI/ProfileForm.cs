using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal sealed partial class ProfileForm : Form
{
    public ProfileForm()
    {
        InitializeComponent();
        BackColor = Ui.Background;
        Font = Ui.Font();
        tabs.BackColor = Ui.Surface;
        strip.Width = (int)(174 * DeviceDpi / 96f);
        picture.BackColor = Design.Tint;
        picture.ForeColor = Ui.Accent;
        picture.Font = Ui.Font(19, FontStyle.Bold);
        title.Font = Ui.Font(17, FontStyle.Bold);
        title.ForeColor = Ui.TextColor;
        sub.Font = Ui.Font(10);
        sub.ForeColor = Ui.Muted;
        header.Resize += (_, _) => SizeHeadings();
        SizeHeadings();
        picture.SizeChanged += (_, _) => RoundAvatar();
        RoundAvatar();
        var edit = Ui.Button(Ui.T("Edit"), true, Design.Symbol("Edit"));
        var close = Ui.Button(Ui.T("Close"));
        edit.DialogResult = DialogResult.Retry;
        close.DialogResult = DialogResult.Cancel;
        actions.Controls.AddRange([edit, close]);
        CancelButton = close;
        Shown += (_, _) => { Design.ApplyFrame(this); NativeTheme.Apply(this); };
    }

    private void SizeHeadings()
    {
        var width = Math.Max(200, header.Width - 120);
        title.Size = new Size(width, title.Font.Height + 1);
        sub.Size = new Size(width, sub.Font.Height + 2);
    }

    private void RoundAvatar()
    {
        using var shape = Design.Rounded(picture.ClientRectangle, picture.Height / 2f);
        var old = picture.Region;
        picture.Region = new Region(shape);
        old?.Dispose();
    }

    internal async Task LoadProfileAsync(SchoolService service, Module mode, int id, Filter filter)
    {
        var grades = await service.GetTableAsync(Module.Grades, filter);
        var rate = mode == Module.Teachers ? null : await service.GetAttendanceSummaryAsync(filter);
        double? average = grades.Rows.Select(x => (int?)x.Values[5]).Average();
        var timetableFilter = filter;
        if (mode == Module.Students)
        {
            var s = await service.GetRecordAsync<Student>(id);
            var name = (await service.GetLookupsAsync()).Classes.FirstOrDefault(x => x.Id == s.ClassId)?.Label;
            timetableFilter = new(ClassId: s.ClassId);
            title.Text = s.FullName;
            sub.Text = $"{name}     ·     {s.RegistrationNumber}     ·     {Ui.T(s.Active ? "Active" : "Inactive")}";
            if (s.Photo != null)
            {
                picture.BackgroundImage = RecordEditors.ReadImage(s.Photo);
                picture.BackgroundImageLayout = ImageLayout.Zoom;
                picture.Disposed += (_, _) => picture.BackgroundImage.Dispose();
            }
            Info("ProfileOverview", ("Class", name), ("EnrolledOn", s.EnrolledOn), ("Average", average),
                ("AttendanceRate", rate?.Rate), ("RecentGrades", string.Join(Environment.NewLine, grades.Rows.Take(5).Select(x => $"{x.Values[2]}   ·   {x.Values[5]}"))));
            Info("Personal", ("FullName", s.FullName), ("RegistrationNumber", s.RegistrationNumber), ("BirthDate", s.BirthDate),
                ("Gender", s.Gender), ("Phone", s.Phone), ("Address", s.Address));
            Info("Guardian", ("Guardian", s.Guardian), ("GuardianPhone", s.GuardianPhone));
            History("LoanHistory", await service.GetTableAsync(Module.Loans, filter));
            Info("Notes", ("Notes", s.Notes));
        }
        else if (mode == Module.Teachers)
        {
            var t = await service.GetRecordAsync<Teacher>(id);
            title.Text = t.FullName;
            sub.Text = $"{t.Specialization}    ·    {Ui.T(t.Active ? "Active" : "Inactive")}";
            var schedule = await service.GetTableAsync(Module.Timetable, filter);
            Info("Personal", ("Email", t.Email), ("Phone", t.Phone), ("EmployedOn", t.EmployedOn),
                ("Workload", schedule.Rows.Sum(x => (int)x.Values[2]!)), ("Average", average));
            var duties = await service.GetTableAsync(Module.Assignments, filter);
            History("Classes", duties);
            History("Subjects", new(["Subject", "Classes"], duties.Rows.GroupBy(x => x.Values[1])
                .Select(g => new DataRow(0, g.Key, string.Join(", ", g.Select(x => x.Values[0])))).ToArray()));
        }
        else
        {
            var c = await service.GetRecordAsync<SchoolClass>(id);
            title.Text = c.Name + "    ·    " + c.AcademicYear + "/" + (c.AcademicYear + 1);
            var students = await service.GetTableAsync(Module.Students, filter);
            sub.Text = $"{Ui.T("ActiveStudents")}  {students.Rows.Count(x => x.Values[9] is true)} / {c.Capacity}     ·     {Ui.T("Average")}  {Ui.Display(average)}     ·     {Ui.T("AttendanceRate")}  {Ui.Display(rate?.Rate)}";
            History("Students", students);
            History("Assignments", await service.GetTableAsync(Module.Assignments, filter));
        }
        if (picture.BackgroundImage == null)
        {
            picture.Text = mode == Module.Classes ? title.Text.Split(' ')[0] : Design.Initials(title.Text);
            picture.ForeColor = Design.AvatarColor(title.Text);
            picture.BackColor = Design.Mix(Ui.Surface, picture.ForeColor, .12f);
        }
        Text = title.Text;
        var points = grades.Rows.GroupBy(x => (DateOnly)x.Values[3]!).OrderBy(g => g.Key).TakeLast(12)
            .Select(g => new ChartPoint(g.Key.ToString("dd.MM"), g.Average(x => (int)x.Values[5]!))).ToArray();
        Tab("Performance", MainForm.ChartCard("ScoreTrend", points, 100));
        History("GradeHistory", grades);
        if (rate != null) History("AttendanceHistory", await service.GetTableAsync(Module.Attendance, filter));
        History("Timetable", await service.GetTableAsync(Module.Timetable, timetableFilter));
    }

    private void Tab(string key, Control body)
    {
        var tab = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = Ui.Surface, Visible = tabs.Controls.Count == 0 };
        tab.Controls.Add(body);
        var button = Ui.Button(Ui.T(key), tabs.Controls.Count == 0);
        button.AutoSize = false;
        button.Width = strip.Width - SystemInformation.VerticalScrollBarWidth - 9;
        button.Height = Math.Max(35, button.Font.Height + 15);
        button.Margin = new Padding(0, 0, 0, 4);
        button.TextAlign = ContentAlignment.MiddleLeft;
        button.Quiet = tabs.Controls.Count != 0;
        button.Click += (_, _) =>
        {
            foreach (Control page in tabs.Controls) page.Visible = page == tab;
            tab.BringToFront();
            NativeTheme.Apply(tab);
            foreach (var choice in strip.Controls.OfType<ActionButton>()) { choice.Quiet = choice != button; Ui.PaintButton(choice, choice == button); choice.Invalidate(); }
        };
        strip.Controls.Add(button);
        tabs.Controls.Add(tab);
    }
    private void Info(string key, params (string Heading, object? Value)[] pairs)
    {
        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var tiles = new TableLayoutPanel { ColumnCount = 2, Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(3) };
        tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        int index = 0;
        foreach (var pair in pairs)
        {
            var full = pair.Heading is "RecentGrades" or "Notes" || pair.Heading == pairs.Last().Heading && index % 2 == 0;
            var box = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1,
                Margin = new Padding(4), Padding = new Padding(11, 9, 9, 10), BackColor = Ui.Background };
            var descriptor = Ui.Label(Ui.T(pair.Heading), 9, true, true);
            var label = Ui.Label(pair.Value is "" ? Ui.T("NoData") : Ui.Display(pair.Value), pair.Heading == "RecentGrades" ? 9.5f : 11, pair.Heading is "Average" or "AttendanceRate");
            if (pair.Heading is "Average" or "AttendanceRate") label.ForeColor = Ui.Accent;
            label.Margin = new Padding(3, 4, 0, 3);
            void Wrap() => label.MaximumSize = new Size(Math.Max(115, (body.ClientSize.Width - 38) / (full ? 1 : 2) - 36), 0);
            body.Resize += (_, _) => Wrap();
            Wrap();
            box.Controls.Add(descriptor);
            box.Controls.Add(label);
            tiles.Controls.Add(box, index % 2, index / 2);
            if (full) tiles.SetColumnSpan(box, 2);
            index += full ? 2 : 1;
        }
        body.Controls.Add(tiles);
        Tab(key, body);
    }
    private void History(string key, TableData data)
    {
        if (data.Rows.Count == 0) { Tab(key, Ui.Label(Ui.T("NoData"), muted: true)); return; }
        var grid = new DirectoryGrid { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        Ui.StyleGrid(grid);
        foreach (var heading in data.Headers)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Ui.T(heading), MinimumWidth = heading switch { "Day" or "Student" or "Teacher" or "Subject" or "Email" or "Guardian" or "BookTitle" or "Assessment" or "Phone" or "GuardianPhone" => 190, "Class" or "Score" or "Active" => 84, "Level" => 178, _ => 144 } });
        foreach (var row in data.Rows) grid.Rows.Add(row.Values.Select(Ui.Display).Cast<object>().ToArray());
        Tab(key, grid);
    }
}
