using System.IO;
using System.Text.Json;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

// Current user only. Stores a date reminder, no credentials or license tokens.
internal sealed class BorrowReminderStore
{
    private readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tunix Connect", "borrow-reminder.json");
    public BorrowReminder? Read()
    {
        if (!File.Exists(path)) return null;
        using var stream = File.OpenRead(path);
        if (stream.Length > 4096) throw new InvalidDataException("Reminder exceeds size limit.");
        return JsonSerializer.Deserialize<BorrowReminder>(stream) ?? throw new InvalidDataException("Empty reminder.");
    }
    public void Save(BorrowReminder reminder)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, reminder);
                stream.Flush(true);
            }
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public void Clear() => File.Delete(path);
}
