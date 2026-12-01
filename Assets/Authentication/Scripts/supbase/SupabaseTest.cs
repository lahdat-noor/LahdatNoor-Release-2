using UnityEngine;

public class SupabaseTest : MonoBehaviour
{
    public SupabaseConfig config;

    void Start()
    {
        Debug.Log("Supabase URL: " + config.supabaseUrl);
        Debug.Log("Supabase Key: " + config.publishableKey);

        Debug.Log("Supabase connection test ready");
    }
}