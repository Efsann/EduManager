using System.Drawing.Printing;

namespace EduManager.UI;

internal partial class MainForm
{
    private void PreviewReport(PrintDocument document)
    {
        using var preview = new PrintPreviewDialog
        {
            Document = document, UseAntiAlias = true, Text = Ui.T("PrintPreview"),
            StartPosition = FormStartPosition.CenterParent, Icon = Icon
        };
        using var toolbarFont = Ui.Font(9, FontStyle.Bold);
        preview.Load += (_, _) =>
        {
            // Let the native preview finish DPI scaling before constraining its window.
            var bounds = Rectangle.Intersect(Bounds, Screen.FromControl(this).WorkingArea);
            if (bounds.Width < 600 || bounds.Height < 400) bounds = Screen.FromControl(this).WorkingArea;
            preview.Size = new Size(Math.Min(bounds.Width - 24, 1260), Math.Min(bounds.Height - 24, 875));
            preview.Location = new Point(bounds.Left + (bounds.Width - preview.Width) / 2, bounds.Top + (bounds.Height - preview.Height) / 2);
            Design.ApplyFrame(preview);
            NativeTheme.Apply(preview);
            preview.PrintPreviewControl.BackColor = Ui.Dark ? Ui.Background : Ui.Border;
            var bar = preview.Controls.OfType<ToolStrip>().FirstOrDefault();
            if (bar == null) return;
            bar.Renderer = new ToolStripProfessionalRenderer(new MenuColors());
            bar.BackColor = Ui.Surface;
            bar.ForeColor = Ui.TextColor;
            bar.Font = toolbarFont;
            bar.GripStyle = ToolStripGripStyle.Hidden;
            bar.Padding = new Padding(8, 6, 8, 6);
            // Retain the framework's commands, shortcuts, zoom menu and page selector.
            foreach (ToolStripItem item in bar.Items)
            {
                var label = item.Name switch
                {
                    "printToolStripButton" => Ui.T("PreviewPrint"),
                    "zoomToolStripSplitButton" => Ui.T("PreviewZoom"),
                    "onepageToolStripButton" => Ui.T("PreviewOne"),
                    "twopagesToolStripButton" => Ui.T("PreviewMany", 2),
                    "threepagesToolStripButton" => Ui.T("PreviewMany", 3),
                    "fourpagesToolStripButton" => Ui.T("PreviewMany", 4),
                    "sixpagesToolStripButton" => Ui.T("PreviewMany", 6),
                    "pageToolStripLabel" => Ui.T("PreviewPage"),
                    "closeToolStripButton" => Ui.T("Close"),
                    _ => null
                };
                if (item is ToolStripControlHost host)
                {
                    host.Control.BackColor = Ui.Surface;
                    host.Control.ForeColor = Ui.TextColor;
                    host.Control.AccessibleName = Ui.T("PreviewPage");
                }
                if (label == null) continue;
                item.Text = item.AccessibleName = item.ToolTipText = label;
                item.DisplayStyle = ToolStripItemDisplayStyle.Text;
                item.AutoSize = true;
                item.Padding = new Padding(7, 5, 7, 5);
                item.ForeColor = item.Name == "printToolStripButton" ? Ui.Accent : Ui.TextColor;
                if (item is not ToolStripSplitButton zoom) continue;
                zoom.DropDown.Renderer = bar.Renderer;
                zoom.DropDown.BackColor = Ui.Surface;
                foreach (ToolStripItem entry in zoom.DropDownItems) entry.ForeColor = Ui.TextColor;
                if (zoom.DropDownItems.Count > 0) zoom.DropDownItems[0].Text = Ui.T("PreviewAuto");
            }
        };
        preview.ShowDialog(this);
    }
}
