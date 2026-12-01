using System.Collections;
using UnityEngine;

public class ImamHomeNavigationUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject homeContentPanel;
    [SerializeField] private GameObject imamSchedulePanel;

    public void OpenImamSchedule()
    {
        StartCoroutine(OpenImamScheduleRoutine());
    }

    private IEnumerator OpenImamScheduleRoutine()
    {
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading(
                "Ã«—Ì  Õ„Ì· «·ÃœÊ·..."
            );
        }

        // Give Unity a frame to display the loading panel.
        yield return null;

        if (homeContentPanel != null)
        {
            homeContentPanel.SetActive(false);
        }

        if (imamSchedulePanel != null)
        {
            imamSchedulePanel.SetActive(true);
        }

        // Allow the Schedule panel to run OnEnable
        // and update its UI.
        yield return null;

        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }
    }
}