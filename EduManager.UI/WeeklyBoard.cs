using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal sealed partial class TablePage
{
    public bool IsWeekly => weekly;

    private Control WeeklyBoard(int? selection)
    {
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Ui.Background };
        var rows = Data!.Rows.GroupBy(x => (TimeOnly)x.Values[1]!).OrderBy(x => x.Key).ToArray();
        var table = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 6, RowCount = rows.Length + 1,
            MinimumSize = new Size(795, 0), Margin = Padding.Empty };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 53));
        for (var day = 1; day <= 5; day++)
        {
            var date = monday.AddDays(day - 1);
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            var title = Ui.Label($"{Ui.T(((DayOfWeek)day).ToString())}\n{date:dd.MM.yyyy}", 9, true);
            title.Dock = DockStyle.Fill;
            title.AutoSize = false;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.BackColor = date == DateOnly.FromDateTime(DateTime.Today) ? Design.Tint : Ui.Surface;
            table.Controls.Add(title, day, 0);
        }
        var height = 53;
        var cards = new List<LessonBlock>();
        for (var i = 0; i < rows.Length; i++)
        {
            var group = rows[i];
            // Keep parallel lessons aligned across weekdays and scroll the board as a unit.
            var rowHeight = Math.Min(1508, group.GroupBy(x => x.Values[0]).Max(x => x.Count()) * 107 + 10);
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
            height += rowHeight;
            var start = Ui.Label(Ui.Display(group.Key), 10, true, true);
            start.Margin = new Padding(0, 13, 0, 0);
            table.Controls.Add(start, 0, i + 1);
            for (var day = 1; day <= 5; day++)
            {
                var stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                    WrapContents = false, AutoScroll = true, BackColor = Ui.Surface, Margin = new Padding(2) };
                foreach (var row in group.Where(x => Equals(x.Values[0], (DayOfWeek)day)))
                {
                    var end = group.Key.AddMinutes((int)row.Values[2]!);
                    var label = new LessonBlock { Height = 103, Width = 145,
                        Text = $"{group.Key:HH:mm} – {end:HH:mm}\n{row.Values[3]}\n{row.Values[4]}\n{row.Values[5]}  ·  {row.Values[6]}",
                        Font = Ui.Font(8.8f, FontStyle.Bold), ForeColor = Ui.TextColor, Margin = new Padding(2, 2, 2, 1) };
                    var colors = new[] { Ui.Accent, Design.Good, Design.Amber, Ui.Dark ? Color.LightSkyBlue : Color.FromArgb(36, 89, 153) };
                    var color = colors[row.Values[3]!.ToString()!.Sum(c => (int)c) % colors.Length];
                    label.BackColor = Design.Mix(Ui.Surface, color, Ui.Dark ? 0.21f : 0.12f);
                    label.Tag = label.BackColor;
                    label.AccessibleName = label.Text.Replace("\n", "  ");
                    label.TabStop = role == Role.Administrator;
                    label.Accent = color;
                    tips.SetToolTip(label, label.Text);
                    if (role == Role.Administrator)
                    {
                        label.Cursor = Cursors.Hand;
                        void SelectLesson()
                        {
                            foreach (var item in cards) { item.BackColor = (Color)item.Tag!; item.ForeColor = Ui.TextColor; }
                            label.BackColor = Ui.AccentFill;
                            label.ForeColor = Color.White;
                            weeklySelection = row;
                            SyncActions();
                        }
                        if (selection == row.Id) SelectLesson();
                        label.Click += (_, _) => { label.Focus(); SelectLesson(); };
                        label.DoubleClick += (_, _) => { weeklySelection = row; OpenRecord?.Invoke(this, EventArgs.Empty); };
                    }
                    cards.Add(label);
                    stack.Controls.Add(label);
                }
                stack.Resize += (_, _) => { foreach (Control item in stack.Controls) item.Width = Math.Max(80, stack.ClientSize.Width - 6); };
                table.Controls.Add(stack, day, i + 1);
            }
        }
        table.Height = height;
        panel.Controls.Add(table);
        SyncActions();
        return panel;
    }
}

internal sealed class LessonBlock : Control
{
    public Color Accent { get; set; }
    public LessonBlock()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable | ControlStyles.StandardDoubleClick, true);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is not (Keys.Space or Keys.Enter)) return;
        OnClick(e);
        if (e.KeyCode == Keys.Enter) OnDoubleClick(e);
        e.SuppressKeyPress = true;
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var selected = BackColor == Ui.AccentFill;
        using var edge = new SolidBrush(selected ? Color.White : Accent);
        g.FillRectangle(edge, 0, 0, 3, Height);
        using var copy = Ui.Font(8.5f);
        using var name = new Font("Segoe UI Semibold", 9.1f);
        var rows = Text.Split('\n');
        for (int i = 0; i < rows.Length; i++)
        {
            var color = selected ? Color.White : i == 1 ? Ui.TextColor : i == 0 ? Design.Mix(Accent, Ui.TextColor, .26f) : Design.Mix(Ui.Muted, Ui.TextColor, .21f);
            TextRenderer.DrawText(g, rows[i], i == 1 ? name : copy, new Rectangle(9, 5 + i * 23, Width - 13, 23),
                color, Design.Center & ~TextFormatFlags.HorizontalCenter);
        }
        if (Focused) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -3, -3), ForeColor, BackColor);
    }
}


