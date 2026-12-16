using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal sealed partial class TablePage
{
    private bool feed;
    private DataRow? chosenNotice;
    private readonly FlowLayoutPanel inventory = Ui.Flow();

    private void InventorySummary(TableData data)
    {
        foreach (var control in inventory.Controls.Cast<Control>().ToArray()) control.Dispose();
        if (Mode == Module.Books)
        {
            Badge("LibraryTotal", data.Rows.Count, Ui.Accent);
            Badge("TotalCopies", data.Rows.Sum(x => (int)x.Values[4]!), Ui.TextColor);
            Badge("AvailableCopies", data.Rows.Where(x => x.Values[7] is true).Sum(x => (int)x.Values[5]!), Design.Good);
        }
        if (Mode == Module.Loans)
        {
            Badge("ActiveLoans", data.Rows.Count(x => x.Values[4] == null), Ui.Accent);
            Badge("Overdue", data.Rows.Count(x => x.Values[5] is true), Design.Danger);
        }
        void Badge(string key, int number, Color color)
        {
            var card = new SurfaceCard { Size = new Size(174, 57), Margin = new Padding(0, 0, 8, 5) };
            var title = Ui.Label(Ui.T(key), 8.5f, true, true);
            card.Paint += (_, e) => { using var b = new SolidBrush(color); e.Graphics.FillRectangle(b, card.Width - 12, 10, 3, card.Height - 20); };
            title.Location = new Point(8, 3);
            var count = Ui.Label(number.ToString(Ui.Culture), 12, true);
            count.Location = new Point(8, 22);
            count.ForeColor = color;
            card.Controls.AddRange([title, count]);
            inventory.Controls.Add(card);
        }
    }

    private Control AnnouncementsBoard(int? selection)
    {
        var pane = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Ui.Background };
        var list = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true };
        list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var cards = new List<SurfaceCard>();
        foreach (var row in Data!.Rows)
        {
            var values = row.Values;
            var card = new SurfaceCard(interactive: true) { Dock = DockStyle.Top, Height = Math.Max(116, Font.Height * 5 + 14),
                Padding = new Padding(22, 10, 15, 10), Cursor = Cursors.Hand };
            cards.Add(card);
            var title = Ui.Label(Ui.Display(values[0]), 11, true);
            title.AutoSize = false;
            title.Dock = DockStyle.Top;
            title.Height = title.Font.Height + 6;
            title.AutoEllipsis = true;
            var details = Ui.Label(string.Join("    ·    ", new[] { values[3], values[2], values[6], values[7], values[1] }
                .Where(x => x != null).Select(Ui.Display)), 9, true, true);
            details.ForeColor = values[3] is Priority.Urgent ? Design.Danger : values[3] is Priority.Important ? Design.Amber : Ui.Accent;
            card.Paint += (_, e) =>
            {
                using var marker = new SolidBrush(details.ForeColor);
                e.Graphics.FillRectangle(marker, 10, 15, 3, card.Height - 32);
            };
            details.AutoSize = false;
            details.AutoEllipsis = true;
            details.Height = details.Font.Height + 7;
            details.Dock = DockStyle.Top;
            var message = Ui.Label(Ui.Display(values[8]), 9.5f);
            message.AutoSize = false;
            message.Dock = DockStyle.Fill;
            message.AutoEllipsis = true;
            card.Controls.AddRange([message, details, title]);
            card.AccessibleName = $"{title.Text}, {details.Text}";
            void SelectNotice()
            {
                foreach (var other in cards) other.BackColor = Ui.Surface;
                chosenNotice = row;
                card.BackColor = Design.Tint;
                SyncActions();
            }
            if (selection == row.Id) SelectNotice();
            card.KeyDown += (_, e) =>
            {
                if (e.KeyCode is not (Keys.Enter or Keys.Space)) return;
                e.SuppressKeyPress = true;
                SelectNotice();
                if (e.KeyCode == Keys.Enter) OpenRecord?.Invoke(this, EventArgs.Empty);
            };
            foreach (Control part in new Control[] { card, message, details, title })
            {
                part.Click += (_, _) => { card.Focus(); SelectNotice(); };
                part.DoubleClick += (_, _) => { chosenNotice = row; OpenRecord?.Invoke(this, EventArgs.Empty); };
            }
            list.Controls.Add(card, 0, list.RowCount++);
        }
        pane.Controls.Add(list);
        return pane;
    }
}

