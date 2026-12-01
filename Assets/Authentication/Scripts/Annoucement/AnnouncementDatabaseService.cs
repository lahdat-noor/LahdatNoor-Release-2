using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class AnnouncementDatabaseService : MonoBehaviour
{
    [Header("Supabase Config")]
    [SerializeField] private SupabaseConfig config;

    [Header("UI List Settings")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private AnnouncementCard cardTemplate;

    [Header("Filter & Sort Manager")]
    [SerializeField] private AnnouncementFilterTabs filterTabs;

    private List<AnnouncementCard> generatedCards = new List<AnnouncementCard>();

    private void Start()
    {
        ClearAllHierarchyCards();
        LoadAnnouncementsFromDatabase();
    }

    public void LoadAnnouncementsFromDatabase()
    {
        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(FetchAnnouncementsRoutine());
        }
    }

    private void OnEnable()
    {
        ClearAllHierarchyCards();
        LoadAnnouncementsFromDatabase();
    }

    private IEnumerator FetchAnnouncementsRoutine()
    {
        // 💡 1. إظهار شاشة التحميل أثناء جلب الإعلانات من السيرفر
        GlobalUIManager.Instance?.ShowLoading("جاري تحميل الإعلانات...");

        if (config == null) config = GetComponent<SupabaseConfig>();

        string accessToken = PlayerPrefs.GetString("access_token", "");
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError("AnnouncementDatabaseService: No saved access token found!");
            GlobalUIManager.Instance?.HideLoading();
            yield break;
        }

        string currentImamId = PlayerPrefs.GetString("user_id", "");

        string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/announcement" +
                "?imam_id=eq." + currentImamId +
                "&is_deleted=eq.false" +
                "&select=announcement_id,title,content,creation_date,is_scheduled,publish_date,is_edited,imam_id,mosque_id";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + accessToken);
            request.SetRequestHeader("Accept", "application/json");

            yield return request.SendWebRequest();

            ClearOldCards();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Failed to load announcements: " + request.error);
                if (filterTabs != null) filterTabs.SortAndRefreshCards();

                // 💡 إخفاء التحميل عند الخطأ
                GlobalUIManager.Instance?.HideLoading();
                yield break;
            }

            string json = request.downloadHandler.text;

            if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]")
            {
                Debug.Log("No announcements found in database.");
                if (filterTabs != null) filterTabs.SortAndRefreshCards();

                // 💡 إخفاء التحميل إذا لم توجد إعلانات
                GlobalUIManager.Instance?.HideLoading();
                yield break;
            }

            AnnouncementRecordFromServer[] records = JsonHelper.FromJson<AnnouncementRecordFromServer>(json);

            if (records == null || records.Length == 0)
            {
                if (filterTabs != null) filterTabs.SortAndRefreshCards();

                // 💡 إخفاء التحميل
                GlobalUIManager.Instance?.HideLoading();
                yield break;
            }

            foreach (var record in records)
            {
                if (record == null) continue;

                AnnouncementCard newCard = Instantiate(cardTemplate, contentParent);
                newCard.gameObject.name = "AnnouncementCard_" + record.announcement_id;

                DateTime creationTime = DateTime.MinValue;
                DateTime.TryParse(record.creation_date, out creationTime);

                newCard.SetupCardFromDB(
                    record.announcement_id.ToString(),
                    record.title,
                    record.content,
                    creationTime,
                    record.is_scheduled,
                    record.publish_date,
                    record.is_edited
                );

                newCard.gameObject.SetActive(true);
                generatedCards.Add(newCard);
            }

            if (filterTabs != null)
            {
                filterTabs.SortAndRefreshCards();
            }
            Canvas.ForceUpdateCanvases();
            if (contentParent != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentParent.GetComponent<RectTransform>());
            }
            // 💡 2. إخفاء التحميل بعد نجاح جلب وعرض الإعلانات
            GlobalUIManager.Instance?.HideLoading();
        }
    }

    private void ClearOldCards()
    {
        foreach (var card in generatedCards)
        {
            if (card != null) Destroy(card.gameObject);
        }
        generatedCards.Clear();
    }

    private void ClearAllHierarchyCards()
    {
        if (contentParent == null) return;

        foreach (Transform child in contentParent)
        {
            if (child.gameObject == cardTemplate.gameObject)
            {
                child.gameObject.SetActive(false);
                continue;
            }

            Destroy(child.gameObject);
        }
    }
}

[System.Serializable]
public class AnnouncementRecordFromServer
{
    public long announcement_id;
    public string title;
    public string content;
    public string creation_date;
    public bool is_scheduled;
    public string publish_date;
    public bool is_edited;
    public string imam_id;
    public long mosque_id;
}