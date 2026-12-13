using System.IO;
using System.Text.Json;

namespace Tunix.Connect.Desktop;

internal sealed record UiPreferences(bool LightTheme = false, bool NetworkNotifications = true, bool BorrowNotifications = true, bool PreferOffline = false, bool SkipBorrowOffer = false);
internal static class UiPreferencesStore
{
    private static readonly string PathName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tunix Connect", "ui-preferences.json");
    public static UiPreferences Read()
    {
        if (!File.Exists(PathName)) return new();
        using var stream = File.OpenRead(PathName);
        if (stream.Length > 4096) throw new InvalidDataException("Preferences too large.");
        return JsonSerializer.Deserialize<UiPreferences>(stream) ?? throw new InvalidDataException("Empty preferences.");
    }
    public static void Write(UiPreferences value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        var temp = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value);
                stream.Flush(true);
            }
            File.Move(temp, PathName, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
