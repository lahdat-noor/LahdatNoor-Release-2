using UnityEngine;
using UnityEngine.UI;

public class TestMenuUI : MonoBehaviour
{
    [Header("Test Menu")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;

    private void Awake()
    {
        if (openButton != null)
            openButton.onClick.AddListener(Open);

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        Close();
    }

    public void Open()
    {
        if (popupRoot == null)
            return;

        popupRoot.SetActive(true);
        popupRoot.transform.SetAsLastSibling();
    }

    public void Close()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (openButton != null)
            openButton.onClick.RemoveListener(Open);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);
    }
}