// Compiled only when com.unity.mobile.notifications (2.x) is installed: Area69.Unity.asmdef turns the
// package's presence into A69_NOTIFICATIONS. The package's Android assembly exists for the Android
// player and the Editor only, hence the second half of the condition.
// NOTE: this file is NOT covered by the dotnet compile check (the package is not available there).
#if A69_NOTIFICATIONS && (UNITY_ANDROID || UNITY_EDITOR)
using System;
using System.Collections.Generic;
using Area69.UI;
using Unity.Notifications.Android;
using UnityEngine;

namespace Area69.Unity
{
    /// <summary>
    /// Local notifications through Unity's Mobile Notifications package. One Android channel per
    /// LocalNote.channel so players can silence categories in the system settings. The runtime
    /// permission (Android 13+) is requested by AndroidPlatform with UnityEngine.Android.Permission;
    /// the package itself adds POST_NOTIFICATIONS and its receivers to the manifest.
    /// </summary>
    public sealed class MobileNotifications : INotificationsAdapter
    {
        readonly HashSet<string> registered = new HashSet<string>();

        public bool Supported { get { return true; } }

        public void Replace(List<LocalNote> notes)
        {
            if (Application.platform != RuntimePlatform.Android) return;      // the Editor has nothing to schedule on
            try
            {
                if (notes == null || notes.Count == 0)
                {
                    AndroidNotificationCenter.CancelAllNotifications();        // back in the game: clear the tray as well
                    return;
                }
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                for (int i = 0; i < notes.Count; i++)
                {
                    LocalNote n = notes[i];
                    if (n == null) continue;
                    string channel = EnsureChannel(n.channel);
                    var notification = new AndroidNotification();
                    notification.Title = n.title ?? "AREA 69";
                    notification.Text = n.body ?? "";
                    notification.FireTime = DateTimeOffset.FromUnixTimeMilliseconds(n.fireUtcMs).LocalDateTime;
                    notification.ShouldAutoCancel = true;
                    AndroidNotificationCenter.SendNotification(notification, channel);
                }
            }
            catch (Exception e) { Debug.LogWarning("[AREA69] Notifications: " + e.Message); }
        }

        string EnsureChannel(string channel)
        {
            string id, name, description;
            Importance importance = Importance.Default;
            switch (channel)
            {
                case "expeditions": id = "expeditions"; name = "Expeditions"; description = "Teams returning from the wasteland."; break;
                case "lab": id = "lab"; name = "Laboratory"; description = "Mutations, eggs and cloning vats that are ready."; break;
                case "build": id = "build"; name = "Construction"; description = "Rooms and upgrades that have finished."; break;
                case "training": id = "training"; name = "Training"; description = "Staff who have finished a course."; break;
                case "extinction": id = "extinction"; name = "Extinction alerts"; description = "Threats to the whole facility."; importance = Importance.High; break;
                case "daily": id = "daily"; name = "Daily briefing"; description = "A new day in the bunker."; importance = Importance.Low; break;
                default: id = "general"; name = "General"; description = "Everything else."; break;
            }
            if (registered.Add(id))
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(id, name, description, importance));
            return id;
        }
    }
}
#endif
