using System.IO;
using System.Text.Json;
using ScreenKeys.Models;

namespace ScreenKeys.Services;

/// <summary>把按钮配置保存为本地 JSON。</summary>
public class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public string FilePath { get; }

    public ConfigStore()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScreenKeys");
        Directory.CreateDirectory(dir);
        FilePath = Path.Combine(dir, "config.json");
    }

    public List<HotkeyBinding> Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var list = JsonSerializer.Deserialize<List<HotkeyBinding>>(File.ReadAllText(FilePath), JsonOptions);
                if (list is { Count: > 0 })
                {
                    if (ShortcutCatalog.IsPreviousDefault(list))
                    {
                        list = ShortcutCatalog.Defaults();
                        Save(list);
                    }
                    return list;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"配置读取失败: {ex.Message}");
        }
        return ShortcutCatalog.Defaults();
    }

    public void Save(List<HotkeyBinding> bindings)
    {
        var json = JsonSerializer.Serialize(bindings, JsonOptions);
        var tempPath = $"{FilePath}.tmp";
        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, FilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    public static List<HotkeyBinding> Default() => ShortcutCatalog.Defaults();
}
