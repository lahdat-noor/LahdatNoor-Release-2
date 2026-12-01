using UnityEngine;
using System.Data;
using Mono.Data.Sqlite;
using System.IO;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
public class DatabaseManager : MonoBehaviour
{
    private string dbConnection;
    private bool isReady = false;

    public bool IsReady
    {
        get { return isReady; }
    }
    void Start()
    {
        // تشغيل عملية تهيئة ونسخ قاعدة البيانات في الخلفية
        StartCoroutine(InitDatabase());
    }

    private IEnumerator InitDatabase()
    {
        string dbName = "quran.db";
        // المسار الدائم الذي يمكن لـ SQLite القراءة منه في الجوال
        string filepath = Path.Combine(Application.persistentDataPath, dbName);

        // إذا كان الملف غير موجود (أول تشغيل للتطبيق)، نقوم بنسخه
        if (!File.Exists(filepath))
        {
            Debug.Log("Database not found in persistent data. Copying from StreamingAssets...");
            string streamingPath = Path.Combine(Application.streamingAssetsPath, dbName);

#if UNITY_ANDROID && !UNITY_EDITOR
            // في الأندرويد، المسار يكون داخل ملف APK ويحتاج UnityWebRequest لقراءته
            using (UnityWebRequest www = UnityWebRequest.Get(streamingPath))
            {
                yield return www.SendWebRequest();

                if (www.result == UnityWebRequest.Result.Success)
                {
                    File.WriteAllBytes(filepath, www.downloadHandler.data);
                    Debug.Log("Database copied successfully to: " + filepath);
                }
                else
                {
                    Debug.LogError("Error copying database: " + www.error);
                }
            }
#else
            // في الويندوز، ننسخ الملف مباشرة
            File.Copy(streamingPath, filepath);
            Debug.Log("Database copied successfully to: " + filepath);
            yield return null;
#endif
        }
        else
        {
            Debug.Log("Database already exists at: " + filepath);
        }

        // ربط قاعدة البيانات بالمسار الجديد الدائم

        dbConnection = "URI=file:" + filepath;
        isReady = true;

        Debug.Log("DatabaseManager is ready.");

        QuranSearchIndex quranIndex = GetComponent<QuranSearchIndex>();

        if (quranIndex != null)
        {
            quranIndex.InitializeAfterDatabaseReady();
        }
        else
        {
            Debug.LogWarning("QuranSearchIndex not found on the same GameObject.");
        }






    }

    public string GetAyahText(int surahNumber, int ayahNumber)
    {
        // حماية في حال تم طلب آية قبل انتهاء النسخ (رغم أنه سريع جداً)
        if (!isReady)
        {
            Debug.LogWarning("Database is not ready yet!");
            return "";
        }

        string resultAyah = "";

        using (IDbConnection dbcon = new SqliteConnection(dbConnection))
        {
            dbcon.Open();

            using (IDbCommand dbcmd = dbcon.CreateCommand())
            {
                string sqlQuery = $"SELECT aya_text_tashkil FROM quran WHERE sora = {surahNumber} AND aya_no = {ayahNumber}";
                dbcmd.CommandText = sqlQuery;

                using (IDataReader reader = dbcmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        resultAyah = reader.GetString(0);
                    }
                }
            }

            dbcon.Close();
        }

        return resultAyah;
    }
    //mmm
    public int GetAyahCount(int surahNumber)
    {
        if (!isReady)
        {

            Debug.LogWarning("Database is not ready yet!");
            return 0;
        }

        int count = 0;

        using (IDbConnection dbcon = new SqliteConnection(dbConnection))
        {
            dbcon.Open();

            using (IDbCommand dbcmd = dbcon.CreateCommand())
            {
                string sqlQuery = $"SELECT COUNT(*) FROM quran WHERE sora = {surahNumber}";
                dbcmd.CommandText = sqlQuery;

                object result = dbcmd.ExecuteScalar();

                if (result != null)
                    count = System.Convert.ToInt32(result);
            }

            dbcon.Close();
        }

        return count;
    }

    public string GetAyahTextIfExists(int surahNumber, int ayahNumber)
    {
        string ayah = GetAyahText(surahNumber, ayahNumber);

        if (string.IsNullOrWhiteSpace(ayah))
            return "";

        return ayah;
    }
    [System.Serializable]
    public class QuranSurahRecord
    {
        public int surahNumber;
        public string surahNameArabic;
    }
    public class QuranAyahRecord
    {
        public int surah;
        public int ayah;
        public string plainText;
        public string displayText;
        public int page;
    }
    public List<QuranAyahRecord> GetAllAyahs()
    {
        List<QuranAyahRecord> ayahs = new List<QuranAyahRecord>();

        if (!isReady)
        {
            Debug.LogWarning("Database is not ready yet!");
            return ayahs;
        }

        using (IDbConnection dbcon = new SqliteConnection(dbConnection))
        {
            dbcon.Open();

            using (IDbCommand dbcmd = dbcon.CreateCommand())
            {
                string sqlQuery = "SELECT sora, aya_no, aya_text, aya_text_tashkil, page FROM quran ORDER BY sora, aya_no";
                dbcmd.CommandText = sqlQuery;

                using (IDataReader reader = dbcmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        QuranAyahRecord record = new QuranAyahRecord();

                        record.surah = System.Convert.ToInt32(reader["sora"]);
                        record.ayah = System.Convert.ToInt32(reader["aya_no"]);
                        record.plainText = reader["aya_text"].ToString();
                        record.displayText = reader["aya_text_tashkil"].ToString();
                        record.page = System.Convert.ToInt32(reader["page"]);

                        ayahs.Add(record);
                    }
                }
            }

            dbcon.Close();
        }

        Debug.Log("Loaded Quran ayahs into memory: " + ayahs.Count);
        return ayahs;
    }

    [ContextMenu("Debug Quran Ayah Numbering")]
    public void DebugQuranAyahNumbering()
    {
        // This debug method is used only to inspect how the local Quran
        // database numbers the first verses of Al-Fatiha and Al-Baqarah.
        // It does not modify or save anything.

        if (!isReady)
        {
            Debug.LogWarning(
                "Database is not ready yet. Enter Play Mode and try again."
            );

            return;
        }

        Debug.Log("===== AL-FATIHA DATABASE CHECK =====");

        int fatihaCount = GetAyahCount(1);

        for (int ayah = 1; ayah <= Mathf.Min(fatihaCount, 10); ayah++)
        {
            string text = GetAyahTextIfExists(1, ayah);

            Debug.Log(
                $"Surah 1 - DB Ayah {ayah}: {text}"
            );
        }

        Debug.Log("===== AL-BAQARAH DATABASE CHECK =====");

        int baqarahCount = GetAyahCount(2);

        for (int ayah = 1; ayah <= Mathf.Min(baqarahCount, 5); ayah++)
        {
            string text = GetAyahTextIfExists(2, ayah);

            Debug.Log(
                $"Surah 2 - DB Ayah {ayah}: {text}"
            );
        }
    }
    [ContextMenu("Debug Quran Database Schema")]
    public void DebugQuranDatabaseSchema()
    {
        // This debug method prints all tables in quran.db
        // and the columns inside each table.
        // It does not modify the database.

        if (!isReady)
        {
            Debug.LogWarning(
                "Database is not ready yet. Enter Play Mode and try again."
            );

            return;
        }

        using (IDbConnection dbcon = new SqliteConnection(dbConnection))
        {
            dbcon.Open();

            // First, get all table names in the SQLite database.
            using (IDbCommand tableCommand = dbcon.CreateCommand())
            {
                tableCommand.CommandText =
                    "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name;";

                using (IDataReader tableReader = tableCommand.ExecuteReader())
                {
                    List<string> tableNames = new List<string>();

                    while (tableReader.Read())
                    {
                        tableNames.Add(tableReader["name"].ToString());
                    }

                    Debug.Log("===== QURAN DATABASE TABLES =====");

                    foreach (string tableName in tableNames)
                    {
                        Debug.Log("TABLE: " + tableName);

                        // Read the columns of this table.
                        using (IDbCommand columnCommand = dbcon.CreateCommand())
                        {
                            columnCommand.CommandText =
                                $"PRAGMA table_info({tableName});";

                            using (IDataReader columnReader =
                                   columnCommand.ExecuteReader())
                            {
                                while (columnReader.Read())
                                {
                                    string columnName =
                                        columnReader["name"].ToString();

                                    string columnType =
                                        columnReader["type"].ToString();

                                    Debug.Log(
                                        $"  COLUMN: {columnName} | TYPE: {columnType}"
                                    );
                                }
                            }
                        }
                    }
                }
            }

            dbcon.Close();
        }
    }
    public List<QuranSurahRecord> GetAllSurahs()
    {
        List<QuranSurahRecord> surahs = new List<QuranSurahRecord>();

        if (!isReady)
        {
            Debug.LogWarning("Quran database is not ready yet.");
            return surahs;
        }

        using (IDbConnection dbcon = new SqliteConnection(dbConnection))
        {
            dbcon.Open();

            using (IDbCommand command = dbcon.CreateCommand())
            {
                // Get each Surah only once from the Quran database.
                command.CommandText =
                    "SELECT DISTINCT sora, sora_name_ar " +
                    "FROM quran " +
                    "ORDER BY sora;";

                using (IDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        QuranSurahRecord surah = new QuranSurahRecord
                        {
                            surahNumber = System.Convert.ToInt32(reader["sora"]),
                            surahNameArabic = reader["sora_name_ar"].ToString()
                        };

                        surahs.Add(surah);
                    }
                }
            }

            dbcon.Close();
        }

        return surahs;
    }
    public List<QuranAyahRecord> GetAyahsForSurah(int surahNumber)
    {
        List<QuranAyahRecord> ayahs = new List<QuranAyahRecord>();

        if (!isReady)
        {
            Debug.LogWarning("Quran database is not ready yet.");
            return ayahs;
        }

        using (IDbConnection dbcon = new SqliteConnection(dbConnection))
        {
            dbcon.Open();

            using (IDbCommand command = dbcon.CreateCommand())
            {
                // Get all Ayahs for one Surah in the correct order.
                command.CommandText =
                    "SELECT sora, aya_no, aya_text, aya_text_tashkil, page " +
                    "FROM quran " +
                    "WHERE sora = @surahNumber " +
                    "ORDER BY aya_no;";

                IDbDataParameter parameter = command.CreateParameter();
                parameter.ParameterName = "@surahNumber";
                parameter.Value = surahNumber;
                command.Parameters.Add(parameter);

                using (IDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        QuranAyahRecord ayah = new QuranAyahRecord
                        {
                            surah = System.Convert.ToInt32(reader["sora"]),
                            ayah = System.Convert.ToInt32(reader["aya_no"]),
                            plainText = reader["aya_text"].ToString(),
                            displayText = reader["aya_text_tashkil"].ToString(),
                            page = System.Convert.ToInt32(reader["page"])
                        };

                        ayahs.Add(ayah);
                    }
                }
            }

            dbcon.Close();
        }

        return ayahs;
    }
}