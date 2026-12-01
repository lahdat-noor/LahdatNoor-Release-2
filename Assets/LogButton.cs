using TMPro;
using UnityEngine;

public class LogButton : MonoBehaviour
{
    public TMP_Text statusText;

    public void LogToggle(bool value)
    {
        Debug.Log("XREAL_COMM: 6DoF Toggle = " + value);

        if (statusText != null)
            statusText.text = "Pressed 6DoF: " + value;
    }
}