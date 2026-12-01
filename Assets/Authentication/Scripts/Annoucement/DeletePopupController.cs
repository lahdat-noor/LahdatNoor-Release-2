using UnityEngine;
using UnityEngine.UI;

public class DeletePopupController : MonoBehaviour
{
    [Header("Buttons inside Popup")]
    public Button confirmDeleteButton;
    public Button cancelDeleteButton;

    private AnnouncementCard currentTargetCard;

    private void Awake()
    {
        if (confirmDeleteButton == null || cancelDeleteButton == null)
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                string btnName = btn.gameObject.name.ToLower();
                if (btnName.Contains("confirm") || btnName.Contains("remove"))
                {
                    confirmDeleteButton = btn;
                }
                else if (btnName.Contains("cancel"))
                {
                    cancelDeleteButton = btn;
                }
            }
        }

        if (confirmDeleteButton != null)
        {
            confirmDeleteButton.onClick.RemoveAllListeners();
            confirmDeleteButton.onClick.AddListener(OnConfirmPressed);
        }

        if (cancelDeleteButton != null)
        {
            cancelDeleteButton.onClick.RemoveAllListeners();
            cancelDeleteButton.onClick.AddListener(HidePopup);
        }
    }

    public void ShowPopupForCard(AnnouncementCard card)
    {
        currentTargetCard = card;
        gameObject.SetActive(true);
    }

    public void HidePopup()
    {
        gameObject.SetActive(false);
        currentTargetCard = null;
    }

    private void OnConfirmPressed()
    {
        if (currentTargetCard != null)
        {
            AnnouncementCard cardToDelete = currentTargetCard;
            HidePopup();
            cardToDelete.ExecuteActualDelete();

            AnnouncementDetailsView detailsView = FindObjectOfType<AnnouncementDetailsView>(true);
            if (detailsView != null && detailsView.gameObject.activeInHierarchy)
            {
                detailsView.GoBackToRequests();
            }
        }
        else
        {
            HidePopup();
        }
    }
}