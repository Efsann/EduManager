using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace EduManager.UI;

internal static class Design
{
    public const int Gap = 12;
    public const int Radius = 10;
    public const int ButtonHeight = 36;
    public const float PageTitle = 15.5f;
    public const float Section = 11;
    public const float Body = 9.5f;
    public const float Small = 8.5f;
    public static Color Tint => Ui.Dark ? Color.FromArgb(49, 53, 90) : Color.FromArgb(235, 234, 255);
    public static Color Good => Ui.Dark ? Color.FromArgb(85, 220, 193) : Color.FromArgb(2, 118, 101);
    public static Color Danger => Ui.Dark ? Color.FromArgb(255, 144, 158) : Color.FromArgb(181, 40, 66);
    public static Color Amber => Ui.Dark ? Color.FromArgb(248, 190, 108) : Color.FromArgb(161, 88, 6);
    public static Color Sidebar => Color.FromArgb(21, 31, 56);
    public static Color InputBorder => Ui.Dark ? Color.FromArgb(112, 132, 164) : Color.FromArgb(120, 139, 166);
    public const TextFormatFlags Center = TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter |
        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

    public static Color AvatarColor(string text) => (text.Sum(c => (int)c) % 4) switch
    {
        0 => Ui.Accent, 1 => Good, 2 => Ui.Dark ? Color.LightSkyBlue : Color.FromArgb(27, 90, 157), _ => Amber
    };
    public static string Symbol(string key) => key switch
    {
        "Search" or "SearchAll" => "\uE721", "NewStudent" or "NewTeacher" => "\uE8FA",
        "NewGrade" or "Edit" or "Grades" or "Exams" => "\uE70F", "Session" or "Attendance" or "ReadAll" => "\uE73A",
        "NewNotice" or "Announcements" => "\uE789", "Calendar" or "WeeklyView" => "\uE787",
        "Timetable" => "\uE823", "Add" or "Borrow" => "\uE710", "Filters" => "\uE71C",
        "Bulk" or "Results" or "ShowList" or "Homework" => "\uE8FD", "Analytics" => "\uE9D2",
        "ExportMenu" => "\uE896", "Print" or "PrintPreview" => "\uE749", "Profile" or "Accounts" => "\uE77B",
        "Preferences" => "\uE713", "Loans" or "SchoolName" => "\uE736", "DatabaseTools" => "\uE950",
        "Save" => "\uE74E", "Logout" => "\uE8AC", "Previous" => "\uE76B", "Next" => "\uE76C",
        "Events" => "\uE8BF", "Notifications" => "\uEA8F", "SignIn" => "\uE72A",
        _ => ""
    };
    public static Color Mix(Color a, Color b, float ratio) => Color.FromArgb((int)(a.R * (1 - ratio) + b.R * ratio),
        (int)(a.G * (1 - ratio) + b.G * ratio), (int)(a.B * (1 - ratio) + b.B * ratio));

    public static GraphicsPath Rounded(RectangleF rect, float radius = Radius)
    {
        var path = new GraphicsPath();
        var d = Math.Max(1, Math.Min(2 * radius, Math.Min(rect.Width, rect.Height)));
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Font IconFont(float size = 12) => new("Segoe MDL2 Assets", size);
    public static Button Glyph(string symbol, string key, ToolTip tips)
    {
        var button = Ui.Button(symbol);
        button.Font = IconFont();
        button.AutoSize = false;
        button.MinimumSize = new Size(35, 35);
        button.Size = button.MinimumSize;
        button.Padding = Padding.Empty;
        button.AccessibleName = Ui.T(key);
        tips.SetToolTip(button, Ui.T(key));
        return button;
    }

    public static void StyleInput(Control input)
    {
        input.BackColor = Ui.Surface;
        input.ForeColor = Ui.TextColor;
        if (input is ComboBox combo)
        {
            combo.FlatStyle = FlatStyle.Flat;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = Math.Max(29, combo.Font.Height + 9);
            combo.DrawItem += (_, e) =>
            {
                var active = e.State.HasFlag(DrawItemState.Selected) && !e.State.HasFlag(DrawItemState.ComboBoxEdit);
                using var background = new SolidBrush(active ? Tint : Ui.Surface);
                e.Graphics.FillRectangle(background, e.Bounds);
                if (e.Index >= 0)
                    TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), combo.Font,
                        Rectangle.Inflate(e.Bounds, -4, 0), Ui.TextColor, TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            };
        }
        if (input is DateTimePicker date)
        {
            date.CalendarMonthBackground = Ui.Surface;
            date.CalendarForeColor = Ui.TextColor;
            date.CalendarTitleBackColor = Ui.AccentFill;
            date.CalendarTitleForeColor = Color.White;
        }
    }

    public static string Initials(string text) => string.Concat(text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(word => char.ToUpper(word[0], Ui.Culture)));

    public static void ApplyFrame(Form form)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) || !form.IsHandleCreated) return;
        var flag = Ui.Dark ? 1 : 0;
        if (form.Owner?.Icon != null) form.Icon = form.Owner.Icon;
        DwmSetWindowAttribute(form.Handle, 20, ref flag, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);
}

internal sealed class ActionButton : Button
{
    public string Symbol { get; set; } = "";
    public bool Quiet { get; set; }
    public bool Avatar { get; set; }
    public override Size GetPreferredSize(Size proposedSize)
    {
        if (!AutoSize) return base.GetPreferredSize(proposedSize);
        var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        return new Size(Math.Max(MinimumSize.Width, text.Width + Math.Max(22, Padding.Horizontal) + (Symbol.Length == 0 ? 0 : 25)),
            Math.Max(MinimumSize.Height, text.Height + Math.Max(12, Padding.Vertical)));
    }

    private bool hover;
    public ActionButton()
    {
        DoubleBuffered = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 3 || Height < 3) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Ui.Background);
        var primary = BackColor == Ui.AccentFill || BackColor == Color.FromArgb(175, 40, 67);
        var fg = Enabled ? ForeColor : Design.Mix(Ui.Muted, Ui.Surface, .1f);
        var fill = hover && Enabled ? primary ? Design.Mix(BackColor, Color.Black, .15f) :
            ForeColor == Color.White ? Design.Mix(BackColor, Color.White, .12f) : Design.Tint : BackColor;
        var area = new RectangleF(1, 1, Width - 2.5f, Height - 2.5f);
        using var path = Design.Rounded(area, Avatar ? Height / 2f : 7);
        using var brush = new SolidBrush(Enabled ? fill : Ui.Background);
        using var border = new Pen(Focused ? Ui.Accent : primary && Enabled ? fill : Ui.Border, Focused ? 2 : 1);
        if (Avatar || !Quiet || hover || Focused)
        {
            g.FillPath(brush, path);
            if (!Quiet || Focused) g.DrawPath(border, path);
        }
        if (Focused && primary)
        {
            using var inner = Design.Rounded(RectangleF.Inflate(area, -3, -3), Avatar ? Height / 2f : 4);
            g.DrawPath(Pens.White, inner);
        }
        var text = Rectangle.Inflate(ClientRectangle, -3, 0);
        if (Symbol.Length != 0)
        {
            var length = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            text.X = Math.Max(4, (Width - length - 23) / 2);
            using var icon = Design.IconFont(10);
            TextRenderer.DrawText(g, Symbol, icon, new Rectangle(text.X, 0, 19, Height), fg, Design.Center);
            text.X += 23;
            text.Width = Math.Max(1, Width - text.X - 4);
            TextRenderer.DrawText(g, Text, Font, text, fg, Design.Center & ~TextFormatFlags.HorizontalCenter);
        }
        else if (TextAlign == ContentAlignment.MiddleLeft)
        {
            text.Inflate(-9, 0);
            TextRenderer.DrawText(g, Text, Font, text, fg, Design.Center & ~TextFormatFlags.HorizontalCenter);
        }
        else TextRenderer.DrawText(g, Text, Font, text, fg, Design.Center);
    }
}

internal sealed class NavButton : Button
{
    public bool SelectedPage { get; set; }
    public bool Compact { get; set; }
    public string Glyph { get; init; } = "";
    private bool hot;
    public NavButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Margin = new Padding(0, 0, 0, 2);
        BackColor = Design.Sidebar;
        Height = 36;
        Font = Ui.Font(9.5f);
    }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Design.Sidebar);
        using var path = Design.Rounded(new RectangleF(0, 0, Width - 1, Height - 1), 8);
        using var fill = new SolidBrush(SelectedPage ? Color.FromArgb(77, 78, 200) : Color.FromArgb(38, 53, 89));
        if (SelectedPage || hot || Focused) g.FillPath(fill, path);
        if (Focused) g.DrawPath(Pens.LightSteelBlue, path);
        using var icon = Design.IconFont(11);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, Glyph, icon, new Rectangle(0, 0, Compact ? Width : 42, Height),
            SelectedPage ? Color.White : Color.FromArgb(179, 196, 230), flags | TextFormatFlags.HorizontalCenter);
        if (!Compact) TextRenderer.DrawText(g, Text, Font, new Rectangle(43, 0, Math.Max(1, Width - 45), Height),
            SelectedPage ? Color.White : Color.FromArgb(227, 234, 249), flags | TextFormatFlags.EndEllipsis);
    }
}

