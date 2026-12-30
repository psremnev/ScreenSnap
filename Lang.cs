namespace ScreenSnap
{
    public static class Lang
    {
        public static string Current { get; set; } = "ru";

        private static readonly Dictionary<string, (string Ru, string En)> Dict = new()
        {
            // Главное окно и трей
            ["BtnScreenshot"] = ("📷 Скриншот", "📷 Screenshot"),
            ["BtnRecord"] = ("🎥 Запись", "🎥 Record"),
            ["BtnFolder"] = ("📁 Папка", "📁 Folder"),
            ["BtnClear"] = ("🧹 Очистить", "🧹 Clear"),
            ["ChkAutoStart"] = ("Автозапуск", "Run at startup"),
            ["LblSnapKey"] = ("Клавиша скриншота:", "Screenshot hotkey:"),
            ["LblRecKey"] = ("Запись видео:", "Start recording:"),
            ["LblStopKey"] = ("Остановка видео:", "Stop recording:"),
            ["PressCombo"] = ("Нажмите комбинацию...", "Press combination..."),
            ["ChkClickCircle"] = ("Кружок при клике", "Click circle"),
            ["ChkLiveDraw"] = ("Маркер в записи", "Live marker"),
            ["ChkShowKeys"] = ("Показ клавиш", "Show keystrokes"),
            ["TrayOpen"] = ("Открыть", "Open"),
            ["TraySnap"] = ("Сделать скриншот", "Take screenshot"),
            ["TrayRec"] = ("Записать область", "Record region"),
            ["TrayExit"] = ("Выход", "Exit"),
            ["VideoBadge"] = ("▶ ВИДЕО", "▶ VIDEO"),
            ["StatusKeys"] = ("Скрин: {0} | Старт: {1} | Стоп: {2}", "Snap: {0} | Rec: {1} | Stop: {2}"),
            ["StatusBusy"] = ("Одна из горячих клавиш занята другой программой.", "One of the hotkeys is already in use."),
            ["ClearConfirm"] = ("Удалить все скриншоты и видеозаписи без возможности восстановления?", "Delete all screenshots and recordings permanently?"),

            // Уведомление
            ["ToastTitle"] = ("ScreenSnap активен", "ScreenSnap is active"),
            ["ToastHint"] = ("Нажмите {0} для захвата области", "Press {0} to capture region"),

            // Редактор
            ["EditorTitle"] = ("ScreenSnap — Редактор", "ScreenSnap — Editor"),
            ["ToolArrow"] = ("↗ Стрелка", "↗ Arrow"),
            ["ToolRect"] = ("⬜ Рамка", "⬜ Rectangle"),
            ["ToolPen"] = ("✏ Маркер", "✏ Marker"),
            ["ToolText"] = ("🔤 Текст", "🔤 Text"),
            ["ToolBlur"] = ("💧 Размытие", "💧 Blur"),
            ["BtnUndo"] = ("↩ Отменить", "↩ Undo"),
            ["BtnCopy"] = ("📋 Копировать", "📋 Copy"),
            ["BtnDone"] = ("✓ Готово", "✓ Done"),
            ["DefaultText"] = ("Текст...", "Text..."),

            // Запись
            ["RecMarker"] = ("✏ Маркер", "✏ Marker"),
            ["RecStop"] = ("⏹ Стоп ({0})", "⏹ Stop ({0})"),
            ["RecSaving"] = ("Сохранение...", "Saving...")
        };

        public static string Get(string key, params object[] args)
        {
            if (!Dict.TryGetValue(key, out var pair)) return key;
            string template = Current == "en" ? pair.En : pair.Ru;
            return args.Length > 0 ? string.Format(template, args) : template;
        }
    }
}
