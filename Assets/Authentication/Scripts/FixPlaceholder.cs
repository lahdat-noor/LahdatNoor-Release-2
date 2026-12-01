using TMPro;
using UnityEngine;

public class FixPlaceholder : MonoBehaviour
{
    public TMP_InputField inputField;
    public GameObject placeholder;

    void Update()
    {
        if (inputField.text.Length > 0)
        {
            placeholder.SetActive(false);
        }
        else
        {
            placeholder.SetActive(true);
        }
    }
}