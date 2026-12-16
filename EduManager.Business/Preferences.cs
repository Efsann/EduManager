using System.Text.Json;

namespace EduManager.Business;

public sealed record UserPreferences(string Language = "az", bool Dark = false,
    string Server = "", string Database = "SchoolDB", bool TrustCertificate = false, string RememberedUsername = "", bool PersonalAppearance = false);

public sealed class PreferenceFile(string path)
{
    public UserPreferences Load()
    {
        if (!File.Exists(path)) return new();
        using var file = File.OpenRead(path);
        var options = JsonSerializer.Deserialize<UserPreferences>(file) ?? new();
        return options with { Language = options.Language == "en" ? "en" : "az" };
    }

    public void Save(UserPreferences options)
    {
        var destination = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(options, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
