using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm
{
    private async Task HandleAsync(string command)
    {
        var page = tablePage!;
        var mode = page.Mode;
        var selected = page.Selected;
        var filters = page.Filter;
        if (command == "Analytics") { ShowAnalytics(page); return; }
        if (command is "ShowList" or "WeeklyView") { page.ToggleWeekly(); return; }
        if (command is "ExportCsv" or "ExportExcel" or "ExportPdf" or "PrintPreview" or "Print")
        {
            await ExportAsync(command, mode, filters);
            return;
        }
        if (command == "Bulk")
        {
            if (await ResultsEditorAsync(null)) await ReopenTableAsync();
            return;
        }
        if (command == "Session")
        {
            if (await AttendanceEditor.ShowAsync(this, Service, page.Filter.AssignmentId, page.Filter.To ?? Today, filters.ClassId))
                await ReopenTableAsync();
            return;
        }
        if (command == "Borrow")
        {
            if (await RecordEditors.BorrowAsync(this, Service, filters)) await ReopenTableAsync();
            return;
        }
        if (command == "Add")
        {
            if (mode is Module.Homework or Module.Exams or Module.Events ? await EditPlanningAsync(mode, 0)
                : await RecordEditors.EditAsync(this, Service, mode, 0, filters)) await ReopenTableAsync();
            return;
        }
        if (selected is null)
        {
            notification.Text = Ui.T("SelectRow");
            return;
        }
        var id = selected.Id;
        switch (command)
        {
            case "Archive":
                if (!Ui.Confirm(this, "ArchiveConfirm")) return;
                if (mode == Module.Students)
                {
                    var student = await Service.GetRecordAsync<Student>(id);
                    student.Active = !student.Active;
                    await Service.SaveStudentAsync(student);
                }
                else if (mode == Module.Teachers)
                {
                    var teacher = await Service.GetRecordAsync<Teacher>(id);
                    teacher.Active = !teacher.Active;
                    await Service.SaveTeacherAsync(teacher);
                }
                else
                {
                    var book = await Service.GetRecordAsync<Book>(id);
                    book.Archived = !book.Archived;
                    await Service.SaveBookAsync(book);
                }
                await ReopenTableAsync();
                return;
            case "LoanHistory":
                await NavigateAsync("Loans", new(BookId: id));
                return;
            case "Extend":
                var due = (DateOnly)selected.Values[3]!;
                using (var form = new EditDialog("Extend") { ClientSize = new Size(460, 200) })
                {
                    form.Date("DueOn", (due < Today ? Today : due).AddDays(7));
                    form.Submit = () => Service.ExtendLoanAsync(id, form.Day("DueOn"));
                    if (form.ShowDialog(this) == DialogResult.OK) await ReopenTableAsync();
                }
                return;
            case "CancelWork":
                if (!Ui.Confirm(this, "CancelWorkConfirm")) return;
                await Service.CancelWorkAsync(id);
                await ReopenTableAsync();
                return;
            case "Results":
                if (await ResultsEditorAsync(id)) await ReopenTableAsync();
                return;
            case "Delete":
                if (!Ui.Confirm(this, mode == Module.Students ? "DeleteStudentConfirm" : "DeleteConfirm")) return;
                await DeleteAsync(mode, id);
                await ReopenTableAsync(mode == Module.Students ? "StudentDeleteResult" : "Deleted");
                return;
            case "View":
                await ShowPlanAsync(mode, id);
                return;
            case "Profile":
                await ProfileAsync(mode, id);
                return;
            case "Edit":
                var saved = mode is Module.Exams or Module.Homework or Module.Events ? await EditPlanningAsync(mode, id) :
                    mode == Module.Attendance ?
                    await AttendanceEditor.ShowAsync(this, Service, id, (DateOnly)selected.Values[3]!) :
                    await RecordEditors.EditAsync(this, Service, mode, id, filters);
                if (saved) await ReopenTableAsync();
                return;
            case "TeacherAccount":
            case "StudentAccount":
                if (await RecordEditors.NewLinkedAccountAsync(this, Service, command == "TeacherAccount" ? Role.Teacher : Role.Student, id))
                    await ReopenTableAsync();
                return;
            case "Timetable":
            case "Assignments":
                await NavigateAsync(command, new Filter(TeacherId: id));
                return;
            case "Return":
                if (!Ui.Confirm(this, "ReturnConfirm")) return;
                await Service.ReturnAsync(id);
                await ReopenTableAsync();
                return;
        }
    }

    private async Task ReopenTableAsync(string success = "Saved")
    {
        var original = tablePage!;
        var filter = original.Filter;
        var showWeek = original.IsWeekly;
        await NavigateAsync(current, filter, original.Mode);
        if (showWeek) tablePage?.ToggleWeekly();
        await RefreshAlertsAsync();
        notification.Text = $"{Ui.T(success)}   ·   {notification.Text}";
    }

    private Task DeleteAsync(Module module, int id) => module switch
    {
        Module.Events => Service.DeleteEventAsync(id),
        Module.Students => Service.DeleteStudentAsync(id),
        Module.Teachers => Service.DeleteTeacherAsync(id),
        Module.Classes => Service.DeleteClassAsync(id),
        Module.Subjects => Service.DeleteSubjectAsync(id),
        Module.Assignments => Service.DeleteAssignmentAsync(id),
        Module.Grades => Service.DeleteGradeAsync(id),
        Module.Timetable => Service.DeleteLessonAsync(id),
        Module.Books => Service.DeleteBookAsync(id),
        Module.Announcements => Service.DeleteAnnouncementAsync(id),
        _ => throw new InvalidOperationException()
    };

    private async Task ShowAnnouncementAsync(int id)
    {
        var item = await Service.GetRecordAsync<Announcement>(id);
        using var dialog = new Form { Text = Ui.T("Announcements"), StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(610, 370), MinimumSize = new Size(420, 300), BackColor = Ui.Surface, Font = Ui.Font(), AutoScaleMode = AutoScaleMode.Dpi };
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(22) };
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var title = Ui.Label(item.Title, 15, bold: true);
        var details = Ui.Label($"{Ui.Display(item.PublishedOn)}   ·   {Ui.Display(item.Audience)}   ·   {Ui.Display(item.Priority)}   ·   {Ui.T("ExpiresOn")}  {Ui.Display(item.ExpiresOn)}", 9, muted: true);
        body.Controls.Add(title, 0, 0);
        body.Controls.Add(details, 0, 1);
        body.Resize += (_, _) =>
        {
            var width = Math.Max(180, body.ClientSize.Width - body.Padding.Horizontal - 8);
            title.MaximumSize = new Size(width, title.Font.Height * 3);
            details.MaximumSize = new Size(width, 0);
        };
        title.AutoEllipsis = true;
        var message = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
            BackColor = Ui.Background, ForeColor = Ui.TextColor, Text = item.Body, Margin = new Padding(0, 12, 0, 12), BorderStyle = BorderStyle.None };
        body.Controls.Add(message, 0, 2);
        var close = Ui.Button(Ui.T("Close"));
        close.DialogResult = DialogResult.OK;
        close.Anchor = AnchorStyles.Right;
        close.Margin = Padding.Empty;
        body.Controls.Add(close, 0, 3);
        dialog.CancelButton = close;
        dialog.Controls.Add(body);
        dialog.Shown += (_, _) =>
        {
            Design.ApplyFrame(dialog);
            NativeTheme.Apply(dialog);
            message.Select(0, 0);
        };
        dialog.ShowDialog(this);
    }

}

internal static class AttendanceEditor
{
    public static async Task<bool> ShowAsync(IWin32Window owner, SchoolService service, int? assignmentId, DateOnly date, int? classId = null)
    {
        var lists = await service.GetLookupsAsync();
        using var form = new EditDialog("Session") { ClientSize = new Size(792, 635) };
        classId ??= lists.Assignments.FirstOrDefault(x => x.Id == assignmentId)?.ClassId;
        form.Options("Class", lists.Classes, classId, optional: true);
        form.Options("Assignment", [], null);
        void Assignments() => form.SetOptions("Assignment", lists.Assignments.Where(x =>
            form.Selection("Class") is not > 0 || x.ClassId == form.Selection("Class")).Select(x => new Choice(x.Id, x.Label)), assignmentId, optional: true);
        Assignments();
        form.OnChange("Class", Assignments);
        form.Date("Date", date);
        var commands = Ui.Flow();
        var load = Ui.Button(Ui.T("Refresh"), true);
        var mark = Ui.Button(Ui.T("AllPresent"));
        var absent = Ui.Button(Ui.T("SelectedAbsent"));
        var reset = Ui.Button(Ui.T("Reset"));
        commands.Controls.AddRange([load, mark, absent, reset]);
        form.Embed(commands);
        var totals = Ui.Label(Ui.T("SelectLesson"), 9.4f, muted: true);
        form.Embed(totals);
        var grid = new DirectoryGrid { Height = 302, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = true, RowHeadersVisible = false, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EditMode = DataGridViewEditMode.EditOnEnter };
        Ui.StyleGrid(grid);
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Ui.T("Student"), ReadOnly = true, FillWeight = 125 });
        var status = new DataGridViewComboBoxColumn { HeaderText = Ui.T("Status"), DisplayMember = nameof(Choice.Label),
            ValueMember = nameof(Choice.Id), FlatStyle = FlatStyle.Flat };
        status.Items.AddRange(new[] { new Choice(-1, Ui.T("Unmarked")) }.Concat(Enum.GetValues<AttendanceStatus>()
            .Select(x => new Choice((int)x, Ui.T(x.ToString())))).Cast<object>().ToArray());
        grid.Columns.Add(status);
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Ui.T("Notes"), FillWeight = 115 });
        void Count()
        {
            var s = AttendanceSummary.From(grid.Rows.Cast<DataGridViewRow>().Where(x => x.Cells[1].Value is int v && v >= 0)
                .Select(x => (AttendanceStatus)(int)x.Cells[1].Value!));
            totals.Text = $"{Ui.T("Present")}  {s.Present}    ·    {Ui.T("Absent")}  {s.Absent}    ·    {Ui.T("Late")}  {s.Late}    ·    {Ui.T("Excused")}  {s.Excused}    ·    {Ui.Display(s.Rate)} %";
        }
        grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewComboBoxCell)
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        grid.CellValueChanged += (_, e) => { if (e.RowIndex >= 0) { form.Changed(); Count(); } };
        grid.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex == 1 && e.Value is int v && e.CellStyle != null)
                e.CellStyle.ForeColor = v == (int)AttendanceStatus.Absent ? Design.Danger : v == (int)AttendanceStatus.Present ? Design.Good : Ui.TextColor;
        };
        form.Embed(grid);

        var savedIds = new HashSet<int>();
        var changed = false;
        grid.CellValueChanged += (_, _) => changed = true;
        (int Assignment, DateOnly Date)? loaded = null;
        async Task LoadAsync()
        {
            load.Enabled = absent.Enabled = reset.Enabled = mark.Enabled = false;
            try
            {
                var assignment = form.Id("Assignment");
                var day = form.Day("Date");
                var roster = await service.GetRosterAsync(assignment, day);
                if (form.IsDisposed) return;
                grid.Rows.Clear();
                savedIds = roster.Where(x => x.Status.HasValue).Select(x => x.Student.Id).ToHashSet();
                foreach (var (student, value, notes) in roster)
                    grid.Rows[grid.Rows.Add(student.Label, value is AttendanceStatus saved ? (int)saved : -1, notes)].Tag = student.Id;
                changed = false;
                loaded = (assignment, day);
                form.AcceptChanges();
                Count();
                if (roster.Count == 0) totals.Text = Ui.T("Empty");
            }
            catch (Exception error) { if (!form.IsDisposed) Ui.Error(form, error); }
            finally { if (!form.IsDisposed) load.Enabled = absent.Enabled = reset.Enabled = mark.Enabled = true; }
        }
        load.Click += async (_, _) => { if (!changed || Ui.Confirm(form, "SaveBeforeLoad")) await LoadAsync(); };
        reset.Click += async (_, _) => { if (Ui.Confirm(form, "Discard")) await LoadAsync(); };
        absent.Click += (_, _) =>
        {
            grid.EndEdit();
            foreach (DataGridViewRow row in grid.SelectedRows) row.Cells[1].Value = (int)AttendanceStatus.Absent;
        };
        mark.Click += (_, _) =>
        {
            grid.EndEdit();
            foreach (DataGridViewRow row in grid.Rows) row.Cells[1].Value = (int)AttendanceStatus.Present;
        };
        form.Shown += async (_, _) => { if (assignmentId != null) await LoadAsync(); };
        form.Submit = () =>
        {
            grid.EndEdit();
            var assignment = form.Id("Assignment");
            var day = form.Day("Date");
            if (loaded != (assignment, day)) throw new SchoolException(Ui.Az("RosterRefresh"), Ui.En("RosterRefresh"));
            if (grid.Rows.Cast<DataGridViewRow>().Any(x => savedIds.Contains((int)x.Tag!) && x.Cells[1].Value is -1))
                throw new SchoolException(Ui.Az("UnmarkSaved"), Ui.En("UnmarkSaved"));
            var marks = grid.Rows.Cast<DataGridViewRow>().Where(x => x.Cells[1].Value is int value && value >= 0)
                .Select(x => new AttendanceMark((int)x.Tag!, (AttendanceStatus)(int)x.Cells[1].Value!, x.Cells[2].Value?.ToString() ?? "")).ToArray();
            return service.SaveAttendanceAsync(assignment, day, marks);
        };
        return form.ShowDialog(owner) == DialogResult.OK;
    }
}

