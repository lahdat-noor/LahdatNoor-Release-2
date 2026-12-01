using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// A utility class responsible for checking the physical connection of XREAL Air 2 Pro glasses.
/// It relies on the manufacturer's Hardware IDs (VID/PID) to ensure maximum accuracy.
/// </summary>
public static class HardwareChecker
{
    // XREAL Air 2 Pro specific Vendor ID and Product ID
    private const int XREAL_VID = 0x3318;
    private const int XREAL_PID = 0x0432;

    /// <summary>
    /// A centralized method to check if the glasses are physically connected via USB.
    /// </summary>
    /// <returns>True if the glasses are found, False otherwise.</returns>
    public static bool IsGlassesConnected()
    {
        // 1. Bypass for Unity Editor to facilitate testing without the glasses
        if (Application.isEditor) return true;

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            // Access the Android system to request the list of connected USB devices
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var usbManager = currentActivity.Call<AndroidJavaObject>("getSystemService", "usb"))
            using (var deviceList = usbManager.Call<AndroidJavaObject>("getDeviceList"))
            {
                // Extract the values (devices) from the list
                var devices = deviceList.Call<AndroidJavaObject>("values");
                var iterator = devices.Call<AndroidJavaObject>("iterator");

                // Iterate through the devices to find a match with the glasses' VID and PID
                while (iterator.Call<bool>("hasNext"))
                {
                    using (var device = iterator.Call<AndroidJavaObject>("next"))
                    {
                        int vid = device.Call<int>("getVendorId");
                        int pid = device.Call<int>("getProductId");

                        // If the IDs match, the glasses are definitely connected
                        if (vid == XREAL_VID && pid == XREAL_PID)
                        {
                            return true;
                        }
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Hardware Check Error: " + e.Message);
        }
#endif
        // Return false if no match is found or an error occurs
        return false;
    }
}