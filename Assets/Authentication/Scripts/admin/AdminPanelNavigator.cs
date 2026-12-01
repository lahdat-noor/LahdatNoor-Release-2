using UnityEngine;

public class AdminPanelNavigator : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject requestsPanel;
    [SerializeField] private GameObject requestDetailsPanel;
    [SerializeField] private GameObject supportedMosquesPanel;
    [SerializeField] private GameObject supportedMosqueDetailsPanel;

    [Header("Header")]
    [SerializeField] private GameObject logoutIcon;
    [SerializeField] private GameObject requestsHeaderGroup;
    [SerializeField] private GameObject requestDetailsHeaderGroup;
    [SerializeField] private GameObject supportedMosquesHeaderGroup;
    [SerializeField] private GameObject supportedMosqueDetailsHeaderGroup;

    [Header("Bottom Navigation")]
    [SerializeField] private GameObject bottomNavPanel;

    [Header("Data Services")]
    [SerializeField]
    private AdminMosqueRequestsService requestsService;

    private void Start()
    {
        ShowHomePanel();
    }

    public void ShowHomePanel()
    {
        homePanel.SetActive(true);
        requestsPanel.SetActive(false);
        requestDetailsPanel.SetActive(false);
        supportedMosquesPanel.SetActive(false);
        supportedMosqueDetailsPanel.SetActive(false);

        logoutIcon.SetActive(true);
        requestsHeaderGroup.SetActive(false);
        requestDetailsHeaderGroup.SetActive(false);
        supportedMosquesHeaderGroup.SetActive(false);
        supportedMosqueDetailsHeaderGroup.SetActive(false);

        bottomNavPanel.SetActive(false);
    }

    public void ShowRequestsPanel()
    {
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading(
                "جاري تحميل طلبات دعم المساجد..."
            );
        }
        homePanel.SetActive(false);
        requestsPanel.SetActive(true);
        requestDetailsPanel.SetActive(false);
        supportedMosquesPanel.SetActive(false);
        supportedMosqueDetailsPanel.SetActive(false);

        logoutIcon.SetActive(false);
        requestsHeaderGroup.SetActive(true);
        requestDetailsHeaderGroup.SetActive(false);
        supportedMosquesHeaderGroup.SetActive(false);
        supportedMosqueDetailsHeaderGroup.SetActive(false);

        bottomNavPanel.SetActive(false);

        if (requestsService != null)
        {
            requestsService.ReloadRequests();
        }
    }

    public void ShowRequestDetailsPanel()
    {
        Debug.Log("ShowRequestDetailsPanel clicked");

        homePanel.SetActive(false);
        requestsPanel.SetActive(false);
        requestDetailsPanel.SetActive(true);
        supportedMosquesPanel.SetActive(false);
        supportedMosqueDetailsPanel.SetActive(false);

        logoutIcon.SetActive(false);
        requestsHeaderGroup.SetActive(false);
        requestDetailsHeaderGroup.SetActive(true);
        supportedMosquesHeaderGroup.SetActive(false);
        supportedMosqueDetailsHeaderGroup.SetActive(false);

        bottomNavPanel.SetActive(true);
    }

    public void ShowSupportedMosquesPanel()
    {
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading(
                "جاري تحميل المساجد المدعومة..."
            );
        }
        homePanel.SetActive(false);
        requestsPanel.SetActive(false);
        requestDetailsPanel.SetActive(false);
        supportedMosquesPanel.SetActive(true);
        supportedMosqueDetailsPanel.SetActive(false);

        logoutIcon.SetActive(false);
        requestsHeaderGroup.SetActive(false);
        requestDetailsHeaderGroup.SetActive(false);
        supportedMosquesHeaderGroup.SetActive(true);
        supportedMosqueDetailsHeaderGroup.SetActive(false);

        bottomNavPanel.SetActive(false);
    }

    public void ShowSupportedMosqueDetailsPanel()
    {
        homePanel.SetActive(false);
        requestsPanel.SetActive(false);
        requestDetailsPanel.SetActive(false);
        supportedMosquesPanel.SetActive(false);
        supportedMosqueDetailsPanel.SetActive(true);

        logoutIcon.SetActive(false);
        requestsHeaderGroup.SetActive(false);
        requestDetailsHeaderGroup.SetActive(false);
        supportedMosquesHeaderGroup.SetActive(false);
        supportedMosqueDetailsHeaderGroup.SetActive(true);

        bottomNavPanel.SetActive(true);
    }
}