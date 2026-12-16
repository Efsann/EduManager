using EduManager.Business;
using EduManager.DataAccess;
using Microsoft.Extensions.DependencyInjection;

namespace EduManager.UI;

internal sealed class DesktopHost : IDisposable
{
    private readonly PreferenceFile preferences;
    private ServiceProvider? provider;

    public DesktopHost(PreferenceFile preferences, UserPreferences initial)
    {
        this.preferences = preferences;
        Options = initial;
        Ui.Configure(initial);
    }

    public UserPreferences Options { get; private set; }
    public SqlSchool? Database { get; private set; }
    public SchoolService Service => provider!.GetRequiredService<SchoolService>();
    public SchoolSession Session => provider!.GetRequiredService<SchoolSession>();

    public void Save(UserPreferences options)
    {
        preferences.Save(options);
        Options = options;
        Ui.Configure(options);
    }

    public async Task<bool> ConnectAsync(IWin32Window owner, UserPreferences options, bool persist, bool demonstration = false)
    {
        var school = new SqlSchool(options.Server, options.Database, options.TrustCertificate);
        await school.MigrateAsync();
        var services = new ServiceCollection()
            .AddSingleton<ISchoolStore>(new EfSchoolStore(school.Options))
            .AddSingleton(TimeProvider.System)
            .AddSingleton<SchoolSession>()
            .AddSingleton<SchoolService>()
            .AddSingleton<SchoolSetup>()
            .BuildServiceProvider();
        var connected = false;
        try
        {
            var setup = services.GetRequiredService<SchoolSetup>();
            if (demonstration && !await setup.HasAccountsAsync())
                await setup.InitializeAsync(true);
            if (!await setup.HasAccountsAsync())
            {
                using var init = new EditDialog("SetupMode");
                init.Check("DemoData", false);
                init.AddText("NewPassword", "", secret: true);
                init.AddText("RepeatPassword", "", secret: true);
                init.OnChange("DemoData", () =>
                {
                    init.Enable("NewPassword", !init.Checked("DemoData"));
                    init.Enable("RepeatPassword", !init.Checked("DemoData"));
                });
                init.Submit = async () =>
                {
                    var demo = init.Checked("DemoData");
                    if (!demo && init.Value("NewPassword") != init.Value("RepeatPassword"))
                        throw new SchoolException(Ui.Az("PasswordMismatch"), Ui.En("PasswordMismatch"));
                    await setup.InitializeAsync(demo, init.Value("NewPassword"));
                };
                if (init.ShowDialog(owner) != DialogResult.OK) return false;
            }
            if (!options.PersonalAppearance)
            {
                var defaults = await setup.DefaultAppearanceAsync();
                if (defaults != null) options = options with { Language = defaults.Value.Language, Dark = defaults.Value.Dark };
            }
            if (persist || Options != options) Save(options);
            provider?.Dispose();
            provider = services;
            Database = school;
            connected = true;
            return true;
        }
        finally
        {
            if (!connected) services.Dispose();
        }
    }

    public void Dispose() => provider?.Dispose();
}
