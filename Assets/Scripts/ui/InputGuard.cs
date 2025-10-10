using UnityEngine;

public static class InputGuard
{
    static float unlockAt;

    public static void BlockFor(float seconds)
    {
        unlockAt = Time.unscaledTime + seconds;
    }

    public static bool IsBlocked => Time.unscaledTime < unlockAt;
}
