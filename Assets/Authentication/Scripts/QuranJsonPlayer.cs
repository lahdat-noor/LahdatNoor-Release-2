using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

[Serializable]
public class QuranMessage
{
    public string mode;
    public int surah;
    public string surah_name;
    public int ayah;
    public string text;
    public string decision;
    public string safety;
}

[Serializable]
public class QuranMessageList
{
    public List<QuranMessage> messages;
}

public class QuranJsonPlayer : MonoBehaviour
{
    public TextMeshProUGUI quranText;
    public float delaySeconds = 1.5f;

    void Start()
    {
        StartCoroutine(PlayQuranMessages());
    }

    IEnumerator PlayQuranMessages()
    {
        string path = Path.Combine(Application.streamingAssetsPath, "quran_display_messages.json");

        if (!File.Exists(path))
        {
            quranText.text = "JSON file not found";
            Debug.LogError("File not found: " + path);
            yield break;
        }

        string json = File.ReadAllText(path);

        // Unity JsonUtility cannot read a JSON array directly,
        // so we wrap it inside an object.
        string wrappedJson = "{\"messages\":" + json + "}";

        QuranMessageList data = JsonUtility.FromJson<QuranMessageList>(wrappedJson);

        if (data == null || data.messages == null || data.messages.Count == 0)
        {
            quranText.text = "No messages found";
            Debug.LogError("No messages found in JSON");
            yield break;
        }

        foreach (QuranMessage msg in data.messages)
        {
            string fixedArabicText = ArabicSupport.Fix(msg.text, true, true);

            quranText.text = fixedArabicText;

            Debug.Log("DISPLAY: " + msg.text);

            yield return new WaitForSeconds(delaySeconds);
        }
    }
}