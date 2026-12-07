using System;
using System.Collections.Generic;

namespace GestureSign.WinUI;

public sealed partial class MainWindow
{
    private static readonly BuiltInName[] ApplicationNames =
    [
        new("(全局动作)", "(Global Actions)", "(全域動作)", "(전역 동작)", "全局动作"),
        new("Windows 资源管理器", "Windows Explorer", "Windows 檔案總管", "Windows 탐색기"),
        new("浏览器", "Browser", "瀏覽器", "브라우저"),
        new("UWP 应用", "UWP App", "UWP 應用程式", "UWP 앱", "uwp application"),
        new("Windows Ink 工作区", "Windows Ink Workspace", "Windows Ink 工作區", "Windows Ink 작업 영역"),
    ];

    private static readonly Lazy<Dictionary<string, BuiltInName>> ApplicationNameIndex = new(() => BuiltInActionNames.IndexBuiltInNames(ApplicationNames));
    private static readonly Lazy<HashSet<string>> UntitledNames = new(() =>
        new HashSet<string>(UiTranslationCatalog.GetKnownTranslations("Untitled"), StringComparer.OrdinalIgnoreCase));

    private string ApplicationDisplayName(LegacyApplication app)
    {
        const int matchExecutable = 2;
        var value = app.Name;
        if (string.IsNullOrWhiteSpace(value)) return "";
        if (app.MatchUsing == matchExecutable)
        {
            var productName = ApplicationProductNames.DisplayName(ResolveUiCultureName(_uiCultureName), value, app.MatchString);
            if (!string.Equals(value, productName, StringComparison.Ordinal))
                return productName;
        }
        if (ApplicationNameIndex.Value.TryGetValue(value.Trim(), out var name))
            return L(name.Chinese, name.English, name.TraditionalChinese, name.Korean);

        const string oneNoteSuffix = " - OneNote";
        if (value.EndsWith(oneNoteSuffix, StringComparison.OrdinalIgnoreCase) &&
            UntitledNames.Value.Contains(value[..^oneNoteSuffix.Length].Trim()))
            return L("无标题", "Untitled", "無標題", "제목 없음") + oneNoteSuffix;

        return value;
    }

    private string DisplayName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return L("未命名", "Unnamed", "未命名", "이름 없음");

        var trimmed = value.Trim();
        if (DefaultGestureCaption(trimmed) is string caption) return caption;
        return BuiltInActionNames.DisplayName(value, ResolveUiCultureName(_uiCultureName));
    }
}
