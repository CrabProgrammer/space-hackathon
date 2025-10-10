using UnityEngine;

public static class AudioBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EnsureAudioManager()
    {
        if (AudioManager.Instance != null) return;

        // 1) Пытаемся загрузить GameObject-префаб (НАДЁЖНЕЕ)
        var goPrefab = Resources.Load<GameObject>("Managers/AudioManager");
        if (goPrefab != null)
        {
            Object.Instantiate(goPrefab);
            Debug.Log("[AudioBootstrap] AudioManager создан из префаба (GameObject).");
            return;
        }

        // 2) Фолбэк: создаём пустой и даём ему шанс самонастроиться
        var go = new GameObject("AudioManager(Auto)");
        go.AddComponent<AudioManager>();
        Debug.LogWarning("[AudioBootstrap] Префаб не найден, создан пустой AudioManager.");
    }
}
