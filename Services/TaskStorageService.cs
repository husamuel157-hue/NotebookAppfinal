using System.Collections.ObjectModel;
using System.Text.Json;

namespace NotebookApp;

/// <summary>
/// 任务数据持久化服务（JSON 文件存储）
/// </summary>
public static class TaskStorageService
{
    private static readonly string FilePath = Path.Combine(
        FileSystem.AppDataDirectory, "tasks.json");

    /// <summary>
    /// 将所有任务保存到本地 JSON 文件
    /// </summary>
    public static async Task SaveAsync(
        ObservableCollection<TaskItem> dailyShopping,
        ObservableCollection<TaskItem> dailyWork,
        ObservableCollection<TaskItem> weeklyShopping,
        ObservableCollection<TaskItem> weeklyWork)
    {
        try
        {
            var data = new TaskStorageData
            {
                DailyShoppingTasks = dailyShopping.ToList(),
                DailyWorkTasks = dailyWork.ToList(),
                WeeklyShoppingTasks = weeklyShopping.ToList(),
                WeeklyWorkTasks = weeklyWork.ToList()
            };

            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(FilePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TaskStorage] Save error: {ex.Message}");
        }
    }

    /// <summary>
    /// 从本地 JSON 文件加载任务数据
    /// </summary>
    public static async Task<TaskStorageData?> LoadAsync()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;

            var json = await File.ReadAllTextAsync(FilePath);
            return JsonSerializer.Deserialize<TaskStorageData>(json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TaskStorage] Load error: {ex.Message}");
            return null;
        }
    }
}

public class TaskStorageData
{
    public List<TaskItem> DailyShoppingTasks { get; set; } = new();
    public List<TaskItem> DailyWorkTasks { get; set; } = new();
    public List<TaskItem> WeeklyShoppingTasks { get; set; } = new();
    public List<TaskItem> WeeklyWorkTasks { get; set; } = new();
}
