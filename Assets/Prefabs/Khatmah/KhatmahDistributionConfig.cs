
using System;
using System.Collections.Generic;

[Serializable]
public class KhatmahDistributionConfig
{
    public int khatmahNumber = 1;

    // Ramadan schedule days
    public int startDay = 1;
    public int endDay = 29;

    // Starting Quran position
    public int startSurahNumber = 2;
    public string startSurahName = "«·»ﬁ—…";
    public int startAyahNumber = 1;

    // Selected prayers
    public List<string> selectedPrayers =
        new List<string>();

    public bool includeFirstTaraweeh;
    public bool allowNight30;

    // Light Fard Reading
    public bool lightFardReadingEnabled = false;

    // Pages per Fard prayer (both eligible rakahs)
    // Only used when light reading is enabled
    public int lightFardPages = 2;
}
