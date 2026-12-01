using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class ProfileNavigationState
{
    // إذا كانت true، نفتح البروفايل مباشرة بعد تحميل مشهد المصلي
    public static bool OpenProfileAfterLoad = false;
}



/// <summary>
/// Restores Home navigation and resets only its explicitly bound, currently owned EventSystem.
/// </summary>
public class ProfileAutoOpenController : MonoBehaviour
{
    public ProfileManager profileManager;
    public SimpleBottomNavigation bottomNavigation;
    [SerializeField] private EventSystem homeEventSystem;

    // A reset spans frames; never re-enable a parked XR system or an owner from an old scene.
    private bool OwnsHomeEventSystem()
    {
        return homeEventSystem != null && homeEventSystem.gameObject.scene == gameObject.scene &&
            homeEventSystem.gameObject.activeInHierarchy && AppBootstrapper.CurrentEventSystem == homeEventSystem;
    }

    private IEnumerator Start()
    {
        bool shouldOpenProfile = ProfileNavigationState.OpenProfileAfterLoad;

        // نصفر الحالة بعد ما نقرأها
        ProfileNavigationState.OpenProfileAfterLoad = false;

        // ننتظر حتى يجهز المشهد
        yield return null;
        yield return null;

        int footerTabToOpen = FooterNavigationState.TabToOpenAfterLoad;

        // نصفر القيمة عشان ما تفتح نفس الصفحة مرة ثانية لاحقًا
        FooterNavigationState.TabToOpenAfterLoad = -1;

        if (footerTabToOpen >= 0)
        {
            if (bottomNavigation != null)
            {
                Debug.Log("Opening footer tab: " + footerTabToOpen);
                bottomNavigation.SelectTab(footerTabToOpen);
            }
            else
            {
                Debug.LogError("BottomNavigation is not assigned in ProfileAutoOpenController");
            }
        }

        // نفتح البروفايل فقط إذا كان مطلوب
        if (shouldOpenProfile)
        {
            if (profileManager != null)
            {
                Debug.Log("AutoOpenManager: opening profile after scene load");
                profileManager.OpenProfilePanel();
            }
            else
            {
                Debug.LogError("AutoOpenManager: profileManager is null");
            }
        }

        // Reset Home's explicitly bound owner independently of SDK EventSystem ordering.
        EventSystem es = homeEventSystem;

        if (OwnsHomeEventSystem())
        {
            es.SetSelectedGameObject(null);

            XRUIInputModule xrInput = es.GetComponent<XRUIInputModule>();

            if (xrInput != null)
            {
                xrInput.enabled = false;
                yield return null;
                if (!OwnsHomeEventSystem() || xrInput == null) yield break;
                xrInput.enabled = true;

                Debug.Log("XR UI Input Module reset complete");
            }

            es.enabled = false;
            yield return null;
            if (!OwnsHomeEventSystem()) yield break;
            es.enabled = true;

            Debug.Log("EventSystem reset complete");
        }
    }
}
