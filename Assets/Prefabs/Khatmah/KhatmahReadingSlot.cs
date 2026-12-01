using System;

[Serializable]
public class KhatmahReadingSlot
{
    // Monthly schedule row. Night prayers here belong to the following night.
    public int day;

    public string prayerName;

    // Actual Gregorian date of the prayer.
    public DateTime gregorianDate;

    // True only for first-night Taraweeh,
    // performed on the evening before Ramadan day 1.
    public bool isPreRamadanNight;

    // Keep the original constructor for compatibility.
    public KhatmahReadingSlot(
        int day,
        string prayerName)
    {
        this.day = day;
        this.prayerName = prayerName;
        this.gregorianDate = DateTime.MinValue;
        this.isPreRamadanNight = false;
    }

    // Constructor for date-aware reading slots.
    public KhatmahReadingSlot(
        int day,
        string prayerName,
        DateTime gregorianDate,
        bool isPreRamadanNight)
    {
        this.day = day;
        this.prayerName = prayerName;
        this.gregorianDate = gregorianDate.Date;
        this.isPreRamadanNight = isPreRamadanNight;
    }
}
