using GestureSign.WinUI.Services;
using static GestureSign.WinUI.Services.SettingsPressure;

static void Check(bool value, string message)
{
    if (!value) throw new Exception(message);
}

Check(SettingsMemory.Evaluate(Normal, 3500, 8192) == Normal, "Normal");
Check(SettingsMemory.Evaluate(Normal, 1024, 8192) == Low, "Low");
Check(SettingsMemory.Evaluate(Low, 500, 8192) == Critical, "Critical");
Check(SettingsMemory.Evaluate(Critical, 800, 8192) == Critical, "Hold critical");
Check(SettingsMemory.Evaluate(Critical, 1100, 8192) == Low, "Partial recovery");
Check(SettingsMemory.Evaluate(Low, 1500, 8192) == Low, "Hold low");
Check(SettingsMemory.Evaluate(Low, 1800, 8192) == Normal, "Full recovery");
Check(SettingsMemory.Evaluate(Normal, 3000, 65536) == Normal, "Large machine");
var icons = new RecentIcons<object>();
for (int i = 0; i < 128; i++) icons.Put($"Icon{i}", new object());
var visible = icons.Get("ICON0");
icons.Put("new", new object());
Check(visible != null && icons.Get("Icon1") == null, "Evict least recently used");
icons.SetPressure(Low);
Check(Enumerable.Range(0, 128).Count(i => icons.Get($"Icon{i}") != null) == 31, "32 entries including new");
Check(ReferenceEquals(visible, icons.Get("Icon0")), "Retain recently used");
icons.SetPressure(Critical);
icons.Put("late", new object());
Check(icons.Get("Icon0") == null && icons.Get("late") == null, "Clear and reject late loads");
icons.SetPressure(Normal);
icons.Put("a", new object());
icons.Put("A", visible!);
Check(ReferenceEquals(visible, icons.Get("a")), "Replace after recovery");
Console.WriteLine($"PASS: memory pressure transitions, cache limits and eviction. Current pressure: {SettingsMemory.Read(Normal)}");
