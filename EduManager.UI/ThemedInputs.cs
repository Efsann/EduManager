using System.Runtime.InteropServices;

namespace EduManager.UI;

internal static class NativeTheme
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr handle, string? theme, string? id);

    public static void Apply(Control root)
    {
        if (root.IsDisposed || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041)) return;
        if (root.IsHandleCreated && root is ScrollableControl or ScrollBar or ListBox or TextBoxBase or DateTimePicker or ComboBox)
            SetWindowTheme(root.Handle, Ui.Dark ? "DarkMode_Explorer" : "Explorer", null);
        foreach (Control control in root.Controls) Apply(control);
    }
}

// Win32 still handles calendar drop-downs, checking, focus and keyboard date entry.
internal sealed class SchoolDatePicker : DateTimePicker
{
    public string EmptyMessage { get; init; } = "None";
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg is not (0xF or 0x317 or 0x318) || !IsHandleCreated || Focused || Width < 45) return;
        using var g = m.Msg is 0x317 or 0x318 && m.WParam != IntPtr.Zero ? Graphics.FromHdc(m.WParam) : CreateGraphics();
        g.Clear(Ui.Surface);
        using var border = new Pen(Design.InputBorder);
        g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        var left = 4;
        if (ShowCheckBox)
        {
            int n = Math.Clamp(Height - 12, 11, 16);
            g.DrawRectangle(border, 6, 6, n, n);
            if (Checked) TextRenderer.DrawText(g, "✓", Font, new Rectangle(4, 0, n+5, Height), Ui.Accent,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            left = n + 10;
        }
        TextRenderer.DrawText(g, ShowCheckBox && !Checked ? Ui.T(EmptyMessage) : Value.ToString(CustomFormat, Ui.Culture), Font, new Rectangle(left, 0, Width-left-23, Height),
            Enabled && (!ShowCheckBox || Checked) ? Ui.TextColor : Ui.Muted,
            TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        using var icons = Design.IconFont(9);
        TextRenderer.DrawText(g, ShowUpDown ? "\uE823" : "\uE787", icons, new Rectangle(Width - 24, 0, 22, Height),
            Ui.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
    }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
}

internal sealed class MenuColors : ProfessionalColorTable
{
    public override Color ToolStripGradientBegin => Ui.Surface;
    public override Color ToolStripGradientMiddle => Ui.Surface;
    public override Color ToolStripGradientEnd => Ui.Surface;
    public override Color ButtonSelectedGradientBegin => Design.Tint;
    public override Color ButtonSelectedGradientMiddle => Design.Tint;
    public override Color ButtonSelectedGradientEnd => Design.Tint;
    public override Color ButtonPressedGradientBegin => Design.Tint;
    public override Color ButtonPressedGradientMiddle => Design.Tint;
    public override Color ButtonPressedGradientEnd => Design.Tint;
    public override Color MenuItemSelected => Design.Tint;
    public override Color MenuItemBorder => Ui.Border;
    public override Color ToolStripDropDownBackground => Ui.Surface;
    public override Color MenuBorder => Ui.Border;
}

internal sealed class SchoolCombo : ComboBox
{
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg is not (0xF or 0x317 or 0x318) || !IsHandleCreated || Width < 45) return;
        using var g = m.Msg is 0x317 or 0x318 && m.WParam != IntPtr.Zero ? Graphics.FromHdc(m.WParam) : CreateGraphics();
        var arrow = new Rectangle(Width - SystemInformation.VerticalScrollBarWidth - 2, 0, SystemInformation.VerticalScrollBarWidth + 2, Height);
        using var brush = new SolidBrush(Ui.Surface);
        g.FillRectangle(brush, arrow);
        g.FillRectangle(brush, 0, 0, Width, 2);
        g.FillRectangle(brush, 0, Height - 2, Width, 2);
        g.FillRectangle(brush, 0, 0, 2, Height);
        using var border = new Pen(Focused ? Ui.Accent : Design.InputBorder);
        g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        using var icons = Design.IconFont(8);
        TextRenderer.DrawText(g, "\uE70D", icons, arrow, Ui.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
    }
}


internal sealed class SchoolNumber : NumericUpDown
{
    public SchoolNumber()
    {
        foreach (Control child in Controls)
        {
            if (child is TextBoxBase) continue;
            child.Paint += (_, e) =>
            {
                if (!Ui.Dark || !Enabled || SystemInformation.HighContrast) return;
                e.Graphics.Clear(Design.Tint);
                using var font = Design.IconFont(7);
                var top = new Rectangle(0, 0, child.Width, child.Height / 2);
                TextRenderer.DrawText(e.Graphics, "\uE70E", font, top, Ui.TextColor, Design.Center);
                top.Y += top.Height;
                TextRenderer.DrawText(e.Graphics, "\uE70D", font, top, Ui.TextColor, Design.Center);
            };
        }
    }
}

