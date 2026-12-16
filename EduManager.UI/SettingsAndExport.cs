using System.Drawing.Printing;
using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm
{
    private async Task SettingsAsync()
    {
        var model = await Service.SchoolAsync();
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Ui.Background };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 2,
            Height = Role == Role.Administrator ? 550 : 275, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 275));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 275));
        var preferences = SettingsGroup("Preferences", out var general);
        var language = new SchoolCombo { DropDownStyle = ComboBoxStyle.DropDownList, Width = 181 };
        language.Items.AddRange(["Azərbaycanca", "English"]);
        language.SelectedIndex = host.Options.Language == "en" ? 1 : 0;
        var theme = new SchoolCombo { DropDownStyle = ComboBoxStyle.DropDownList, Width = 145 };
        theme.Items.AddRange([Ui.T("Light"), Ui.T("Dark")]);
        theme.SelectedIndex = host.Options.Dark ? 1 : 0;
        Design.StyleInput(language);
        Design.StyleInput(theme);
        var options = Ui.Flow();
        options.WrapContents = false;
        foreach (var (key, box) in new[] { ("Language", language), ("Theme", theme) })
        {
            box.AccessibleName = Ui.T(key);
            var field = Ui.Flow(true);
            field.Margin = new Padding(0, 0, 10, 10);
            field.Controls.Add(Ui.Label(Ui.T(key), 9, bold: true, muted: true));
            field.Controls.Add(box);
            options.Controls.Add(field);
        }
        general.Controls.Add(options);
        var apply = Ui.Button(Ui.T("Save"), true, Design.Symbol("Save"));
        apply.Click += async (_, _) => await RunAsync(async () =>
        {
            host.Save(host.Options with { PersonalAppearance = true, Language = language.SelectedIndex == 1 ? "en" : "az", Dark = theme.SelectedIndex == 1 });
            ApplyTheme();
            await NavigateAsync("Settings");
            await RefreshAlertsAsync();
            notification.Text = Ui.T("Saved");
        });
        general.Controls.Add(apply);
        layout.Controls.Add(preferences, 0, 0);
        var account = SettingsGroup("MyAccount", out var security);
        security.Controls.Add(Ui.Label(host.Session.Current!.Username, 11, true));
        var roleLabel = Ui.Label(Ui.T(Role.ToString()), muted: true);
        roleLabel.Margin = new Padding(3, 2, 3, 15);
        security.Controls.Add(roleLabel);
        var changePassword = Ui.Button(Ui.T("ChangePassword"));
        changePassword.Click += async (_, _) => await RunAsync(ChangePasswordAsync);
        security.Controls.Add(changePassword);
        layout.Controls.Add(account, 1, 0);

        if (Role == Role.Administrator)
        {
            var school = SettingsGroup("SchoolSettings", out var schoolFields);
            schoolFields.Controls.Add(Ui.Label(model.Name, 11, true));
            schoolFields.Controls.Add(Ui.Label($"{model.Profile.Year} / {model.Profile.Year + 1}     ·     {Ui.T("Term")}  {model.Profile.Term}", muted: true));
            var customize = Ui.Button(Ui.T("Edit"), false, Design.Symbol("Edit"));
            customize.Click += async (_, _) => await RunAsync(SchoolSettingsAsync);
            schoolFields.Controls.Add(customize);
            layout.Controls.Add(school, 0, 1);

            var database = SettingsGroup("DatabaseTools", out var tools);
            var connection = Ui.Label($"{host.Options.Server}   ·   {host.Options.Database}", muted: true);
            connection.MaximumSize = new Size(Math.Max(220, stage.ClientSize.Width / 2 - 48), 0);
            tools.Controls.Add(connection);
            tools.Controls.Add(Ui.Label(Ui.T("PathForServer"), muted: true));
            var actions = Ui.Flow();
            actions.MaximumSize = new Size(Math.Max(240, stage.ClientSize.Width / 2 - 44), 0);
            foreach (var key in new[] { "DatabaseSetup", "Backup", "Restore" })
            {
                var button = Ui.Button(Ui.T(key));
                button.Click += async (_, _) => await RunAsync(() => MaintainAsync(key));
                actions.Controls.Add(button);
            }
            tools.Controls.Add(actions);
            layout.Controls.Add(database, 1, 1);
        }
        void FitGrid()
        {
            var narrow = scroll.ClientSize.Width < 790;
            if (layout.ColumnCount != (narrow ? 1 : 2))
            {
                layout.SuspendLayout();
                var panels = layout.Controls.Cast<Control>().ToArray();
                layout.Controls.Clear();
                layout.ColumnStyles.Clear();
                layout.RowStyles.Clear();
                layout.ColumnCount = narrow ? 1 : 2;
                layout.RowCount = panels.Length / layout.ColumnCount;
                for (int i = 0; i < layout.ColumnCount; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / layout.ColumnCount));
                for (int i = 0; i < layout.RowCount; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 245));
                for (int i = 0; i < panels.Length; i++) layout.Controls.Add(panels[i], i % layout.ColumnCount, i / layout.ColumnCount);
                layout.ResumeLayout(true);
            }
            var rows = Role == Role.Administrator ? 4 : 2;
            layout.Height = rows / layout.ColumnCount * 245;
            foreach (RowStyle row in layout.RowStyles) row.Height = 245;
        }
        scroll.Resize += (_, _) => FitGrid();
        scroll.Controls.Add(layout);
        stage.Controls.Add(scroll);
    }

    private static SurfaceCard SettingsGroup(string key, out FlowLayoutPanel contents)
    {
        var panel = new SurfaceCard { Dock = DockStyle.Fill, Padding = new Padding(14) };
        var stack = Ui.Flow(vertical: true);
        stack.AutoSize = false;
        stack.Dock = DockStyle.Fill;
        stack.AutoScroll = true;
        stack.WrapContents = false;
        var title = Ui.Flow();
        var glyph = Ui.Label(Design.Symbol(key == "MyAccount" ? "Accounts" : key == "SchoolSettings" ? "SchoolName" : key));
        glyph.Font = Design.IconFont(13);
        glyph.ForeColor = Ui.Accent;
        glyph.Margin = new Padding(0, 5, 8, 0);
        title.Controls.Add(glyph);
        title.Controls.Add(Ui.Label(Ui.T(key), 12, bold: true));
        stack.Controls.Add(title);
        contents = Ui.Flow(vertical: true);
        contents.Padding = new Padding(0, 14, 0, 0);
        stack.Controls.Add(contents);
        panel.Controls.Add(stack);
        return panel;
    }

    private Task ChangePasswordAsync()
    {
        using var dialog = new EditDialog("ChangePassword") { ClientSize = new Size(520, 320) };
        dialog.AddText("CurrentPassword", "", secret: true);
        dialog.AddText("NewPassword", "", secret: true);
        dialog.AddText("RepeatPassword", "", secret: true);
        dialog.Submit = () =>
        {
            if (dialog.Value("NewPassword") != dialog.Value("RepeatPassword"))
                throw new SchoolException(Ui.Az("PasswordMismatch"), Ui.En("PasswordMismatch"));
            return Service.ChangePasswordAsync(dialog.Value("CurrentPassword"), dialog.Value("NewPassword"));
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) notification.Text = Ui.T("Saved");
        return Task.CompletedTask;
    }

    private async Task MaintainAsync(string operation)
    {
        await Service.VerifyAdministratorAsync();
        if (operation == "DatabaseSetup")
        {
            await LoginForm.ChangeConnectionAsync(this, host);
            return;
        }
        var restoring = operation == "Restore";
        using var dialog = new EditDialog(operation) { ClientSize = new Size(560, 345) };
        var pathKey = restoring ? "RestorePath" : "BackupPath";
        dialog.AddText(pathKey, "");
        dialog.Note(Ui.T("PathForServer"));
        if (restoring) dialog.AddText("RestoreName", "SchoolDB_Recovery");
        var browse = Ui.Button(Ui.T("Browse"));
        browse.Click += (_, _) =>
        {
            using FileDialog files = restoring ? new OpenFileDialog { CheckFileExists = true } :
                new SaveFileDialog { OverwritePrompt = true, FileName = $"SchoolDB_{DateTime.Now:yyyyMMdd_HHmmss}.bak" };
            files.Filter = "SQL Server backup (*.bak)|*.bak";
            if (files.ShowDialog(dialog) == DialogResult.OK) dialog.SetText(pathKey, files.FileName);
        };
        dialog.Action(browse);
        dialog.Submit = async () =>
        {
            var path = dialog.Value(pathKey).Trim();
            if (!Path.IsPathFullyQualified(path) || !path.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                throw new SchoolException(Ui.Az("BackupPathInvalid"), Ui.En("BackupPathInvalid"));
            if (restoring && !Ui.Confirm(dialog, "RestoreConfirm"))
                throw new SchoolException(Ui.Az("RestoreCancelled"), Ui.En("RestoreCancelled"));
            await Service.VerifyAdministratorAsync();
            if (restoring) await host.Database!.RestoreCopyAsync(path, dialog.Value("RestoreName").Trim());
            else await host.Database!.BackupAsync(path);
            await Service.LogMaintenanceAsync(restoring ? "Restore" : "Backup");
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) notification.Text = Ui.T(restoring ? "RestoreDone" : "MaintenanceSaved");
    }

    private async Task ExportAsync(string command, Module mode, Filter filter)
    {
        var selectedFilters = tablePage!.FilterSummary();
        var data = await Service.GetTableAsync(mode, filter);
        if (data.Rows.Count == 0) { notification.Text = Ui.T("Empty"); return; }
        var headings = data.Headers.Select(x => Ui.T(x)).ToArray();
        var rows = data.Rows.Select(x => x.Values.Select(value => value is Enum or bool or TimeOnly ? Ui.Display(value) : value).ToArray()).ToArray();
        var title = Ui.T(mode.ToString());
        var summary = Ui.T("Rows", rows.Length);
        if (mode == Module.Grades) summary += $"    ·    {Ui.T("Average")}  {Ui.Display(rows.Average(x => (int)x[5]!))}";
        if (mode == Module.Attendance) summary += $"    ·    {Ui.T("AttendanceRate")}  {Ui.Display(AttendanceSummary.From(data.Rows.Select(x => (AttendanceStatus)x.Values[4]!)).Rate)}";
        var metadata = new[] { $"EduManager  ·  {title}", string.Join("   ·   ", new[] { school.Name, school.Profile.ReportHeader, school.Profile.Contact }.Where(x => !string.IsNullOrWhiteSpace(x))),
            $"{DateTime.Today:dd.MM.yyyy}     ·     {summary}", Ui.T("Filters") + "    " + selectedFilters };
        if (command is "PrintPreview" or "Print" or "ExportPdf")
        {
            using var document = MakeDocument(title, headings, rows, metadata);
            if (command == "ExportPdf")
            {
                using var destination = new SaveFileDialog { DefaultExt = "pdf", Filter = "PDF (*.pdf)|*.pdf", OverwritePrompt = true,
                    FileName = $"EduManager_{mode}_{DateTime.Today:yyyyMMdd}.pdf" };
                if (destination.ShowDialog(this) != DialogResult.OK) return;
                var target = destination.FileName;
                await Task.Run(() => WritePdf(document, target));
                notification.Text = Ui.T("Saved");
                return;
            }
            if (command == "PrintPreview")
            {
                PreviewReport(document);
            }
            else
            {
                using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
                if (dialog.ShowDialog(this) == DialogResult.OK) document.Print();
            }
            notification.Text = Ui.T("PrintHint");
            return;
        }
        var csv = command == "ExportCsv";
        using var file = new SaveFileDialog { DefaultExt = csv ? "csv" : "xlsx", AddExtension = true, OverwritePrompt = true,
            Filter = csv ? "CSV (*.csv)|*.csv" : "Excel (*.xlsx)|*.xlsx", FileName = $"EduManager_{mode}_{DateTime.Today:yyyyMMdd}" };
        if (file.ShowDialog(this) != DialogResult.OK) return;
        var temporary = file.FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = File.Create(temporary))
            {
                if (csv) await ReportExport.CsvAsync(stream, headings, rows);
                else await Task.Run(() => ReportExport.Excel(stream, headings, rows, metadata));
            }
            File.Move(temporary, file.FileName, overwrite: true);
            notification.Text = Ui.T("Saved");
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static void WritePdf(PrintDocument document, string path)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".pdf";
        try
        {
            document.PrinterSettings.PrinterName = "Microsoft Print to PDF";
            if (!document.PrinterSettings.IsValid) throw new SchoolException(Ui.Az("NoPrinter"), Ui.En("NoPrinter"));
            document.PrinterSettings.PrintToFile = true;
            document.PrinterSettings.PrintFileName = temp;
            document.PrintController = new StandardPrintController();
            document.Print();
            using (var file = File.OpenRead(temp))
            {
                Span<byte> signature = stackalloc byte[5];
                file.ReadExactly(signature);
                if (!signature.SequenceEqual("%PDF-"u8)) throw new IOException();
            }
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static PrintDocument MakeDocument(string title, string[] headings, object?[][] rows, string[] metadata)
    {
        var doc = new PrintDocument { DocumentName = $"EduManager · {title}" };
        doc.DefaultPageSettings.Landscape = headings.Length > 5;
        doc.DefaultPageSettings.Margins = new Margins(42, 42, 42, 42);
        var formatted = rows.Select(row => row.Select(Ui.Display).ToArray()).ToArray();
        var position = 0;
        var page = 0;
        doc.BeginPrint += (_, _) => { position = 0; page = 0; };
        doc.PrintPage += (_, args) =>
        {
            var graphics = args.Graphics!;
            var box = args.MarginBounds;
            var width = box.Width / (float)headings.Length;
            using var headerFont = Ui.Font(16, FontStyle.Bold);
            using var headCell = Ui.Font(8.5f, FontStyle.Bold);
            using var font = Ui.Font(8.5f);
            using var shade = new SolidBrush(Color.FromArgb(236, 240, 247));
            using var line = new Pen(Color.FromArgb(215, 220, 230));
            using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.LineLimit };
            var y = box.Top;
            for (var i = 0; i < metadata.Length; i++)
            {
                var currentFont = i == 0 ? headerFont : i == 1 ? headCell : font;
                var lineHeight = Math.Min(56, (int)Math.Ceiling(graphics.MeasureString(metadata[i], currentFont, box.Width).Height) + 5);
                graphics.DrawString(metadata[i], currentFont, i < 2 ? Brushes.MidnightBlue : Brushes.DimGray,
                    new RectangleF(box.Left, y, box.Width, lineHeight), format);
                y += lineHeight;
            }
            y += 6;
            var headerHeight = Math.Max(30, HeightFor(headings, headCell));

            graphics.FillRectangle(shade, box.Left, y, box.Width, headerHeight);
            for (var col = 0; col < headings.Length; col++)
                graphics.DrawString(headings[col], headCell, Brushes.Black, new RectangleF(box.Left + col * width + 3,
                    y + 3, width - 6, headerHeight - 4), format);
            y += headerHeight;
            var pageStart = position;
            while (position < formatted.Length)
            {
                var row = formatted[position];
                var available = box.Bottom - 22 - y;
                var rowHeight = Math.Max(25, HeightFor(row, font));
                if (position > pageStart && rowHeight > available) break;
                rowHeight = Math.Min(rowHeight, available);
                if (position % 2 == 1) graphics.FillRectangle(shade, box.Left, y, box.Width, rowHeight);
                for (var col = 0; col < headings.Length; col++)
                    graphics.DrawString(row[col], font, Brushes.Black,
                        new RectangleF(box.Left + col * width + 3, y + 3, width - 6, rowHeight - 3), format);
                y += rowHeight;
                graphics.DrawLine(line, box.Left, y, box.Right, y);
                position++;
            }

            int HeightFor(IEnumerable<string> cells, Font cellFont) =>
                (int)Math.Ceiling(cells.Max(cell => graphics.MeasureString(cell, cellFont,
                    new SizeF(width - 6, box.Height), format).Height)) + 9;

            graphics.DrawString(Ui.T("Page", ++page), font, Brushes.DimGray, box.Left, box.Bottom - 12);
            args.HasMorePages = position < rows.Length;
        };
        return doc;
    }
}
