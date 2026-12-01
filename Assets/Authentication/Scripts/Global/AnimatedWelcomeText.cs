using System.Collections;
using RTLTMPro;
using UnityEngine;

public class AnimatedWelcomeText : MonoBehaviour
{
    [Header("UI")]
    public RTLTextMeshPro welcomeText;

    [Header("Animation")]
    public float dotsSpeed = 0.45f;

    private string userName;
    private Coroutine dotsCoroutine;

    private void OnEnable()
    {
        // قراءة اسم المستخدم المسجل دخوله
        userName = PlayerPrefs.GetString("full_name", "").Trim();

        // اسم احتياطي إذا لم يكن محفوظًا
        if (string.IsNullOrWhiteSpace(userName))
        {
            userName = "بك";
        }

        if (dotsCoroutine != null)
            StopCoroutine(dotsCoroutine);

        dotsCoroutine = StartCoroutine(AnimateDots());
    }

    private void OnDisable()
    {
        if (dotsCoroutine != null)
        {
            StopCoroutine(dotsCoroutine);
            dotsCoroutine = null;
        }
    }

    private IEnumerator AnimateDots()
    {
        string[] dots = { "", ".", "..", "..." };
        int index = 0;

        while (true)
        {
            if (welcomeText != null)
            {
                welcomeText.text =
     "أهلًا " + userName + dots[index];

                welcomeText.ForceFix = true;
            }

            index = (index + 1) % dots.Length;

            yield return new WaitForSecondsRealtime(dotsSpeed);
        }
    }

    public void SetUserName(string newUserName)
    {
        if (!string.IsNullOrWhiteSpace(newUserName))
        {
            userName = newUserName.Trim();
        }
    }
}