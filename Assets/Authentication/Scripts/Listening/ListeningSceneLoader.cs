
using UnityEngine;
using UnityEngine.SceneManagement;
using RTLTMPro;

public class ListeningSceneLoader : MonoBehaviour
{
    [Header("Warning UI")]
    public GameObject warningPopup;
    public RTLTextMeshPro warningText;

    public void OpenListening()
    {
        if (!HardwareChecker.IsGlassesConnected())
        {
            if (warningText != null)
                warningText.text = "عذراً، يرجى ربط نظارة XREAL للمتابعة";

            if (warningPopup != null)
                warningPopup.SetActive(true);

            return;
        }

        WorshipperEntryMode.SetListeningMode();

        SceneManager.LoadScene("WorshipperARScene");
    }
}
