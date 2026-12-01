using TMPro;
using UnityEngine;

public class ArabicLiveInput : MonoBehaviour
{
    public TMP_InputField inputField;
    public TMP_Text rawTextObject;
    public RTLTMPro.RTLTextMeshPro arabicPreview;

    private void Start()
    {
        if (inputField != null)
        {
            inputField.onValueChanged.AddListener(OnInputChanged);
            OnInputChanged(inputField.text);
        }
    }
    public void RefreshArabicPreview()
    {
        if (inputField != null)
        {
            OnInputChanged(inputField.text);
        }
    }

    private void OnInputChanged(string value)
    {
        if (arabicPreview != null)
        {
            arabicPreview.text = value;
        }

        if (rawTextObject != null)
        {
            Color c = rawTextObject.color;
            c.a = 0f;
            rawTextObject.color = c;
        }
    }
}