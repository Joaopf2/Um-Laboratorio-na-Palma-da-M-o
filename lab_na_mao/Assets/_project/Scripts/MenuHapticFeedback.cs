using UnityEngine;

/// <summary>
/// Aciona o feedback tátil (vibração háptica) em dispositivos Android (VibrationEffect API 26+) e iOS.
/// </summary>
public static class MenuHapticFeedback
{
    public static void TriggerVibration(bool enableVibration, int vibrationDurationMs, int vibrationAmplitude)
    {
        long durationMs = Mathf.Max(15, vibrationDurationMs);
        int amp = Mathf.Clamp(vibrationAmplitude, 1, 255);
        if (!enableVibration || durationMs <= 0 || amp <= 0) return;

#if UNITY_ANDROID && !UNITY_EDITOR
        bool vibratedCustom = false;
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            {
                if (vibrator != null && vibrator.Call<bool>("hasVibrator"))
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdkInt = version.GetStatic<int>("SDK_INT");

                        if (sdkInt >= 26)
                        {
                            using (var vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", durationMs, amp))
                            {
                                vibrator.Call("vibrate", effect);
                                vibratedCustom = true;
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", durationMs);
                            vibratedCustom = true;
                        }
                    }
                }
            }
        }
        catch
        {
            vibratedCustom = false;
        }

        if (!vibratedCustom)
        {
            try
            {
                Handheld.Vibrate();
            }
            catch { }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        try
        {
            Handheld.Vibrate();
        }
        catch { }
#endif
    }
}
