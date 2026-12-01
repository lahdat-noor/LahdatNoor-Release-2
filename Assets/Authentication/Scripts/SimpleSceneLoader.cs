using RTLTMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SimpleSceneLoader : MonoBehaviour
{
    [Header("UI Configuration")]
    public GameObject warningPopup;
    public RTLTextMeshPro warningText;

    // يفتح مشهد إعدادات النظارة مباشرة
    public void OpenSetupGlasses()
    {
        if (!HardwareChecker.IsGlassesConnected())
        {
            ShowWarning("عذراً، يرجى ربط نظارة XREAL للمتابعة");
            return;
        }
        Debug.Log("Opening scene: Setup glasses");
        SceneManager.LoadScene("Setup glasses");
    }

    private void ShowWarning(string message)
    {
        if (warningText != null)
            warningText.text = message;

        if (warningPopup != null)
            warningPopup.SetActive(true);
    }
}