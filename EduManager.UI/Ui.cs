using System.Diagnostics;
using System.Globalization;
using EduManager.Business;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EduManager.UI;

internal static class Ui
{
    private static readonly Dictionary<string, string[]> Strings = Load();
    private static bool english;
    public static bool Dark { get; private set; }
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("az-Latn-AZ");
    public static Color Background => ColorTranslator.FromHtml(Dark ? "#101827" : "#F4F6FB");
    public static Color Surface => ColorTranslator.FromHtml(Dark ? "#1A263B" : "#FFFFFF");
    public static Color TextColor => ColorTranslator.FromHtml(Dark ? "#F0F3FB" : "#172038");
    public static Color Muted => ColorTranslator.FromHtml(Dark ? "#B4C2DA" : "#52627F");
    public static Color Border => ColorTranslator.FromHtml(Dark ? "#3C4B67" : "#DDE4EF");
    public static Color Accent => ColorTranslator.FromHtml(Dark ? "#B9B7FF" : "#4641BE");
    public static Color AccentFill => ColorTranslator.FromHtml("#4A48CB");
    public static Color Navy => ColorTranslator.FromHtml("#141D35");

    public static Font Font(float size = 10, FontStyle style = FontStyle.Regular) => new("Segoe UI", size, style);
    public static void Configure(UserPreferences options)
    {
        english = options.Language == "en";
        Dark = options.Dark;
        Culture = CultureInfo.GetCultureInfo(english ? "en-GB" : "az-Latn-AZ");
    }

    public static string T(string key, params object[] values)
    {
        var text = english ? En(key) : Az(key);
        return values.Length == 0 ? text : string.Format(Culture, text, values);
    }
    public static string Az(string key) => Strings.GetValueOrDefault(key)?[0] ?? key;
    public static string En(string key) => Strings.GetValueOrDefault(key)?[1] ?? key;

    public static string Display(object? value) => value switch
    {
        null => "—",
        bool flag => T(flag ? "Yes" : "No"),
        Enum option => T(option.ToString()),
        DateOnly date => date.ToString("dd.MM.yyyy", Culture),
        DateTime date => date.ToString("dd.MM.yyyy HH:mm", Culture),
        TimeOnly time => time.ToString("HH:mm", Culture),
        double number => number.ToString("0.##", Culture),
        _ => Convert.ToString(value, Culture) ?? "—"
    };

    public static ToolTip CreateTips()
    {
        var tip = new ToolTip { OwnerDraw = true, ShowAlways = true };
        tip.Draw += (_, e) =>
        {
            using var bg = new SolidBrush(Surface);
            using var pen = new Pen(Border);
            e.Graphics.FillRectangle(bg, e.Bounds);
            e.Graphics.DrawRectangle(pen, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
            TextRenderer.DrawText(e.Graphics, e.ToolTipText, e.Font, e.Bounds, TextColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
        };
        return tip;
    }

    public static Image Logo()
    {
        using var stream = typeof(Ui).Assembly.GetManifestResourceStream("EduManager.UI.Resources.EduManager.ico")!;
        using var icon = new Icon(stream, 64, 64);
        return icon.ToBitmap();
    }

    public static Label Label(string text, float size = 10, bool bold = false, bool muted = false) =>
        new() { Text = text, Font = Font(size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = muted ? Muted : TextColor, UseMnemonic = false, AutoSize = true, BackColor = Color.Transparent };

    public static ActionButton Button(string text, bool primary = false, string symbol = "")
    {
        var button = new ActionButton { Text = text, Symbol = symbol, AutoSize = true, MinimumSize = new(54, Design.ButtonHeight),
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 9.2f),
            Margin = new(0, 0, 8, 6), Padding = new(10, 0, 10, 0), UseVisualStyleBackColor = false };
        PaintButton(button, primary);
        return button;
    }

    public static void PaintButton(Button button, bool primary)
    {
        button.ForeColor = primary ? Color.White : TextColor;
        button.BackColor = primary ? AccentFill : Surface;
        button.FlatAppearance.BorderColor = primary ? AccentFill : Border;
        button.FlatAppearance.MouseOverBackColor = primary ? ColorTranslator.FromHtml("#4035BA") : Background;
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.GridColor = Border;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 2, 0);
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersHeight = Math.Max(46, grid.Font.Height * 2 + 10);
        grid.RowTemplate.Height = Math.Max(40, grid.Font.Height + 18);
        grid.ColumnHeadersDefaultCellStyle.BackColor = Design.Mix(Background, Border, .17f);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextColor;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9);
        grid.DefaultCellStyle.BackColor = Surface;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Design.Mix(Surface, Background, 0.35f);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextColor;
        grid.DefaultCellStyle.ForeColor = TextColor;
        grid.DefaultCellStyle.SelectionBackColor = Dark ? ColorTranslator.FromHtml("#373C67") : ColorTranslator.FromHtml("#E5E8FF");
        grid.DefaultCellStyle.SelectionForeColor = TextColor;
        grid.DefaultCellStyle.Padding = new Padding(5, 0, 5, 0);
    }

    public static FlowLayoutPanel Flow(bool vertical = false) =>
        new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = !vertical,
            FlowDirection = vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight, Margin = Padding.Empty };

    public static void Error(IWin32Window? owner, Exception error)
    {
        var text = Message(error);
        if (owner is not Form form || form.IsDisposed || !form.IsHandleCreated)
        {
            MessageBox.Show(text, "EduManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        using var dialog = new Form { Text = "EduManager", BackColor = Surface, ForeColor = TextColor, Font = Font(),
            ClientSize = new Size(465, 186), MinimumSize = new Size(380, 220), StartPosition = FormStartPosition.CenterParent,
            Padding = new Padding(18), ShowInTaskbar = false, MaximizeBox = false, MinimizeBox = false };
        var message = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true, Text = text,
            ForeColor = TextColor, BackColor = Surface, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical,
            AccessibleRole = AccessibleRole.Alert, AccessibleName = text };
        var title = Label(T("CheckDetails"), 11, true);
        title.Dock = DockStyle.Top;
        title.ForeColor = Design.Danger;
        title.Padding = new Padding(0, 0, 0, 10);
        var close = Button(T("Close"), true);
        close.DialogResult = DialogResult.Cancel;
        var bar = Flow();
        bar.FlowDirection = FlowDirection.RightToLeft;
        bar.Dock = DockStyle.Bottom;
        bar.Controls.Add(close);
        dialog.Controls.AddRange([message, title, bar]);
        dialog.AcceptButton = dialog.CancelButton = close;
        dialog.Shown += (_, _) => { Design.ApplyFrame(dialog); NativeTheme.Apply(dialog); close.Focus(); };
        dialog.ShowDialog(form);
    }

    public static string Message(Exception error)
    {
        Trace.TraceError("EduManager operation error: {0} (0x{1:X8}).", error.GetType().Name, error.HResult);
        var detail = error switch
        {
            SchoolException domain => english ? domain.English : domain.Message,
            SqlException sql when sql.Number is 2601 or 2627 or 547 => T("DbConflict"),
            SqlException sql when sql.Number == 51002 => T("BackupExists"),
            SqlException sql when sql.Number == 51003 => T("RestoreExists"),
            SqlException => T("DbError"),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 or 547 } } => T("DbConflict"),
            DbUpdateException => T("DbError"),
            IOException or UnauthorizedAccessException => T("FileError"),
            ArgumentException invalid when invalid.Message.StartsWith("Baza adı", StringComparison.Ordinal) => T("InvalidDatabase"),
            InvalidOperationException { Message: "Bu verilənlər bazasında EduManager-ə aid olmayan cədvəllər var." } => T("ForeignDatabase"),
            InvalidOperationException known when known.Message.StartsWith("Bərpa", StringComparison.Ordinal) => T("RestoreExists"),
            InvalidOperationException known when
                known.Message.StartsWith("Yalnız", StringComparison.Ordinal) || known.Message.StartsWith("Serverin", StringComparison.Ordinal) =>
                english ? T("DbError") : known.Message,
            _ => T("Unexpected")
        };
        return detail;
    }

    public static bool Confirm(IWin32Window owner, string key)
    {
        using var dialog = new Form { ClientSize = new Size(465, 174), MaximizeBox = false, MinimizeBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog, Text = "EduManager", ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent, BackColor = Surface, Font = Font(), Padding = new Padding(20) };
        var question = Label(T(key), 10.5f, true);
        question.AutoSize = false;
        question.Dock = DockStyle.Fill;
        var bar = Flow();
        bar.FlowDirection = FlowDirection.RightToLeft;
        bar.Dock = DockStyle.Bottom;
        var yes = Button(T("Yes"), true);
        var no = Button(T("No"));
        if (key is "DeleteConfirm" or "DeleteStudentConfirm" or "Discard" or "CancelWorkConfirm" or "ArchiveConfirm")
            yes.BackColor = Color.FromArgb(175, 40, 67);
        yes.DialogResult = DialogResult.Yes;
        no.DialogResult = DialogResult.No;
        bar.Controls.AddRange([yes, no]);
        dialog.Controls.AddRange([question, bar]);
        dialog.CancelButton = no;
        dialog.Shown += (_, _) => { Design.ApplyFrame(dialog); no.Focus(); };
        return dialog.ShowDialog(owner) == DialogResult.Yes;
    }

    private static Dictionary<string, string[]> Load()
    {
        using var stream = typeof(Ui).Assembly.GetManifestResourceStream("EduManager.UI.Resources.Strings.tsv")!;
        using var reader = new StreamReader(stream);
        var result = new Dictionary<string, string[]>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split('|', 3);
            if (parts.Length == 3) result.Add(parts[0], [parts[1], parts[2]]);
        }
        return result;
    }
}

