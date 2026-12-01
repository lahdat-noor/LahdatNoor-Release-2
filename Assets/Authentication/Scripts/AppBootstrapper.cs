using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Binds worshipper scenes to one persistent rig before SDK consumers initialize.
/// Unconfigured instances retain the legacy delayed activation path.
/// </summary>
[DefaultExecutionOrder(-32000)]
public class AppBootstrapper : MonoBehaviour
{
    public enum SceneRole { Legacy, Home, BroadcastAR, Setup }
    [SerializeField] private SceneRole sceneRole;
    [Header("Scene-owned references")]
    [SerializeField] private AudioListener homeListener;
    [SerializeField] private EventSystem homeEventSystem;
    [SerializeField] private Canvas glassesCanvas;
    [Header("Inactive XREAL candidate")]
    public GameObject xrealSdkManager;
    [SerializeField] private Camera xrCamera;
    [SerializeField] private EventSystem xrEventSystem;
    [SerializeField] private XRInteractionManager xrInteractionManager;
    [SerializeField] private Behaviour xrSessionManager;
    [SerializeField] private Behaviour xrNotificationListener;
    [SerializeField] private bool enableSessionManager;
    [SerializeField] private bool enableNotificationListener;
    [Header("Legacy activation only")]
    public GameObject loadingPanel;
    public float initializationDelay = 1.0f;

    private sealed class Rig
    {
        public GameObject Root;
        public Camera Camera;
        public AudioListener Listener;
        public EventSystem EventSystem;
        public XRInteractionManager InteractionManager;
        public Behaviour SessionManager, NotificationListener;
        public BaseInputModule[] Modules;
        public bool[] ModuleStates;
    }
    private static Rig canonical;
    public static EventSystem CurrentEventSystem { get; private set; }
    private AudioListener listenerOwner;
    private EventSystem eventOwner;
    private BaseInputModule[] ownerModules;
    private bool[] ownerModuleStates;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOwnership()
    {
        canonical = null;
        CurrentEventSystem = null;
    }

    private void Awake()
    {
        if (sceneRole == SceneRole.Legacy) return;
        string expected = sceneRole == SceneRole.Home ? "WorshipperHomeScene" :
            sceneRole == SceneRole.BroadcastAR ? "WorshipperARScene" : "Setup glasses";
        if (gameObject.scene.name != expected) { Fail("Scene role does not match its scene."); return; }
        if (sceneRole == SceneRole.Home)
        {
            if (homeListener == null || homeEventSystem == null ||
                homeListener.gameObject.scene != gameObject.scene || homeEventSystem.gameObject.scene != gameObject.scene)
            { Fail("Home listener/EventSystem bindings are missing or belong to another scene."); return; }
            listenerOwner = homeListener;
            eventOwner = homeEventSystem;
            CaptureModules(eventOwner, out ownerModules, out ownerModuleStates);
        }
        else
        {
            if (!PrepareRig()) return;
            listenerOwner = canonical.Listener;
            eventOwner = canonical.EventSystem;
            ownerModules = canonical.Modules;
            ownerModuleStates = canonical.ModuleStates;
            // Destination profiles must not depend on which XR scene was visited first.
            if (canonical.SessionManager != null) canonical.SessionManager.enabled = enableSessionManager;
            canonical.NotificationListener.enabled = enableNotificationListener;
            glassesCanvas.worldCamera = canonical.Camera;
        }
        if (!WorshipperAudioListenerOwnership.Apply(listenerOwner)) return;
        ApplyEventOwnership();
        if (sceneRole != SceneRole.Home && !canonical.Root.activeSelf) canonical.Root.SetActive(true);
        initialized = true;
    }

    /// <summary>
    /// Adopts only an inactive, explicitly bound candidate. Re-entry leaves replacement candidates
    /// inactive so the SDK's cached camera and existing interaction registrations remain valid.
    /// </summary>
    private bool PrepareRig()
    {
        if (xrealSdkManager == null || xrealSdkManager.activeSelf || glassesCanvas == null)
            return Fail("XR candidate must be bound and inactive; the glasses canvas must be bound.");
        if (canonical != null)
        {
            if (canonical.Root == null || canonical.Camera == null || canonical.Listener == null ||
                canonical.EventSystem == null || canonical.InteractionManager == null ||
                canonical.NotificationListener == null || !canonical.Root.activeInHierarchy)
                return Fail("Canonical rig was lost or changed. Refusing to initialize a replacement.");
            return true;
        }
        if (xrealSdkManager.transform.parent != null || xrCamera == null || xrEventSystem == null ||
            xrInteractionManager == null || xrNotificationListener == null)
            return Fail("Incomplete XR candidate bindings or candidate is not a root.");
#if (UNITY_ANDROID || UNITY_IOS) && ENABLE_INPUT_SYSTEM
        if (xrSessionManager == null) return Fail("XREAL session manager binding is missing.");
#endif
        foreach (Component component in new Component[] {
            xrCamera, xrEventSystem, xrInteractionManager, xrNotificationListener, xrSessionManager })
            if (component != null && !component.transform.IsChildOf(xrealSdkManager.transform))
                return Fail("XR component binding points outside its candidate root.");
        XROrigin origin = xrealSdkManager.GetComponentInChildren<XROrigin>(true);
        AudioListener listener = xrCamera.GetComponent<AudioListener>();
        if (origin == null || origin.Camera != xrCamera || listener == null)
            return Fail("Candidate XR Origin/camera/listener bindings do not agree.");
        // Do not replace an unknown hardware owner or let SDK camera discovery choose between rigs.
        if (FindObjectsByType<XROrigin>(FindObjectsSortMode.None).Length != 0)
            return Fail("An unowned active XR Origin already exists. Restart this application run.");
        canonical = new Rig {
            Root = xrealSdkManager, Camera = xrCamera, Listener = listener,
            EventSystem = xrEventSystem, InteractionManager = xrInteractionManager,
            SessionManager = xrSessionManager, NotificationListener = xrNotificationListener
        };
        CaptureModules(canonical.EventSystem, out canonical.Modules, out canonical.ModuleStates);
        // Bind while inactive: interactor Awake/OnEnable must not auto-create another manager.
        foreach (XRBaseInteractor interactor in canonical.Root.GetComponentsInChildren<XRBaseInteractor>(true))
            if (interactor.interactionManager == null) interactor.interactionManager = xrInteractionManager;
        foreach (XRBaseInteractable interactable in canonical.Root.GetComponentsInChildren<XRBaseInteractable>(true))
            if (interactable.interactionManager == null) interactable.interactionManager = xrInteractionManager;
        DontDestroyOnLoad(canonical.Root);
        return true;
    }

    private static void CaptureModules(EventSystem owner, out BaseInputModule[] modules, out bool[] states)
    {
        modules = owner.GetComponents<BaseInputModule>();
        states = new bool[modules.Length];
        for (int i = 0; i < modules.Length; i++) states[i] = modules[i].enabled;
    }

    private void ApplyEventOwnership()
    {
        foreach (EventSystem other in FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (other == eventOwner) continue;
            foreach (BaseInputModule module in other.GetComponents<BaseInputModule>()) module.enabled = false;
            other.enabled = false;
        }
        // Restore original owner modules, including after Home has parked the persistent XR UI.
        for (int i = 0; i < ownerModules.Length; i++)
            if (ownerModules[i] != null) ownerModules[i].enabled = ownerModuleStates[i];
        eventOwner.enabled = true;
        CurrentEventSystem = eventOwner;
    }

    private void OnEnable()
    {
        if (sceneRole != SceneRole.Legacy) SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!initialized || scene != gameObject.scene) return;
        // Reassert after scene Awake/OnEnable callbacks, before normal Start/UI processing.
        WorshipperAudioListenerOwnership.Apply(listenerOwner);
        ApplyEventOwnership();
        // EventSystem registers itself in OnEnable. Assigning current in early Awake can fail
        // even when its serialized enabled flag is already true.
        if (eventOwner.isActiveAndEnabled) EventSystem.current = eventOwner;
        int listeners = WorshipperAudioListenerOwnership.CountActive();
        int systems = 0;
        foreach (EventSystem system in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            if (system.isActiveAndEnabled) systems++;
        if (listeners != 1 || systems != 1 || !listenerOwner.isActiveAndEnabled || !eventOwner.isActiveAndEnabled)
            Fail($"Ownership verification failed: listeners={listeners}, eventSystems={systems}.");
        LogTransition(scene, listeners, systems);
    }
    private bool Fail(string reason)
    {
        Debug.LogError($"[XrealLifecycle] scene={gameObject.scene.name}: {reason}", this);
        return false;
    }
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    private void LogTransition(Scene scene, int listeners, int systems)
    {
        Debug.Log($"[XrealLifecycle] scene={scene.name} rigId={(canonical?.Root != null ? canonical.Root.GetInstanceID() : 0)} " +
            $"cameraId={(canonical?.Camera != null ? canonical.Camera.GetInstanceID() : 0)} " +
            $"listeners={listeners} listenerId={listenerOwner.GetInstanceID()} " +
            $"eventSystems={systems} eventOwner={eventOwner.gameObject.scene.name}/{eventOwner.name} " +
            $"managerId={(canonical?.InteractionManager != null ? canonical.InteractionManager.GetInstanceID() : 0)}", this);
    }

    private void Start()
    {
        if (sceneRole != SceneRole.Legacy) return;
        // Preserve the optional hardware-delay path for existing unconfigured instances.
        if (xrealSdkManager != null) xrealSdkManager.SetActive(false);
        if (HardwareChecker.IsGlassesConnected())
        {
            if (loadingPanel != null) loadingPanel.SetActive(true);
            StartCoroutine(StartWithDelay());
        }
        else
        {
            if (loadingPanel != null) loadingPanel.SetActive(false);
            if (xrealSdkManager != null) xrealSdkManager.SetActive(true);
        }
    }
    private IEnumerator StartWithDelay()
    {
        yield return new WaitForSeconds(initializationDelay);
        if (xrealSdkManager != null) xrealSdkManager.SetActive(true);
        if (loadingPanel != null) loadingPanel.SetActive(false);
    }
}
