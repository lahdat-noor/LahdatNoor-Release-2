using System;
using UnityEngine;
using Unity.Notifications.Android;
using UnityEngine.Android;

public class AnnouncementNotificationManager : MonoBehaviour
{
    private const string AnnouncementsChannelId = "lahdat_noor_announcements";

    public static AnnouncementNotificationManager Instance;

    private void Awake()
    {
        // ما نستخدم DontDestroyOnLoad عشان ما يضرب الواجهات عند التنقل بين السينات
        Instance = this;
    }

    private void Start()
    {
        // طلب الصلاحية صار مسؤولية FCMManager فقط، هنا نسجّل القناة بس
        RegisterAnnouncementChannel();
    }

    private void RegisterAnnouncementChannel()
    {
        try
        {
            var announcementChannel = new AndroidNotificationChannel()
            {
                Id = AnnouncementsChannelId,
                Name = "Mosque Announcements",
                Importance = Importance.High, // 👈 مهم جداً عشان يطلع البانر العلوي (Heads-up)
                Description = "Notifications for new mosque announcements"
            };
            AndroidNotificationCenter.RegisterNotificationChannel(announcementChannel);
            Debug.Log("✅ قناة إشعارات الإعلانات مسجّلة بنجاح: " + AnnouncementsChannelId);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("⚠️ تعذر تسجيل قناة الإشعارات: " + ex.Message);
        }
    }

    // ملاحظة: ما عاد نستخدم هذي الدالة لإرسال إشعارات محلية،
    // لأن الإرسال الفعلي صار عبر FCM من السيرفر (Edge Function).
    // خليتها موجودة فقط احتياطياً لو احتجتِ إشعار محلي مستقبلاً.
    public void SendLocalAnnouncementNotification(string title, string content)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
        {
            var notification = new AndroidNotification
            {
                Title = title,
                Text = content,
                FireTime = DateTime.Now.AddSeconds(1),
                SmallIcon = "default",
                LargeIcon = "default"
            };

            AndroidNotificationCenter.SendNotification(notification, AnnouncementsChannelId);
        }
#endif
    }
}