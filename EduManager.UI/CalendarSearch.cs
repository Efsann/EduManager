using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm
{
    private DateOnly calendarDate = Today;
    private bool weekMode;

    private async Task CalendarAsync()
    {
        var first = weekMode ? calendarDate : new DateOnly(calendarDate.Year, calendarDate.Month, 1);
        first = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        var last = new DateOnly(calendarDate.Year, calendarDate.Month, DateTime.DaysInMonth(calendarDate.Year, calendarDate.Month));
        var weeks = weekMode ? 1 : 1 + (last.DayNumber - first.DayNumber) / 7;
        var items = await Service.CalendarAsync(first, first.AddDays(7 * weeks - 1));
        var panel = new Panel { AutoScroll = true, Dock = DockStyle.Fill };
        var layout = new TableLayoutPanel { ColumnCount = 7, RowCount = weeks + 2, Dock = DockStyle.Top,
            Height = 84 + weeks * (weekMode ? 330 : 94), MinimumSize = new Size(748, 0) };
        for (var i = 0; i < 7; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 53));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        var bar = Ui.Flow();
        bar.Dock = DockStyle.Fill;
        void Command(string key, Action change)
        {
            var button = Ui.Button(Ui.T(key), false, Design.Symbol(key));
            button.Click += async (_, _) => await RunAsync(async () => { change(); await NavigateAsync("Calendar"); });
            bar.Controls.Add(button);
        }
        Command("Previous", () => calendarDate = weekMode ? calendarDate.AddDays(-7) : calendarDate.AddMonths(-1));
        Command("Today", () => calendarDate = Today);
        Command("Next", () => calendarDate = weekMode ? calendarDate.AddDays(7) : calendarDate.AddMonths(1));
        Command(weekMode ? "Month" : "Week", () => weekMode = !weekMode);
        var month = Ui.Label(weekMode ? $"{first:dd.MM} – {first.AddDays(6):dd.MM.yyyy}" : Ui.Culture.TextInfo.ToTitleCase(calendarDate.ToString("MMMM yyyy", Ui.Culture)), 12, true);
        month.Margin = new Padding(8, 4, 16, 0);
        bar.Controls.Add(month);
        if (Role == Role.Administrator)
        {
            var add = Ui.Button(Ui.T("NewEvent"), true, Design.Symbol("Add"));
            add.Click += async (_, _) => await RunAsync(async () =>
            {
                if (await EditPlanningAsync(Module.Events, 0)) { await NavigateAsync("Calendar"); await RefreshAlertsAsync(); }
            });
            bar.Controls.Add(add);
        }
        layout.Controls.Add(bar, 0, 0);
        layout.SetColumnSpan(bar, 7);
        for (var col = 0; col < 7; col++)
        {
            var label = Ui.Label(Ui.T(first.AddDays(col).DayOfWeek.ToString()), 8.5f, true, true);
            label.AutoSize = false;
            label.AutoEllipsis = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleCenter;
            layout.Controls.Add(label, col, 1);
        }
        for (var w = 0; w < weeks; w++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / weeks));
            for (var col = 0; col < 7; col++)
            {
                var date = first.AddDays(w * 7 + col);
                var day = items.Where(x => x.Start <= date && x.End >= date).ToList();
                var today = date == Today;
                var cell = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5, 4, 5, 3), Margin = new Padding(1),
                    BackColor = today ? Design.Tint : !weekMode && date.Month != calendarDate.Month ? Design.Mix(Ui.Surface, Ui.Background, .6f) : Ui.Surface };
                if (today) cell.Paint += (_, e) => { using var pen = new Pen(Ui.Accent, 4); e.Graphics.DrawLine(pen, 0, 0, cell.Width, 0); };
                var dateLabel = Ui.Label(date.Day.ToString(), 9.5f, true, !weekMode && date.Month != calendarDate.Month);
                dateLabel.Dock = DockStyle.Top;
                dateLabel.AutoSize = false;
                dateLabel.Height = 24;
                if (today) dateLabel.ForeColor = Ui.Accent;
                if (day.Count > 0)
                {
                    dateLabel.Cursor = Cursors.Hand;
                    tips.SetToolTip(dateLabel, Ui.T("ViewAgenda"));
                    dateLabel.Click += async (_, _) => await RunAsync(() => AgendaAsync(date, day));
                    dateLabel.Text += "   ·   " + day.Count;
                }
                var feed = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
                const int rowHeight = 23;
                int max = weekMode ? 12 : 2;
                for (var n = 0; n < Math.Min(max, day.Count); n++)
                {
                    var item = day[n];
                    var more = n == max - 1 && day.Count > max;
                    var ink = more ? Ui.Accent : item.Module switch
                    {
                        Module.Homework => Design.Good, Module.Loans => Design.Danger, Module.Events => Design.Amber, _ => Ui.Accent
                    };
                    var link = new AgendaButton { Text = more ? Ui.T("MoreItems", day.Count - n) : item.Title,
                        ForeColor = ink, UseMnemonic = false, FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft,
                        BackColor = Design.Mix(Ui.Surface, ink, Ui.Dark ? .12f : .085f),
                        AutoEllipsis = true, Height = rowHeight - 1, Top = n * rowHeight, Cursor = Cursors.Hand,
                        Font = new Font("Segoe UI Semibold", 8.2f), Margin = Padding.Empty };
                    link.FlatAppearance.BorderSize = 0;
                    link.FlatAppearance.MouseOverBackColor = Design.Mix(Ui.Surface, ink, .18f);
                    link.AccessibleName = more ? Ui.T("ViewAgenda") : Ui.T(item.Module.ToString()) + " · " + item.Title;
                    tips.SetToolTip(link, link.AccessibleName);
                    link.Click += async (_, _) => await RunAsync(() => more ? AgendaAsync(date, day) : ShowPlanAsync(item.Module, item.Id));
                    feed.Controls.Add(link);
                    link.Width = feed.ClientSize.Width;
                    link.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                }
                cell.Controls.Add(feed);
                cell.Controls.Add(dateLabel);
                layout.Controls.Add(cell, col, w + 2);
            }
        }
        panel.Resize += (_, _) =>
        {
            int toolbar = Math.Max(49, bar.GetPreferredSize(new Size(Math.Max(730, panel.ClientSize.Width - 16), 0)).Height + 4);
            layout.RowStyles[0].Height = toolbar;
            var daysHeight = layout.Width < 1010 ? 46 : 32;
            layout.RowStyles[1].Height = daysHeight;
            layout.Height = Math.Max(panel.ClientSize.Height - 2, toolbar + daysHeight + weeks * (weekMode ? 328 : 88));
        };
        panel.Controls.Add(layout);
        stage.Controls.Add(panel);
        NativeTheme.Apply(panel);
        notification.Text = Ui.T("Rows", items.Count) + "     ·     " + Ui.T("CalendarHelp");
    }

    private async Task AgendaAsync(DateOnly date, IReadOnlyList<CalendarItem> items)
    {
        using var dialog = new Form { Text = Ui.Display(date) + "    ·    " + Ui.T("ViewAgenda"), Size = new Size(640, 460),
            BackColor = Ui.Background, Padding = new Padding(16), StartPosition = FormStartPosition.CenterParent, Font = Ui.Font() };
        var stack = Ui.Flow(true);
        stack.AutoSize = false;
        stack.AutoScroll = true;
        stack.WrapContents = false;
        stack.Dock = DockStyle.Fill;
        dialog.Controls.Add(stack);
        CalendarItem? selected = null;
        foreach (var item in items)
        {
            var button = Ui.Button($"{Ui.T(item.Module.ToString())}   ·   {item.Title}   {item.Detail}");
            button.AutoSize = false;
            button.Height = 44;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Width = stack.ClientSize.Width - 24;
            stack.Resize += (_, _) => button.Width = Math.Max(100, stack.ClientSize.Width - 24);
            button.Click += (_, _) => { selected = item; dialog.DialogResult = DialogResult.OK; };
            stack.Controls.Add(button);
        }
        dialog.Shown += (_, _) => Design.ApplyFrame(dialog);
        if (dialog.ShowDialog(this) == DialogResult.OK && selected != null)
            await ShowPlanAsync(selected.Module, selected.Id);
    }

    private async Task NotificationPageAsync()
    {
        var rows = await Service.NotificationsAsync();
        var pane = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var list = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var all = Ui.Button(Ui.T("ReadAll"), true, Design.Symbol("ReadAll"));
        all.Enabled = rows.Any(x => !x.Read);
        all.Click += async (_, _) => await RunAsync(async () =>
        {
            await Service.MarkReadAsync();
            await NavigateAsync("Notifications");
        });
        list.Controls.Add(all);
        if (rows.Count == 0) list.Controls.Add(Ui.Label(Ui.T("NoNotifications"), 12, true));
        foreach (var entry in rows)
        {
            var item = entry.Item;
            var line = new TableLayoutPanel { Dock = DockStyle.Top, Height = 80, ColumnCount = 4, Padding = new Padding(12, 9, 12, 8),
                BackColor = Ui.Surface, Margin = new Padding(0, 3, 9, 3) };
            line.RowCount = 1;
            line.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var ink = entry.Read ? Ui.Muted : item.Module switch
            {
                Module.Homework => Design.Good, Module.Loans => Design.Danger, Module.Events => Design.Amber, _ => Ui.Accent
            };
            var icon = new Label { Text = Design.Symbol(item.Module.ToString()), AutoSize = false,
                Size = new Size(40, 40), TextAlign = ContentAlignment.MiddleCenter, Font = Design.IconFont(13),
                Anchor = AnchorStyles.Left, ForeColor = ink, BackColor = Design.Mix(Ui.Surface, ink, .12f) };
            line.Controls.Add(icon);
            var text = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            var label = Ui.Label(item.Title, 10.5f, !entry.Read);
            label.Dock = DockStyle.Fill;
            label.AutoSize = false;
            label.AutoEllipsis = true;
            label.TextAlign = ContentAlignment.MiddleLeft;
            var meta = Ui.Label($"{Ui.T(item.Module.ToString())}    ·    {Ui.Display(item.Start)}", 9, false, true);
            meta.Dock = DockStyle.Top;
            text.Controls.AddRange([label, meta]);
            line.Controls.Add(text);
            if (!entry.Read) line.Paint += (_, e) =>
            {
                using var bar = new SolidBrush(Ui.Accent);
                e.Graphics.FillRectangle(bar, 0, 0, 3, line.Height);
            };
            var open = Ui.Button(Ui.T("Open"));
            open.Anchor = AnchorStyles.Right;
            open.Click += async (_, _) => await RunAsync(async () =>
            {
                await Service.MarkReadAsync(item.Key);
                await ShowPlanAsync(item.Module, item.Id);
                if (current == "Notifications") await NavigateAsync("Notifications");
                else await RefreshAlertsAsync();
            });
            line.Controls.Add(open);
            var read = Ui.Button(Ui.T(entry.Read ? "Read" : "MarkRead"));
            read.Anchor = AnchorStyles.Right;
            read.Enabled = !entry.Read;
            read.Click += async (_, _) => await RunAsync(async () =>
            {
                await Service.MarkReadAsync(item.Key);
                await NavigateAsync("Notifications");
            });
            line.Controls.Add(read);
            list.Controls.Add(line);
        }
        pane.Controls.Add(list);
        stage.Controls.Add(pane);
        NativeTheme.Apply(pane);
        await RefreshAlertsAsync();
    }

    private async Task SearchDialogAsync()
    {
        using var dialog = new Form { Text = Ui.T("SearchAll"), StartPosition = FormStartPosition.CenterParent, BackColor = Ui.Surface,
            Size = new Size(680, 480), MinimumSize = new Size(450, 360), Padding = new Padding(16), Font = Ui.Font(11), KeyPreview = true };
        var input = new TextBox { Dock = DockStyle.Top, PlaceholderText = Ui.T("SearchAll"), Font = Ui.Font(14),
            BackColor = Ui.Background, ForeColor = Ui.TextColor, BorderStyle = BorderStyle.FixedSingle, MaxLength = 100 };
        var list = new ListBox { Dock = DockStyle.Fill, BackColor = Ui.Surface, ForeColor = Ui.TextColor, BorderStyle = BorderStyle.None,
            DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 42, IntegralHeight = false };
        var status = Ui.Label(Ui.T("SearchGuide"), 9f, muted: true);
        var searchBox = new InputFrame(input, Design.Symbol("Search")) { Dock = DockStyle.Top, Height = 46 };
        input.Dock = DockStyle.None;
        status.Dock = DockStyle.Bottom;
        dialog.Controls.Add(list);
        dialog.Controls.Add(searchBox);
        dialog.Controls.Add(status);
        using var timer = new System.Windows.Forms.Timer { Interval = 260 };
        CancellationTokenSource? pending = null;
        input.AccessibleName = Ui.T("SearchAll");
        input.TextChanged += (_, _) =>
        {
            pending?.Cancel();
            timer.Stop();
            list.Items.Clear();
            status.Text = Ui.T("SearchGuide");
            if (string.IsNullOrWhiteSpace(input.Text)) return;
            status.Text = Ui.T("Loading");
            timer.Start();
        };
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            using var source = new CancellationTokenSource();
            pending = source;
            var token = source.Token;
            try
            {
                var results = await Service.SearchAsync(input.Text, token);
                if (token.IsCancellationRequested || dialog.IsDisposed) return;
                list.Items.Clear();
                list.Items.AddRange(results.OrderBy(x => x.Module).Cast<object>().ToArray());
                if (results.Count > 0) list.SelectedIndex = 0;
                status.Text = input.Text.Trim().Length == 0 ? Ui.T("SearchGuide") : results.Count == 0 ? Ui.T("Empty") : Ui.T("Rows", results.Count) + "     ·     " + Ui.T("SearchGuide");
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
            catch (Exception error) { if (!dialog.IsDisposed) status.Text = Ui.Message(error); }
            finally { if (pending == source) pending = null; }
        };
        list.DrawItem += (_, e) =>
        {
            if (e.Index < 0 || e.Index >= list.Items.Count) return;
            var item = (SearchHit)list.Items[e.Index]!;
            using var fill = new SolidBrush(e.State.HasFlag(DrawItemState.Selected) ? Design.Tint : Ui.Surface);
            e.Graphics.FillRectangle(fill, e.Bounds);
            using var icon = Design.IconFont(11);
            var symbol = navigation.Controls.OfType<NavButton>().FirstOrDefault(x => Equals(x.Tag, item.Module.ToString()))?.Glyph ?? "\uE721";
            TextRenderer.DrawText(e.Graphics, symbol, icon, new Point(5, e.Bounds.Y + 12), Ui.Accent);
            TextRenderer.DrawText(e.Graphics, Ui.T(item.Module.ToString()), dialog.Font, new Point(34, e.Bounds.Y + 9), Ui.Muted);
            TextRenderer.DrawText(e.Graphics, item.Label, dialog.Font, new Rectangle(202, e.Bounds.Y, Math.Max(1, e.Bounds.Width - 206), e.Bounds.Height),
                Ui.TextColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        };
        dialog.Shown += (_, _) => { Design.ApplyFrame(dialog); NativeTheme.Apply(dialog); input.Focus(); };
        dialog.FormClosing += (_, _) => pending?.Cancel();
        list.MouseClick += (_, e) => { if (list.IndexFromPoint(e.Location) >= 0) dialog.DialogResult = DialogResult.OK; };
        dialog.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) dialog.DialogResult = DialogResult.Cancel;
            else if (e.KeyCode == Keys.Enter && list.SelectedIndex >= 0) dialog.DialogResult = DialogResult.OK;
            else if (e.KeyCode is Keys.Down or Keys.Up && list.Items.Count > 0)
                list.SelectedIndex = Math.Clamp(list.SelectedIndex + (e.KeyCode == Keys.Up ? -1 : 1), 0, list.Items.Count - 1);
            else return;
            e.SuppressKeyPress = true;
        };
        if (dialog.ShowDialog(this) != DialogResult.OK || list.SelectedItem is not SearchHit hit) return;
        if (hit.Module is Module.Events or Module.Announcements or Module.Exams or Module.Homework) await ShowPlanAsync(hit.Module, hit.Id);
        else
        {
            var module = Role == Role.Teacher ? Module.Assignments : hit.Module;
            await NavigateAsync(module.ToString(), Role == Role.Teacher ?
                hit.Module == Module.Classes ? new Filter(ClassId: hit.Id) : new Filter(SubjectId: hit.Id) : null);
            if (Role == Role.Administrator) tablePage!.SelectId(hit.Id);
        }
    }
}


internal sealed class AgendaButton : Button
{
    private bool hot;
    public AgendaButton() => DoubleBuffered = true;
    protected override void OnMouseEnter(EventArgs e) { hot = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(hot ? FlatAppearance.MouseOverBackColor : BackColor);
        TextRenderer.DrawText(e.Graphics, Text, Font, Rectangle.Inflate(ClientRectangle, -5, 0), ForeColor,
            Design.Center & ~TextFormatFlags.HorizontalCenter);
        if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle, ForeColor, BackColor);
    }
}
