using System.IO;
using System.Text.Json;

namespace ScreenSnap
{
    public class AppSettings
    {
        // Горячая клавиша скриншота
        public uint KeyCode { get; set; } = 0x2C; // PrintScreen
        public uint Modifiers { get; set; } = 0;
        public string HotkeyText { get; set; } = "PrintScreen";

        // Горячая клавиша записи видео
        public uint VideoKeyCode { get; set; } = 0x56; // V
        public uint VideoModifiers { get; set; } = 0x0002 | 0x0004; // Ctrl + Shift
        public string VideoHotkeyText { get; set; } = "Ctrl + Shift + V";

        // Опции во время записи видео
        public bool ShowClickCircle { get; set; } = true;
        public bool EnableLiveDraw { get; set; } = true;
        public bool ShowKeystrokes { get; set; } = true;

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
