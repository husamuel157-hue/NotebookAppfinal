using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using NotebookApp.Services;

namespace NotebookApp
{
    /// <summary>
    /// Task status enumeration (corresponding to color markers)
    /// </summary>
    public enum TaskStatus
    {
        Completed,   // Completed (red√)
        Uncompleted, // Uncompleted (black×)
        InProgress   // In Progress (yellow=)
    }

    /// <summary>
    /// Global task data manager (added weekly status calculation)
    /// </summary>
    public class GlobalTaskManager
    {
        // Singleton instance
        private static readonly Lazy<GlobalTaskManager> _instance = new(() => new GlobalTaskManager());
        public static GlobalTaskManager Instance => _instance.Value;

        // 防重复保存标记
        private bool _isLoading = false;
        private CancellationTokenSource? _saveCts;

        // Global task collections
        public ObservableCollection<TaskItem> DailyShoppingTasks { get; } = new();
        public ObservableCollection<TaskItem> DailyWorkTasks { get; } = new();
        public ObservableCollection<TaskItem> WeeklyShoppingTasks { get; } = new();
        public ObservableCollection<TaskItem> WeeklyWorkTasks { get; } = new();

        private GlobalTaskManager()
        {
            // 加载已保存的数据
            _ = LoadSavedDataAsync();

            // 监听所有集合变化，自动保存
            SubscribeToChanges(DailyShoppingTasks);
            SubscribeToChanges(DailyWorkTasks);
            SubscribeToChanges(WeeklyShoppingTasks);
            SubscribeToChanges(WeeklyWorkTasks);
        }

        private async Task LoadSavedDataAsync()
        {
            _isLoading = true;
            try
            {
                var data = await TaskStorageService.LoadAsync();
                if (data != null)
                {
                    FillCollection(DailyShoppingTasks, data.DailyShoppingTasks);
                    FillCollection(DailyWorkTasks, data.DailyWorkTasks);
                    FillCollection(WeeklyShoppingTasks, data.WeeklyShoppingTasks);
                    FillCollection(WeeklyWorkTasks, data.WeeklyWorkTasks);
                }
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void FillCollection(ObservableCollection<TaskItem> target, List<TaskItem> source)
        {
            target.Clear();
            foreach (var item in source)
            {
                SubscribeItem(item);
                target.Add(item);
            }
        }

        /// <summary>
        /// 订阅单个任务的 PropertyChanged，当 IsCompleted 变化时触发保存
        /// </summary>
        private void SubscribeItem(TaskItem item)
        {
            item.PropertyChanged += OnItemPropertyChanged;
        }

        private void UnsubscribeItem(TaskItem item)
        {
            item.PropertyChanged -= OnItemPropertyChanged;
        }

        private async void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_isLoading) return;
            if (e.PropertyName != nameof(TaskItem.IsCompleted)) return;

            // 只用 IsCompleted 变化触发保存
            await DebouncedSaveAsync();
        }

        private void SubscribeToChanges(ObservableCollection<TaskItem> collection)
        {
            collection.CollectionChanged += OnCollectionChanged;
        }

        private async void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_isLoading) return;

            // 新添加的任务：订阅属性变化
            if (e.NewItems != null)
            {
                foreach (TaskItem item in e.NewItems)
                {
                    SubscribeItem(item);
                }
            }

            // 移除的任务：取消订阅
            if (e.OldItems != null)
            {
                foreach (TaskItem item in e.OldItems)
                {
                    UnsubscribeItem(item);
                }
            }

            await DebouncedSaveAsync();
        }

        /// <summary>
        /// 防抖保存：500ms 内多次触发只写一次文件
        /// </summary>
        private async Task DebouncedSaveAsync()
        {
            _saveCts?.Cancel();
            _saveCts = new CancellationTokenSource();
            try
            {
                await Task.Delay(500, _saveCts.Token);
                await TaskStorageService.SaveAsync(
                    DailyShoppingTasks, DailyWorkTasks,
                    WeeklyShoppingTasks, WeeklyWorkTasks);
            }
            catch (TaskCanceledException)
            {
                // 被新的变更取消，正常
            }
        }

        #region Weekly date helpers
        /// <summary>
        /// Get date list from Monday to Sunday of current week (in order)
        /// </summary>
        public List<DateTime> GetThisWeekDates()
        {
            var today = DateTime.Today;
            var monday = today.AddDays(-(int)today.DayOfWeek + 1);
            if ((int)today.DayOfWeek == 0)
                monday = today.AddDays(-6);

            var weekDates = new List<DateTime>();
            for (int i = 0; i < 7; i++)
            {
                weekDates.Add(monday.AddDays(i));
            }
            return weekDates;
        }

        /// <summary>
        /// Get overall task status for specified date
        /// </summary>
        public TaskStatus GetTaskStatusForDate(DateTime date)
        {
            var dailyTasks = DailyShoppingTasks.Concat(DailyWorkTasks)
                .Where(t => t.TaskDate.Date == date.Date)
                .ToList();

            if (dailyTasks.Count == 0)
                return TaskStatus.InProgress;

            bool allCompleted = dailyTasks.All(t => t.IsCompleted);
            return allCompleted ? TaskStatus.Completed : TaskStatus.Uncompleted;
        }

        /// <summary>
        /// Get week day name for date (Monday/Tuesday...Sunday)
        /// </summary>
        public string GetWeekDayName(DateTime date)
        {
            return date.DayOfWeek switch
            {
                DayOfWeek.Monday => "Mon",
                DayOfWeek.Tuesday => "Tue",
                DayOfWeek.Wednesday => "Wed",
                DayOfWeek.Thursday => "Thu",
                DayOfWeek.Friday => "Fri",
                DayOfWeek.Saturday => "Sat",
                DayOfWeek.Sunday => "Sun",
                _ => ""
            };
        }
        #endregion

        #region Original methods
        public List<TaskItem> GetUncompletedDailyTasks()
        {
            var allDailyTasks = DailyShoppingTasks.Concat(DailyWorkTasks).ToList();
            return allDailyTasks.Where(t => !t.IsCompleted).ToList();
        }

        public void CompleteAllUnfinishedDailyTasks()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                foreach (var task in DailyShoppingTasks.Where(t => !t.IsCompleted))
                    task.IsCompleted = true;
                foreach (var task in DailyWorkTasks.Where(t => !t.IsCompleted))
                    task.IsCompleted = true;
            });
        }

        public void CompleteAllUnfinishedWeeklyTasks()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                foreach (var task in WeeklyShoppingTasks.Where(t => !t.IsCompleted))
                    task.IsCompleted = true;
                foreach (var task in WeeklyWorkTasks.Where(t => !t.IsCompleted))
                    task.IsCompleted = true;
            });
        }

        public int GetDailyTaskCompletionCount()
        {
            var allDailyTasks = DailyShoppingTasks.Concat(DailyWorkTasks).ToList();
            return allDailyTasks.Count(t => t.IsCompleted);
        }

        public int GetWeeklyTaskCompletionCount()
        {
            var allWeeklyTasks = WeeklyShoppingTasks.Concat(WeeklyWorkTasks).ToList();
            return allWeeklyTasks.Count(t => t.IsCompleted);
        }

        public int GetTotalDailyTasks()
        {
            return DailyShoppingTasks.Count + DailyWorkTasks.Count;
        }

        public int GetTotalWeeklyTasks()
        {
            return WeeklyShoppingTasks.Count + WeeklyWorkTasks.Count;
        }

        public double GetDailyCompletionRate()
        {
            var total = GetTotalDailyTasks();
            if (total == 0) return 0;
            return (double)GetDailyTaskCompletionCount() / total;
        }

        public double GetWeeklyCompletionRate()
        {
            var total = GetTotalWeeklyTasks();
            if (total == 0) return 0;
            return (double)GetWeeklyTaskCompletionCount() / total;
        }
        #endregion
    }
}
