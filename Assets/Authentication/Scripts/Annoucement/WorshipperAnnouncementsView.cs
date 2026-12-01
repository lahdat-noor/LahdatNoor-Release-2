using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

[System.Serializable]
public class FavMosqueItem
{
    public long mosque_id;
}

[System.Serializable]
public class MosqueData
{
    public string name;
    public string location;
    public double latitude;
    public double longitude;
    public string google_map_url;
}

[System.Serializable]
public class AnnouncementItemFromServer
{
    public long announcement_id;
    public string title;
    public string content;
    public string creation_date;
    public bool is_scheduled;
    public bool is_edited;
    public bool is_deleted;
    public string publish_date;
    public long mosque_id;
    public string updated_at;
    public MosqueData mosque;
}

public static class SupabaseJsonHelper
{
    public static T[] FromJsonArray<T>(string json)
    {
        string newJson = "{\"items\":" + json + "}";
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(newJson);
        return wrapper.items;
    }

    [System.Serializable]
    private class Wrapper<T>
    {
        public T[] items;
    }
}

public class WorshipperAnnouncementsView : MonoBehaviour
{
    [Header("Supabase Config")]
    [SerializeField] private SupabaseConfig config;

    [Header("Font Config")]
    [SerializeField] private TMP_FontAsset arabicFont;

    [Header("UI Containers & Prefabs")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject announcementCardPrefab;
    [SerializeField] private TMP_Text emptyStateText;

    [Header("Detail Modal UI (Popup)")]
    [SerializeField] private GameObject detailModalPanel;
    [SerializeField] private TMP_Text modalMosqueNameText;
    [SerializeField] private TMP_Text modalTitleText;
    [SerializeField] private TMP_Text modalDateText;
    [SerializeField] private TMP_Text modalContentText;
    [SerializeField] private Button modalLocationButton;
    [SerializeField] private Button modalCloseButton;

    [Header("Bottom Navigation")]

    [SerializeField] private SimpleBottomNavigation bottomNavigation;

    [Header("Text Truncation Settings")]
    [SerializeField] private int maxContentLength = 45;

    private bool loadSingleMosqueOnly = false;
    private long selectedMosqueId;

    private void Start()
    {
        Debug.Log("🚀 WorshipperAnnouncementsView بدأ الشغل!");

        if (detailModalPanel != null)
        {
            detailModalPanel.SetActive(false);
        }

        if (modalCloseButton != null)
        {
            modalCloseButton.onClick.RemoveAllListeners();
            modalCloseButton.onClick.AddListener(CloseDetailModal);
        }

        ShowEmptyStateText(false);
    }

    private void OnEnable()
    {
        // نمسح عرض المسجد السابق قبل تحميل الجديد
        ClearCards();
        ShowEmptyStateText(false);

        // لو كان Popup إعلان قديم مفتوح، نقفله
        if (detailModalPanel != null)
        {
            detailModalPanel.SetActive(false);
        }

        if (loadSingleMosqueOnly)
        {
            StartCoroutine(
                FetchAnnouncementsByMosqueIds(
                    selectedMosqueId.ToString()
                )
            );

            loadSingleMosqueOnly = false;
        }
        else
        {
            LoadPublishedAnnouncements();
        }
    }

    private void SetTextFont(TMP_Text textComponent)
    {
        if (arabicFont != null && textComponent != null)
        {
            textComponent.font = arabicFont;
        }
    }

    private void ShowEmptyStateText(bool show)
    {
        if (emptyStateText != null)
        {
            if (show)
            {
                SetTextFont(emptyStateText);
                emptyStateText.text = ArabicSupport.Fix("لا توجد إعلانات متاحة حالياً", false, false);
            }
            emptyStateText.gameObject.SetActive(show);
        }
    }

    private void ClearCards()
    {
        if (contentParent == null) return;
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }
    }

    public void LoadPublishedAnnouncements()
    {
        StartCoroutine(FetchAnnouncementsRoutine());
    }

    private IEnumerator FetchAnnouncementsRoutine()
    {
        GlobalUIManager.Instance?.ShowLoading("جاري تحميل الإعلانات...");

        if (config == null) config = UnityEngine.Object.FindFirstObjectByType<SupabaseConfig>();
        if (config == null)
        {
            Debug.LogError("[WorshipperAnnouncementsView] خطأ: لم يتم العثور على SupabaseConfig!");
            GlobalUIManager.Instance?.HideLoading();
            yield break;
        }

        string userId = PlayerPrefs.GetString("user_id", "");
        Debug.Log("[WorshipperAnnouncementsView] User ID الحالي: " + userId);

        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogError("[WorshipperAnnouncementsView] تحذير: User ID فارغ تماماً في PlayerPrefs!");
            GlobalUIManager.Instance?.HideLoading();
            ClearCards();
            ShowEmptyStateText(true);
            yield break;
        }

        string url = $"https://{config.supabaseUrl}.supabase.co/rest/v1/favourite_mosque?user_id=eq.{userId}&select=mosque_id";
        Debug.Log("[WorshipperAnnouncementsView] رابط جلب المساجد المفضلة: " + url);

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + config.publishableKey);

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                Debug.Log("[WorshipperAnnouncementsView] تم جلب المفضلات بنجاح، الرد: " + json);

                if (!string.IsNullOrWhiteSpace(json) && json.Trim() != "[]")
                {
                    FavMosqueItem[] favs = SupabaseJsonHelper.FromJsonArray<FavMosqueItem>(json);
                    List<string> mosqueIds = favs.Select(f => f.mosque_id.ToString()).Distinct().ToList();
                    string idsJoined = string.Join(",", mosqueIds);

                    yield return StartCoroutine(FetchAnnouncementsByMosqueIds(idsJoined));
                }
                else
                {
                    Debug.LogWarning("[WorshipperAnnouncementsView] المستخدم ليس لديه أي مساجد مفضلة مسجلة.");
                    GlobalUIManager.Instance?.HideLoading();
                    ClearCards();
                    ShowEmptyStateText(true);
                }
            }
            else
            {
                Debug.LogError("[WorshipperAnnouncementsView] فشل طلب المفضلات. الرمز: " + request.responseCode + " | الخطأ: " + request.error);
                GlobalUIManager.Instance?.HideLoading();
                ClearCards();
                ShowEmptyStateText(true);
            }
        }
    }

    private IEnumerator FetchAnnouncementsByMosqueIds(string mosqueIds)
    {
        string url = $"https://{config.supabaseUrl}.supabase.co/rest/v1/announcement?mosque_id=in.({mosqueIds})&order=publish_date.desc&select=*,mosque:mosque_id(name,location,latitude,longitude,google_map_url)";
        Debug.Log("[WorshipperAnnouncementsView] رابط جلب الإعلانات للمساجد: " + url);

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + config.publishableKey);

            yield return request.SendWebRequest();

            GlobalUIManager.Instance?.HideLoading();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                Debug.Log("[WorshipperAnnouncementsView] استجابة إعلانات المساجد: " + json);

                if (!string.IsNullOrWhiteSpace(json) && json.Trim() != "[]")
                {
                    AnnouncementItemFromServer[] records = SupabaseJsonHelper.FromJsonArray<AnnouncementItemFromServer>(json);
                    var publishedRecords = records.Where(r =>
                        !r.is_scheduled ||
                        (DateTime.TryParse(r.publish_date, out DateTime pDate) && pDate <= DateTime.Now)
                    ).ToArray();

                    Debug.Log("[WorshipperAnnouncementsView] عدد الإعلانات المنشورة بعد الفلترة: " + publishedRecords.Length);

                    if (publishedRecords.Length > 0)
                    {
                        CheckAndTriggerNotifications(publishedRecords);
                        BuildAnnouncementCards(publishedRecords);
                    }
                    else
                    {
                        ClearCards();
                        ShowEmptyStateText(true);
                    }
                }
                else
                {
                    Debug.LogWarning("[WorshipperAnnouncementsView] لا توجد إعلانات مطابقة في السيرفر للمساجد المفضلة.");
                    ClearCards();
                    ShowEmptyStateText(true);
                }
            }
            else
            {
                Debug.LogError("[WorshipperAnnouncementsView] فشل جلب الإعلانات. الرمز: " + request.responseCode + " | الخطأ: " + request.error);
                ClearCards();
                ShowEmptyStateText(true);
            }
        }
    }

    private void CheckAndTriggerNotifications(AnnouncementItemFromServer[] records)
    {
        // الاعتماد الكلي على Firebase Push Notifications بدلاً من الإشعارات المحلية
    }

    private bool IsAnnouncementEdited(AnnouncementItemFromServer item)
    {
        if (!item.is_edited) return false;

        // إخفاء إشارة التعديل إذا كان الإعلان مجدولاً ولم يحن وقت نشره المكتوب
        if (item.is_scheduled && DateTime.TryParse(item.publish_date, out DateTime pDate))
        {
            return pDate <= DateTime.Now;
        }

        return item.is_edited;
    }

    private void BuildAnnouncementCards(AnnouncementItemFromServer[] records)
    {
        if (contentParent == null || announcementCardPrefab == null)
        {
            Debug.LogError("[WorshipperAnnouncementsView] خطأ: contentParent أو announcementCardPrefab غير مربطين في الإنسبكتور!");
            return;
        }

        ClearCards();

        if (records == null || records.Length == 0)
        {
            ShowEmptyStateText(true);
            return;
        }

        ShowEmptyStateText(false);

        var sortedRecords = records
            .OrderByDescending(r => ParseDateOrDefault(r.publish_date))
            .ThenByDescending(r => r.announcement_id)
            .ToList();

        foreach (var item in sortedRecords)
        {
            GameObject card = Instantiate(announcementCardPrefab, contentParent);
            card.name = "Card_" + item.announcement_id;

            MonoBehaviour[] scripts = card.GetComponents<MonoBehaviour>();
            foreach (var sc in scripts)
            {
                if (sc != null && sc.GetType().Name == "AnnouncementCard")
                {
                    sc.enabled = false;
                }
            }

            foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
            {
                string objName = child.name.ToLower();
                if (objName.Contains("edit") || objName.Contains("delete") || objName.Contains("status"))
                {
                    child.gameObject.SetActive(false);
                }
            }

            TMP_Text mosqueNameTMP = FindTMPText(card.transform, "MosqueNameText");
            TMP_Text titleTMP = FindTMPText(card.transform, "AnnouncementTitleText");
            TMP_Text contentTMP = FindTMPText(card.transform, "AnnouncementContentText");
            TMP_Text dateTMP = FindTMPText(card.transform, "CreationDateText") ?? FindTMPText(card.transform, "RequestDateText");

            bool isEdited = !item.is_deleted && IsAnnouncementEdited(item);
            string mosqueNameStr = (item.mosque != null && !string.IsNullOrEmpty(item.mosque.name)) ? item.mosque.name : "جامع العباده";

            if (mosqueNameTMP != null)
            {
                mosqueNameTMP.gameObject.SetActive(true);
                SetTextFont(mosqueNameTMP);
                mosqueNameTMP.text = ArabicSupport.Fix(mosqueNameStr, false, false);
            }

            if (titleTMP != null)
            {
                titleTMP.gameObject.SetActive(true);
                SetTextFont(titleTMP);
                titleTMP.text = ArabicSupport.Fix(item.is_deleted ? "تم حذف الإعلان" : item.title, false, false);
            }

            if (contentTMP != null)
            {
                contentTMP.gameObject.SetActive(!item.is_deleted);
                if (!item.is_deleted)
                {
                    SetTextFont(contentTMP);
                    string truncatedContent = TruncateTextWithEllipsis(item.content, maxContentLength);
                    contentTMP.text = ArabicSupport.Fix(truncatedContent, false, false);
                }
            }

            if (dateTMP != null)
            {
                dateTMP.gameObject.SetActive(true);
                SetTextFont(dateTMP);

                string fixedDateStr = ArabicSupport.Fix(FormatDateDisplay(item.publish_date));
                if (isEdited)
                {
                    string fixedBadgeStr = ArabicSupport.Fix("(تم التعديل)", false, false);
                    dateTMP.text = $"<size=70%>{fixedBadgeStr}</size> {fixedDateStr}";
                }
                else
                {
                    dateTMP.text = fixedDateStr;
                }
            }

            AnnouncementItemFromServer currentItem = item;

            Transform viewDetailsTransform = DorTransform(card.transform, "ViewDetailsText");
            if (viewDetailsTransform != null)
            {
                viewDetailsTransform.gameObject.SetActive(!item.is_deleted);
                Button detailsBtn = viewDetailsTransform.GetComponent<Button>();
                if (detailsBtn == null) detailsBtn = viewDetailsTransform.gameObject.AddComponent<Button>();

                detailsBtn.onClick.RemoveAllListeners();
                detailsBtn.interactable = !item.is_deleted;
                if (!item.is_deleted)
                    detailsBtn.onClick.AddListener(() => ShowDetailModal(currentItem));
            }

            Button cardBtn = card.GetComponent<Button>();
            if (cardBtn == null) cardBtn = card.AddComponent<Button>();

            cardBtn.onClick.RemoveAllListeners();
            cardBtn.interactable = !item.is_deleted;
            if (!item.is_deleted)
                cardBtn.onClick.AddListener(() => ShowDetailModal(currentItem));
        }

        Canvas.ForceUpdateCanvases();
        if (contentParent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentParent.GetComponent<RectTransform>());
        }
    }

    private string TruncateTextWithEllipsis(string rawText, int maxLength)
    {
        if (string.IsNullOrEmpty(rawText)) return "";

        if (rawText.Length > maxLength)
        {
            return rawText.Substring(0, maxLength) + "...";
        }
        return rawText;
    }

    private TMP_Text FindTMPText(Transform parent, string name)
    {
        Transform t = DorTransform(parent, name);
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    private Transform DorTransform(Transform parent, string objectName)
    {
        if (parent.name.Trim().Equals(objectName.Trim(), StringComparison.OrdinalIgnoreCase)) return parent;

        foreach (Transform child in parent)
        {
            Transform result = DorTransform(child, objectName);
            if (result != null) return result;
        }
        return null;
    }

    private void ShowDetailModal(AnnouncementItemFromServer item)
    {
        if (item == null || item.is_deleted || detailModalPanel == null) return;

        bool isEdited = IsAnnouncementEdited(item);
        string mosqueNameStr = (item.mosque != null && !string.IsNullOrEmpty(item.mosque.name)) ? item.mosque.name : "جامع العباده";

        Transform infoTitle = DorTransform(detailModalPanel.transform, "AnnouncementInfoTitle");
        if (infoTitle != null) infoTitle.gameObject.SetActive(false);

        Transform imamTitle = DorTransform(detailModalPanel.transform, "ImamInfoTitle");
        if (imamTitle != null) imamTitle.gameObject.SetActive(false);

        if (modalMosqueNameText != null)
        {
            SetTextFont(modalMosqueNameText);
            modalMosqueNameText.text = ArabicSupport.Fix(mosqueNameStr, false, false);
        }

        if (modalTitleText != null)
        {
            SetTextFont(modalTitleText);
            modalTitleText.text = ArabicSupport.Fix(item.title, false, false);
        }

        if (modalDateText != null)
        {
            SetTextFont(modalDateText);
            string fixedModalDateStr = ArabicSupport.Fix(FormatDateDisplay(item.publish_date));
            if (isEdited)
            {
                string fixedBadgeStr = ArabicSupport.Fix("(تم التعديل)", false, false);
                modalDateText.text = $"<size=70%>{fixedBadgeStr}</size> {fixedModalDateStr}";
            }
            else
            {
                modalDateText.text = fixedModalDateStr;
            }
        }

        if (modalContentText != null)
        {
            SetTextFont(modalContentText);
            modalContentText.text = ArabicSupport.Fix(item.content, false, false);
        }

        if (modalLocationButton != null)
        {
            modalLocationButton.onClick.RemoveAllListeners();

            string customMapUrl = item.mosque != null ? item.mosque.google_map_url : "";
            double lat = item.mosque != null ? item.mosque.latitude : 0;
            double lon = item.mosque != null ? item.mosque.longitude : 0;

            if (!string.IsNullOrEmpty(customMapUrl))
            {
                modalLocationButton.gameObject.SetActive(true);
                modalLocationButton.onClick.AddListener(() =>
                {
                    Application.OpenURL(customMapUrl);
                });
            }
            else if (lat != 0 && lon != 0)
            {
                modalLocationButton.gameObject.SetActive(true);
                modalLocationButton.onClick.AddListener(() =>
                {
                    string latStr = lat.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string lngStr = lon.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string mapsUrl = $"https://www.google.com/maps/search/?api=1&query={latStr},{lngStr}";
                    Application.OpenURL(mapsUrl);
                });
            }
            else
            {
                modalLocationButton.gameObject.SetActive(false);
            }
        }

        detailModalPanel.SetActive(true);

        if (bottomNavigation != null)
            bottomNavigation.HideFooter();
    }

    public void CloseDetailModal()
    {
        if (detailModalPanel != null)
        {
            detailModalPanel.SetActive(false);
        }

        if (bottomNavigation != null)
        {
            bottomNavigation.ShowFooter();
        }
    }

    private DateTime ParseDateOrDefault(string dateString)
    {
        if (DateTime.TryParse(dateString, out DateTime parsedDate))
        {
            return parsedDate;
        }
        return DateTime.MinValue;
    }

    private string FormatDateDisplay(string rawDate)
    {
        if (DateTime.TryParse(rawDate, out DateTime parsedDate))
        {
            string dateAndTime = parsedDate.ToString(
                "yyyy/MM/dd - hh:mm",
                System.Globalization.CultureInfo.InvariantCulture
            );

            string arabicDigits = "٠١٢٣٤٥٦٧٨٩";

            for (int i = 0; i < 10; i++)
            {
                dateAndTime = dateAndTime.Replace(
                    (char)('0' + i), arabicDigits[i]
                );
            }

            return dateAndTime + (parsedDate.Hour < 12 ? " ص" : " م");
        }

        return rawDate;
    }

    public void PrepareAnnouncementsForMosque(long mosqueId)
    {
        selectedMosqueId = mosqueId;
        loadSingleMosqueOnly = true;
    }
}


