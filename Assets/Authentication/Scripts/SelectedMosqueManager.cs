using UnityEngine;

/// <summary>
/// Carries the user-selected mosque across existing scene entry paths. Static selection is
/// presentation/navigation context, never server authorization to publish or permission to rebind
/// an admitted packet stream.
/// </summary>
public static class SelectedMosqueManager
{
    public static string MosqueId { get; private set; } = "";
    public static string MosqueName { get; private set; } = "";

    /// <summary>
    /// Stores the selected identity/name for navigation and subsequent receiver setup. Server
    /// association checks and active-broadcast admission still validate their own identities.
    /// </summary>
    public static void SetSelectedMosque(string mosqueId, string mosqueName)
    {
        MosqueId = mosqueId;
        MosqueName = mosqueName;

        Debug.Log(
            $"[SelectedMosque] Selected mosque: {MosqueName} ({MosqueId})"
        );
    }

    /// <summary>
    /// Clears local selection at the existing lifecycle boundary. It does not independently stop a
    /// backend publisher or authorize a different broadcast.
    /// </summary>
    public static void ClearSelectedMosque()
    {
        MosqueId = "";
        MosqueName = "";

        Debug.Log("[SelectedMosque] Selected mosque cleared.");
    }
}