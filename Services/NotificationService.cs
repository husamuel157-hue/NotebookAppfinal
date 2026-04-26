using Android.Content;

namespace NotebookApp.Services;

/// <summary>
/// 跨平台本地通知服务
/// </summary>
public static class NotificationService
{
    public const string ChannelId = "app_notification";
    public const string ChannelName = "APP通知";

    /// <summary>
    /// 发送一条本地通知（仅在 >= Android 13 时处理权限）
    /// </summary>
    public static async Task<bool> SendNotificationAsync(string title, string message)
    {
#if ANDROID
        return await SendAndroidNotificationAsync(title, message);
#elif IOS
        await SendiOSNotificationAsync(title, message);
        return true;
#else
        await Task.CompletedTask;
        System.Diagnostics.Debug.WriteLine($"[Notification] {title}: {message}");
        return true;
#endif
    }

#if ANDROID
    private static async Task<bool> SendAndroidNotificationAsync(string title, string message)
    {
        var context = Android.App.Application.Context;

        // Android 13+ (API 33+) 需要运行时权限
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
        {
            var permissionStatus = await CheckAndRequestNotificationPermissionAsync();
            if (!permissionStatus)
            {
                System.Diagnostics.Debug.WriteLine("[Notification] POST_NOTIFICATIONS 权限被拒绝，通知未发送");
                return false;
            }
        }

        // 创建通知通道（Android 8.0+ 必须）
        CreateNotificationChannel(context);

        // 点击通知打开APP首页
        var intent = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName ?? "");
        var pendingIntentFlags = Android.App.PendingIntentFlags.UpdateCurrent;
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.S)
        {
            pendingIntentFlags |= Android.App.PendingIntentFlags.Mutable;
        }
        var pendingIntent = Android.App.PendingIntent.GetActivity(
            context, 0, intent, pendingIntentFlags);

        // 构建通知
        var builder = new Android.App.Notification.Builder(context, ChannelId)
            .SetContentTitle(title)
            .SetContentText(message)
            .SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)
            .SetAutoCancel(true)                    // 点击后自动清除通知
            .SetContentIntent(pendingIntent)        // 点击跳转到APP首页
            .SetDefaults(Android.App.NotificationDefaults.Sound | Android.App.NotificationDefaults.Vibrate);

        // 获取 NotificationManager
        var manager = context.GetSystemService(Context.NotificationService) as Android.App.NotificationManager;
        if (manager == null) return false;

        var notificationId = (int)(DateTime.UtcNow.Ticks % int.MaxValue);
        manager.Notify(notificationId, builder.Build());

        System.Diagnostics.Debug.WriteLine($"[Notification] 已发送: {title} - {message}");
        return true;
    }

    private static void CreateNotificationChannel(Android.Content.Context context)
    {
        if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;

        var channel = new Android.App.NotificationChannel(
            ChannelId,
            ChannelName,
            Android.App.NotificationImportance.High)  // 设为 High 确保通知能弹出
        {
            Description = "APP通知通道"
        };

        var manager = context.GetSystemService(Context.NotificationService) as Android.App.NotificationManager;
        manager?.CreateNotificationChannel(channel);
    }

    private static Task<bool> CheckAndRequestNotificationPermissionAsync()
    {
        var tcs = new TaskCompletionSource<bool>();

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var context = Android.App.Application.Context;

            // 检查是否已有权限
            if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
            {
                var status = context.CheckSelfPermission(Android.Manifest.Permission.PostNotifications);
                if (status == Android.Content.PM.Permission.Granted)
                {
                    tcs.TrySetResult(true);
                    return;
                }

                // 需要申请权限 - 通过 Activity 来请求
                var activity = Platform.CurrentActivity;
                if (activity != null)
                {
                    // 请求权限
                    activity.RequestPermissions(
                        new[] { Android.Manifest.Permission.PostNotifications },
                        1001);

                    // 等待权限结果（简化为异步延迟等待）
                    // 注意：更完善的方案需要重写 OnRequestPermissionsResult
                    await Task.Delay(500);

                    // 再次检查
                    var finalStatus = context.CheckSelfPermission(Android.Manifest.Permission.PostNotifications);
                    tcs.TrySetResult(finalStatus == Android.Content.PM.Permission.Granted);
                }
                else
                {
                    tcs.TrySetResult(false);
                }
            }
            else
            {
                // Android 12 及以下不需要运行时权限
                tcs.TrySetResult(true);
            }
        });

        return tcs.Task;
    }
#endif

#if IOS
    private static async Task SendiOSNotificationAsync(string title, string message)
    {
        await Task.CompletedTask;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var center = UserNotifications.UNUserNotificationCenter.Current;
            var (granted, _) = await center.RequestAuthorizationAsync(
                UserNotifications.UNAuthorizationOptions.Alert |
                UserNotifications.UNAuthorizationOptions.Badge |
                UserNotifications.UNAuthorizationOptions.Sound);

            if (!granted) return;

            var content = new UserNotifications.UNMutableNotificationContent
            {
                Title = title,
                Body = message,
                Sound = UserNotifications.UNNotificationSound.Default
            };

            var trigger = UserNotifications.UNTimeIntervalNotificationTrigger.CreateTrigger(1, false);
            var requestId = Guid.NewGuid().ToString();
            var request = UserNotifications.UNNotificationRequest.FromIdentifier(requestId, content, trigger);
            await center.AddNotificationRequestAsync(request);
        });
    }
#endif
}
