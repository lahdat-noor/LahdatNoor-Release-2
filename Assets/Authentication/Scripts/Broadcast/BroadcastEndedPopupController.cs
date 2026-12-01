using UnityEngine;

// هذا السكربت مسؤول عن إظهار بوب أب "انتهاء البث" في صفحة المصلي الرئيسية
public class BroadcastEndedPopupController : MonoBehaviour
{
    // البوب أب الخاص بانتهاء البث
    public GameObject broadcastEndedPopup;
    public JoinSceneLoader joinSceneLoader;

    void Start()
    {
        // إذا كان المصلي رجع للهوم بسبب انتهاء البث (جاي من AR Scene)
        if (WorshipperRealtimeReceiver.showBroadcastEndedPopup)
        {
            // نتأكد إن البوب أب موجود ثم نظهره
            if (broadcastEndedPopup != null)
                broadcastEndedPopup.SetActive(true);

            // نرجع الفلاق إلى false عشان ما يتكرر ظهور البوب أب مرة ثانية
            WorshipperRealtimeReceiver.showBroadcastEndedPopup = false;
        }
        else
        {
            // إذا ما فيه انتهاء بث، نتأكد إن البوب أب مخفي
            if (broadcastEndedPopup != null)
                broadcastEndedPopup.SetActive(false);
        }
    }

}