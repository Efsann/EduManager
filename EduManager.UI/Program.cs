using EduManager.Business;

namespace EduManager.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) => Ui.Error(null, args.Exception);
        var profile = Environment.GetEnvironmentVariable("EDUMANAGER_PROFILE");
        var path = string.IsNullOrWhiteSpace(profile)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EduManager", "preferences.json")
            : profile;
        var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant())));
        using var single = new Mutex(true, "Local\\EduManager_" + key, out var created);
        if (!created)
        {
            MessageBox.Show(Ui.T("OneInstance"), "EduManager", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var preferences = new PreferenceFile(path);
        UserPreferences initial;
        try { initial = preferences.Load(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Ui.Error(null, error);
            initial = new();
        }
        using var host = new DesktopHost(preferences, initial);
        using var login = new LoginForm(host);
        Application.Run(login);
    }
}
