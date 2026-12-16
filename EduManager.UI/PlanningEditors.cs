using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    private async Task<bool> EditPlanningAsync(Module module, int id)
    {
        using var form = new EditDialog(module.ToString());
        if (module == Module.Events)
        {
            var item = id == 0 ? new SchoolEvent { Start = Today, End = Today } : await Service.GetEventAsync(id);
            form.AddText("Title", item.Title);
            form.Enumeration("EventCategory", item.Category);
            form.Date("From", item.Start);
            form.Date("To", item.End);
            form.Enumeration("Audience", item.Audience);
            form.AddText("Description", item.Description, lines: 4);
            form.Submit = () => Service.SaveEventAsync(new() { Id = id, Title = form.Value("Title"), Start = form.Day("From"),
                End = form.Day("To"), Category = form.Selected<EventCategory>("EventCategory"), Audience = form.Selected<Audience>("Audience"),
                Description = form.Value("Description") });
        }
        else
        {
            var lists = await Service.GetLookupsAsync();
            var task = id == 0 ? new Coursework { Date = Today.AddDays(1), Kind = module == Module.Exams ? WorkKind.Exam : WorkKind.Homework,
                StartMinute = 870, Duration = 45 } : await Service.GetWorkAsync(id);
            form.AddText("Title", task.Title);
            form.Options("Assignment", lists.Assignments.Select(x => new Choice(x.Id, x.Label)), task.AssignmentId, true);
            form.Date("Date", task.Date);
            if (module == Module.Exams)
            {
                form.Time("Start", task.StartMinute);
                form.Number("Duration", task.Duration, 5, 240);
                form.AddText("Classroom", task.Classroom);
            }
            form.Number("MaximumPoints", task.Maximum, 1, 1000);
            form.AddText("Description", task.Description, lines: 4);
            if (module == Module.Homework)
            {
                var attach = Ui.Button(Ui.T("Upload"));
                var filename = Ui.Label(task.FileName ?? Ui.T("None"), muted: true);
                var remove = Ui.Button(Ui.T("RemoveFile"));
                attach.Click += (_, _) =>
                {
                    using var file = new OpenFileDialog { Filter = "PDF, TXT, DOCX, XLSX|*.pdf;*.txt;*.docx;*.xlsx" };
                    if (file.ShowDialog(form) != DialogResult.OK) return;
                    try
                    {
                        if (new FileInfo(file.FileName).Length is < 1 or > 5_000_000)
                            throw new SchoolException(Ui.Az("AttachmentError"), Ui.En("AttachmentError"));
                        task.Document = File.ReadAllBytes(file.FileName);
                        task.FileName = filename.Text = Path.GetFileName(file.FileName);
                        form.Changed();
                    }
                    catch (Exception error) { Ui.Error(form, error); }
                };
                remove.Click += (_, _) =>
                {
                    task.Document = null;
                    task.FileName = null;
                    filename.Text = Ui.T("None");
                    form.Changed();
                };
                form.Embed(filename);
                form.Action(attach);
                form.Action(remove);
            }
            form.Submit = () =>
            {
                task.Title = form.Value("Title");
                task.AssignmentId = form.Id("Assignment");
                task.Date = form.Day("Date");
                task.Description = form.Value("Description");
                task.Maximum = form.Int("MaximumPoints");
                if (module == Module.Exams)
                {
                    task.StartMinute = form.Minute("Start");
                    task.Duration = form.Int("Duration");
                    task.Classroom = form.Value("Classroom");
                }
                return Service.SaveWorkAsync(task);
            };
        }
        return form.ShowDialog(this) == DialogResult.OK;
    }

    private async Task ShowPlanAsync(Module module, int id)
    {
        if (module == Module.Announcements) { await ShowAnnouncementAsync(id); return; }
        if (module == Module.Loans)
        {
            await NavigateAsync("Loans");
            tablePage?.SelectId(id);
            return;
        }
        using var dialog = new Form { Text = Ui.T(module.ToString()), StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(610, 420), MinimumSize = new Size(410, 320), BackColor = Ui.Surface, Font = Ui.Font(),
            Padding = new Padding(22), AutoScaleMode = AutoScaleMode.Dpi };
        var body = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
            BackColor = Ui.Surface, ForeColor = Ui.TextColor, Font = Ui.Font(12), BorderStyle = BorderStyle.None };
        if (module == Module.Events)
        {
            var item = await Service.GetEventAsync(id);
            body.Text = $"{item.Title}\r\n{Ui.Display(item.Category)}   ·   {Ui.Display(item.Start)} – {Ui.Display(item.End)}\r\n\r\n{item.Description}";
        }
        else
        {
            var task = await Service.GetWorkAsync(id);
            var results = await Service.ResultsAsync(id);
            var scores = results.Where(x => x.Points.HasValue).Select(x => x.Points).ToArray();
            var assignment = (await Service.GetLookupsAsync()).Assignments.FirstOrDefault(x => x.Id == task.AssignmentId);
            var time = task.Kind == WorkKind.Exam ? $"   ·   {Ui.Display(TimeOnly.MinValue.AddMinutes(task.StartMinute))}   ·   {task.Classroom}" : "";
            var summary = Role == Role.Student ? $"{Ui.T("Points")}   {Ui.Display(scores.FirstOrDefault())} / {task.Maximum}" :
                $"{Ui.T("Results")}   {scores.Length} / {results.Count}     {Ui.T("AveragePoints")}   {Ui.Display(scores.Average())} / {task.Maximum}";
            if (Role == Role.Student && task.Kind == WorkKind.Homework)
                summary += $"     {Ui.T("Completed")}   {Ui.Display(results.FirstOrDefault()?.Done ?? false)}";
            body.Text = $"{task.Title}\r\n{assignment?.Label}\r\n{Ui.Display(task.Date)}{time}\r\n\r\n{summary}\r\n\r\n{task.Description}";
            if (task.Document != null)
            {
                var download = Ui.Button(Ui.T("Download") + "  ·  " + task.FileName);
                download.Dock = DockStyle.Bottom;
                download.Click += (_, _) =>
                {
                    using var save = new SaveFileDialog { FileName = Path.GetFileName(task.FileName) ?? "file",  OverwritePrompt = true };
                    if (save.ShowDialog(dialog) == DialogResult.OK)
                    {
                        try { File.WriteAllBytes(save.FileName, task.Document); }
                        catch (Exception error) { Ui.Error(dialog, error); }
                    }
                };
                dialog.Controls.Add(download);
            }
        }
        var split = body.Text.IndexOf("\r\n", StringComparison.Ordinal);
        var title = Ui.Label(split < 0 ? body.Text : body.Text[..split], 15, true);
        title.MaximumSize = new Size(535, 0);
        title.Padding = new Padding(0, 0, 0, 14);
        title.Dock = DockStyle.Top;
        if (split >= 0) body.Text = body.Text[(split + 2)..];
        body.Font = Ui.Font(10.5f);
        var close = Ui.Button(Ui.T("Close"));
        close.DialogResult = DialogResult.Cancel;
        dialog.CancelButton = close;
        var footer = Ui.Flow();
        footer.FlowDirection = FlowDirection.RightToLeft;
        footer.Dock = DockStyle.Bottom;
        footer.Controls.Add(close);
        dialog.Controls.Add(body);
        dialog.Controls.Add(title);
        dialog.Controls.Add(footer);
        body.BringToFront();
        dialog.Shown += (_, _) => { Design.ApplyFrame(dialog); NativeTheme.Apply(dialog); body.Select(0, 0); };
        dialog.ShowDialog(this);
    }

    private async Task<bool> ResultsEditorAsync(int? courseworkId)
    {
        using var form = new EditDialog(courseworkId == null ? "Bulk" : "Results") { ClientSize = new Size(760, 615) };
        var task = courseworkId is int id ? await Service.GetWorkAsync(id) : null;
        var homework = task?.Kind == WorkKind.Homework;
        var max = task?.Maximum ?? 100;
        var grid = new DirectoryGrid { Height = 315, RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, EditMode = DataGridViewEditMode.EditOnEnter };
        Ui.StyleGrid(grid);
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Ui.T("Student"), ReadOnly = true, FillWeight = 125 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Ui.T("Points") + " / " + max, FillWeight = 75 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Ui.T("Notes"), FillWeight = 120 });
        grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = Ui.T("Completed"), Visible = homework, FillWeight = 65 });
        var stats = Ui.Label("", 10, true);
        void Summarize()
        {
            var scores = grid.Rows.Cast<DataGridViewRow>().Select(x => int.TryParse(x.Cells[1].Value?.ToString(), out var n) ? (int?)n : null).ToList();
            stats.Text = $"{Ui.T("AveragePoints")}   {Ui.Display(scores.Average())}      {Ui.T("Minimum")}   {Ui.Display(scores.Min())}      {Ui.T("Maximum")}   {Ui.Display(scores.Max())}";
        }
        var edited = false;
        void Fill(IEnumerable<ResultEntry> entries)
        {
            grid.Rows.Clear();
            foreach (var row in entries)
                grid.Rows[grid.Rows.Add(row.Name, row.Points?.ToString(), row.Notes, row.Done)].Tag = row;
            edited = false;
            Summarize();
        }
        (int Assignment, DateOnly Date, AssessmentType Type)? loaded = null;
        if (task == null)
        {
            var lists = await Service.GetLookupsAsync();
            form.Options("Assignment", lists.Assignments.Select(x => new Choice(x.Id, x.Label)), null, true);
            form.Date("Date", Today);
            form.Enumeration("Assessment", AssessmentType.Quiz);
            form.AddText("AssessmentTitle", "");
            var load = Ui.Button(Ui.T("Refresh"), true);
            load.Click += async (_, _) =>
            {
                if (edited && !Ui.Confirm(form, "SaveBeforeLoad")) return;
                load.Enabled = false;
                try
                {
                    var assignment = form.Id("Assignment");
                    var date = form.Day("Date");
                    var type = form.Selected<AssessmentType>("Assessment");
                    var roster = await Service.GetRosterAsync(assignment, date);
                    var grades = (await Service.JournalAsync(assignment, date, type)).ToDictionary(x => x.StudentId);
                    if (form.IsDisposed) return;
                    form.SetText("AssessmentTitle", grades.Values.FirstOrDefault()?.Title ?? "");
                    Fill(roster.Select(x => new ResultEntry(x.Student.Id, x.Student.Label, grades.GetValueOrDefault(x.Student.Id)?.Score,
                        false, grades.GetValueOrDefault(x.Student.Id)?.Notes)));
                    loaded = (assignment, date, type);
                    form.AcceptChanges();
                }
                catch (Exception error) { if (!form.IsDisposed) Ui.Error(form, error); }
                finally { if (!form.IsDisposed) load.Enabled = true; }
            };
            form.Action(load);
        }
        else
        {
            form.Note(task.Title + "   ·   " + Ui.Display(task.Date));
            Fill(await Service.ResultsAsync(task.Id));
        }
        form.Note(Ui.T("ScoreHint"));
        form.Embed(stats);
        form.Embed(grid);
        grid.CellValueChanged += (_, _) => { edited = true; form.Changed(); Summarize(); };
        form.Submit = async () =>
        {
            grid.EndEdit();
            var rows = new List<ResultEntry>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                var text = row.Cells[1].Value?.ToString()?.Trim();
                int? score = null;
                if (!string.IsNullOrEmpty(text))
                {
                    if (!int.TryParse(text, out var number) || number < 0 || number > max)
                        throw new SchoolException(Ui.Az("InvalidScore"), Ui.En("InvalidScore"));
                    score = number;
                }
                var original = (ResultEntry)row.Tag!;
                if (score == null && original.Points != null) throw new SchoolException(Ui.Az("GradeExists"), Ui.En("GradeExists"));
                if (score != null || homework)
                    rows.Add(new(original.StudentId, "", score, row.Cells[3].Value is true, row.Cells[2].Value?.ToString()));
            }
            if (task != null) await Service.SaveResultsAsync(task.Id, rows);
            else
            {
                var current = (form.Id("Assignment"), form.Day("Date"), form.Selected<AssessmentType>("Assessment"));
                if (loaded != current) throw new SchoolException(Ui.Az("RosterRefresh"), Ui.En("RosterRefresh"));
                await Service.SaveJournalAsync(current.Item1, current.Item2, current.Item3, form.Value("AssessmentTitle"), rows);
            }
        };
        return form.ShowDialog(this) == DialogResult.OK;
    }

    private async Task SchoolSettingsAsync()
    {
        var info = await Service.SchoolAsync();
        var p = info.Profile;
        using var form = new EditDialog("SchoolSettings");
        form.AddText("SchoolName", info.Name);
        form.AddText("Address", p.Address);
        form.AddText("Contact", p.Contact);
        form.AddText("ReportHeader", p.ReportHeader);
        var logo = Ui.Button(Ui.T("Logo"));
        logo.Click += (_, _) =>
        {
            using var file = new OpenFileDialog { Filter = "PNG / JPEG / BMP|*.png;*.jpg;*.jpeg;*.bmp" };
            if (file.ShowDialog(form) != DialogResult.OK) return;
            try
            {
                if (new FileInfo(file.FileName).Length > 2_000_000) throw new SchoolException(Ui.Az("InvalidImage"), Ui.En("InvalidImage"));
                var bytes = File.ReadAllBytes(file.FileName);
                using var image = RecordEditors.ReadImage(bytes);
                p.Logo = bytes;
                logo.Text = Path.GetFileName(file.FileName);
                form.Changed();
            }
            catch (Exception error) { Ui.Error(form, error); }
        };
        form.Action(logo);
        form.Number("AcademicYear", p.Year, 2000, 2100);
        form.Number("Term", p.Term, 1, 2);
        form.Options("DefaultLanguage", [new(1, "Azərbaycanca"), new(2, "English")], p.Language == "az" ? 1 : 2);
        form.Options("DefaultTheme", [new(1, Ui.T("Light")), new(2, Ui.T("Dark"))], p.Dark ? 2 : 1);
        form.Section("Thresholds");
        form.Number("Satisfactory", p.Satisfactory, 1, 98);
        form.Number("Good", p.Good, 2, 99);
        form.Number("Excellent", p.Excellent, 3, 100);
        form.Submit = () =>
        {
            p.Address = form.Value("Address");
            p.Contact = form.Value("Contact");
            p.ReportHeader = form.Value("ReportHeader");
            p.Year = form.Int("AcademicYear");
            p.Term = form.Int("Term");
            p.Language = form.Id("DefaultLanguage") == 1 ? "az" : "en";
            p.Dark = form.Id("DefaultTheme") == 2;
            p.Satisfactory = form.Int("Satisfactory");
            p.Good = form.Int("Good");
            p.Excellent = form.Int("Excellent");
            return Service.SaveSchoolAsync(new(form.Value("SchoolName"), p));
        };
        if (form.ShowDialog(this) != DialogResult.OK) return;
        school = await Service.SchoolAsync();
        this.logo.Image?.Dispose();
        this.logo.Image = school.Profile.Logo == null ? Ui.Logo() : RecordEditors.ReadImage(school.Profile.Logo);
        await NavigateAsync("Settings");
        notification.Text = Ui.T("Saved");
    }
}


