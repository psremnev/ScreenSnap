using System.IO;
using System.Text.Json;

namespace ScreenSnap
{
    public class AppSettings
    {
        public uint KeyCode { get; set; } = 0x2C; // PrintScreen по умолчанию
        public uint Modifiers { get; set; } = 0;  // 0 = без Ctrl/Alt/Shift
        public string HotkeyText { get; set; } = "PrintScreen";

        private static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ScreenSnap", "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var json = File.ReadAllText(SettingsPath);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch { }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this));
            }
            catch { }
        }
    }
}
