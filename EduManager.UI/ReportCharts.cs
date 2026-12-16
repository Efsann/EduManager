using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm
{
    private void ShowAnalytics(TablePage page)
    {
        if (page.Data == null || page.Data.Rows.Count == 0) { notification.Text = Ui.T("NoData"); return; }
        var data = page.Data;
        var rows = data.Rows;
        var mode = page.Mode;
        var heading = Ui.T(mode.ToString()) + "    ·    " + page.FilterSummary();
        using var dialog = new Form { Text = heading, StartPosition = FormStartPosition.CenterParent,
            Size = new Size(915, 540), MinimumSize = new Size(580, 375), BackColor = Ui.Background, ForeColor = Ui.TextColor,
            Padding = new Padding(16), Font = Ui.Font() };
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var title = Ui.Label(heading, 12, true);
        title.AutoSize = false;
        title.Dock = DockStyle.Top;
        title.AutoEllipsis = true;
        title.Height = 40;
        dialog.Controls.Add(panel);
        dialog.Controls.Add(title);
        if (mode is Module.Grades or Module.Attendance)
        {
            var points = rows.GroupBy(x => (DateOnly)x.Values[3]!).OrderBy(x => x.Key).Select(g =>
                new ChartPoint(g.Key.ToString("dd.MM.yy"), mode == Module.Grades ? g.Average(x => (int)x.Values[5]!) :
                    AttendanceSummary.From(g.Select(x => (AttendanceStatus)x.Values[4]!)).Rate ?? double.NaN));
            Plot(mode == Module.Grades ? "ScoreTrend" : "AttendanceRate", points, 100);
        }
        else if (mode is Module.Exams or Module.Homework)
        {
            Plot("AveragePoints", rows.Select(x => new ChartPoint($"{x.Values[0]} · {x.Values[2]}",
                x.Values[7] is double score ? score : double.NaN)), rows.Max(x => (int)x.Values[6]!));
        }
        else
        {
            var index = mode switch
            {
                Module.GradeStatistics => 3, Module.AttendanceStatistics => 5, Module.ClassStatistics => 5, Module.Rankings => 3, _ => -1
            };
            if (index >= 0)
            {
                var points = rows.Select(x => new ChartPoint(mode == Module.Rankings ? $"{x.Values[1]}" :
                    mode == Module.GradeStatistics ? $"{x.Values[0]} · {x.Values[1]}" : $"{x.Values[0]}",
                    x.Values[index] == null ? double.NaN : Convert.ToDouble(x.Values[index])));
                Plot(data.Headers[index], points, 100);
            }
            else
            {
                var field = mode switch { Module.Students => 2, Module.Teachers => 5, Module.Loans => 0, _ => 3 };
                var points = rows.GroupBy(x => Ui.Display(x.Values[field])).Select(x => new ChartPoint(x.Key, x.Count()))
                    .OrderByDescending(x => x.Value).ToArray();
                Plot(data.Headers[field], points, Math.Max(1, points.Max(x => x.Value)));
            }
        }
        dialog.Shown += (_, _) => Design.ApplyFrame(dialog);
        dialog.ShowDialog(this);

        void Plot(string name, IEnumerable<ChartPoint> points, double maximum)
        {
            var values = points.ToArray();
            var chart = ChartCard(name, values, maximum);
            chart.Dock = DockStyle.None;
            panel.Controls.Add(chart);
            void Fit() => chart.Size = new Size(Math.Max(panel.ClientSize.Width - 4, Math.Min(30000, values.Length * 85)),
                Math.Max(210, panel.ClientSize.Height - 26));
            panel.Resize += (_, _) => Fit();
            Fit();
        }
    }
}
