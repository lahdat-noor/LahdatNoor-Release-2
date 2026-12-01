[System.Serializable]
/// <summary>
/// Legacy Unity control/fallback DTO with its existing three serialized fields. Backend canonical
/// v2 packets carry richer ordering, identity and transcript metadata and are admitted separately
/// by WorshipperDisplayState; this class is not their complete contract.
/// </summary>
public class BroadcastPacket
{
    // نوع الأمر: "SHOW_QURAN", "SHOW_DHIKR", "CLEAR_SCREEN"
    public string action;

    // النص الذي سيُعرض (سواء قرآن أو تكبير)
    public string text;

    // حالة الصلاة الحالية (لأغراض التتبع فقط)
    public string currentState;
}