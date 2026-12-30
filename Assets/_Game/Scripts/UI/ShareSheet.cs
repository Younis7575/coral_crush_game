using System;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Hands a text to the Android share sheet. The player picks the app and sends it; the game itself sends nothing.</summary>
    public static class ShareSheet
    {
        /// <summary>Returns true when the sheet opened. Without Android the text goes to the clipboard.</summary>
        public static bool Text(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var type = new AndroidJavaClass("android.content.Intent"); using var intent = new AndroidJavaObject("android.content.Intent", type.GetStatic<string>("ACTION_SEND")); intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose(); intent.Call<AndroidJavaObject>("putExtra", type.GetStatic<string>("EXTRA_TEXT"), text).Dispose();
                using var chooser = type.CallStatic<AndroidJavaObject>("createChooser", intent, "Share your run"); using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var activity = player.GetStatic<AndroidJavaObject>("currentActivity"); activity.Call("startActivity", chooser); return true;
            }
            catch (AndroidJavaException e) { Debug.LogWarning("Share sheet: " + e.Message); }
#endif
            GUIUtility.systemCopyBuffer = text; return false;
        }
    }
}
