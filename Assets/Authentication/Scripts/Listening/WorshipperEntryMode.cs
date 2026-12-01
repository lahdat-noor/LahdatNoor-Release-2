
public static class WorshipperEntryMode
{
    public enum Mode
    {
        Prayer,
        Listening
    }

    // الافتراضي Prayer حتى يظل فلو الانضمام الحالي كما هو.
    public static Mode CurrentMode { get; private set; } = Mode.Prayer;

    public static void SetPrayerMode()
    {
        CurrentMode = Mode.Prayer;
    }

    public static void SetListeningMode()
    {
        CurrentMode = Mode.Listening;
    }

    public static bool IsListeningMode =>
        CurrentMode == Mode.Listening;

    public static void Reset()
    {
        CurrentMode = Mode.Prayer;
    }
}
