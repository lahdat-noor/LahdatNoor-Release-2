
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class KhatmahPopupManager : MonoBehaviour
{
    [Header("Khatmah Popups")]
    [SerializeField] private GameObject startPointPopup;
    [SerializeField] private GameObject tasleemCountPopup;

    [Header("Tasleem Popup - Texts")]
    [SerializeField] private RTLTMPro.RTLTextMeshPro tasleemTitleText;
    [SerializeField] private TMP_Text tasleemCountText;
    [SerializeField] private TMP_Text rakahCountText;

    [Header("Tasleem Popup - Buttons")]
    [SerializeField] private Button plusButton;
    [SerializeField] private Button minusButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private int currentTasleemCount = 5;

    private const int MinTasleems = 1;
    private const int MaxTasleems = 20;

    private Action<int> onTasleemConfirmed;
    private Action onTasleemCancelled;

    private void Awake()
    {
        if (plusButton != null)
            plusButton.onClick.AddListener(IncreaseTasleems);

        if (minusButton != null)
            minusButton.onClick.AddListener(DecreaseTasleems);

        if (confirmButton != null)
            confirmButton.onClick.AddListener(ConfirmTasleems);

        if (cancelButton != null)
            cancelButton.onClick.AddListener(CancelTasleems);

        if (tasleemCountPopup != null)
            tasleemCountPopup.SetActive(false);
    }

    public void OpenTasleemPopup(
        string prayerName,
        int initialCount,
        Action<int> onConfirm,
        Action onCancel)
    {
        if (prayerName != "Taraweeh" &&
            prayerName != "Qiyam")
        {
            Debug.LogWarning(
                "[Khatmah Popup] Invalid night prayer.");
            return;
        }

        // Prevent replacing an unfinished selection.
        if (tasleemCountPopup == null ||
            tasleemCountPopup.activeSelf)
            return;

        onTasleemConfirmed = onConfirm;
        onTasleemCancelled = onCancel;

        currentTasleemCount = Mathf.Clamp(
            initialCount,
            MinTasleems,
            MaxTasleems
        );

        if (tasleemTitleText != null)
        {
            tasleemTitleText.text =
                prayerName == "Taraweeh"
                    ? "ÊÓáíãÇÊ ÇáÊÑÇæíÍ"
                    : "ÊÓáíãÇÊ ÇáÞíÇã";
        }

        RefreshTasleemUI();
        tasleemCountPopup.SetActive(true);
    }

    private void IncreaseTasleems()
    {
        if (currentTasleemCount >= MaxTasleems)
            return;

        currentTasleemCount++;
        RefreshTasleemUI();
    }

    private void DecreaseTasleems()
    {
        if (currentTasleemCount <= MinTasleems)
            return;

        currentTasleemCount--;
        RefreshTasleemUI();
    }

    private void RefreshTasleemUI()
    {
        if (tasleemCountText != null)
            tasleemCountText.text =
                currentTasleemCount.ToString();

        if (rakahCountText != null)
            rakahCountText.text =
                (currentTasleemCount * 2) + " ÑßÚÇÊ";

        if (minusButton != null)
            minusButton.interactable =
                currentTasleemCount > MinTasleems;

        if (plusButton != null)
            plusButton.interactable =
                currentTasleemCount < MaxTasleems;
    }

    private void ConfirmTasleems()
    {
        Action<int> callback = onTasleemConfirmed;
        int confirmedCount = currentTasleemCount;

        CloseTasleemPopup();
        callback?.Invoke(confirmedCount);
    }

    private void CancelTasleems()
    {
        Action callback = onTasleemCancelled;

        CloseTasleemPopup();
        callback?.Invoke();
    }

    private void CloseTasleemPopup()
    {
        if (tasleemCountPopup != null)
            tasleemCountPopup.SetActive(false);

        onTasleemConfirmed = null;
        onTasleemCancelled = null;
    }
}
