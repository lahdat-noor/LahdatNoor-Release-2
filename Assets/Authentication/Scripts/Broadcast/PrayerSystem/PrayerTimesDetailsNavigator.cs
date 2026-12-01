using UnityEngine;

public class PrayerTimesDetailsNavigator : MonoBehaviour
{
    [Header("Pages")]
    public GameObject homePanel;
    public GameObject prayerTimesDetailsPanel;

    public void OpenPrayerTimesDetails()
    {
        if (homePanel != null)
            homePanel.SetActive(false);

        if (prayerTimesDetailsPanel != null)
            prayerTimesDetailsPanel.SetActive(true);
    }

    public void ClosePrayerTimesDetails()
    {
        if (prayerTimesDetailsPanel != null)
            prayerTimesDetailsPanel.SetActive(false);

        if (homePanel != null)
            homePanel.SetActive(true);
    }
}