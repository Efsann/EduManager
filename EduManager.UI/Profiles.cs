using EduManager.Business;
using EduManager.Entities;

namespace EduManager.UI;

internal partial class MainForm
{
    private async Task ProfileAsync(Module mode, int id)
    {
        var filter = mode switch
        {
            Module.Students => new Filter(StudentId: id),
            Module.Teachers => new Filter(TeacherId: id),
            _ => new Filter(ClassId: id)
        };
        using var dialog = new ProfileForm();
        await dialog.LoadProfileAsync(Service, mode, id, filter);
        if (dialog.ShowDialog(this) == DialogResult.Retry && await RecordEditors.EditAsync(this, Service, mode, id, filter))
            await ReopenTableAsync();
    }
}



