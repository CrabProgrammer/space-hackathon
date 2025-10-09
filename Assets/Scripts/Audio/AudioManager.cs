using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer & Exposed Params")]
    [Tooltip("Ссылка на Master.mixer")]
    public AudioMixer mixer;

    [Tooltip("Имя параметра громкости музыки в Exposed Parameters")]
    public string musicParam = "MusicVolume";

    [Tooltip("Имя параметра громкости SFX в Exposed Parameters")]
    public string sfxParam = "SFXVolume";

    [Header("Sources (должны выходить на группы Music/SFX)")]
    public AudioSource musicSource;   // Output = Master/Music, Volume=1
    public AudioSource uiSfxSource;   // Output = Master/SFX, Volume=1

    // PlayerPrefs keys
    public const string MUSIC_VOL_KEY = "MusicVolume01";
    public const string SFX_VOL_KEY = "SfxVolume01";

    // Диапазон микшера: ~[-80..0] dB
    const float MIN_DB = -80f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (!PlayerPrefs.HasKey(MUSIC_VOL_KEY)) PlayerPrefs.SetFloat(MUSIC_VOL_KEY, 1f);
        if (!PlayerPrefs.HasKey(SFX_VOL_KEY)) PlayerPrefs.SetFloat(SFX_VOL_KEY, 1f);

        // ВАЖНО: запретить автозапуск источника до установки громкости
        if (musicSource)
        {
            musicSource.playOnAwake = false;
            musicSource.Stop();
        }

        ApplySavedState(); // применяем уровни сразу
        Debug.Log("[AudioManager] Init OK");
    }
    void Start()
    {
        // На случай, если что-то позже в чужом Awake включило звук — повторно применим.
        ApplySavedState();
    }
    // ====== ПРИМЕНЕНИЕ СОХРАНЁННЫХ ЗНАЧЕНИЙ ======
    public void ApplySavedState()
    {
        float mv = PlayerPrefs.GetFloat(MUSIC_VOL_KEY, 1f);
        float sv = PlayerPrefs.GetFloat(SFX_VOL_KEY, 1f);

        SetMixerDb(musicParam, ToDb(mv));
        SetMixerDb(sfxParam, ToDb(sv));

        if (musicSource)
        {
            if (mv > 0.001f)
            {
                if (!musicSource.isPlaying) musicSource.Play();
            }
            else
            {
                if (musicSource.isPlaying) musicSource.Pause();
            }
        }
    }

    // ====== ПУБЛИЧНЫЕ УСТАНОВКИ И СОХРАНЕНИЕ ======
    public void SetMusicVolume01(float v01)
    {
        v01 = Mathf.Clamp01(v01);
        PlayerPrefs.SetFloat(MUSIC_VOL_KEY, v01);
        PlayerPrefs.Save();

        SetMixerDb(musicParam, ToDb(v01));

        if (musicSource)
        {
            if (v01 <= 0.001f && musicSource.isPlaying) musicSource.Pause();
            else if (v01 > 0.001f && !musicSource.isPlaying) musicSource.Play();
        }

        Debug.Log($"[AudioManager] Music = {v01:0.00}");
    }

    public void SetSfxVolume01(float v01)
    {
        v01 = Mathf.Clamp01(v01);
        PlayerPrefs.SetFloat(SFX_VOL_KEY, v01);
        PlayerPrefs.Save();

        SetMixerDb(sfxParam, ToDb(v01));
        Debug.Log($"[AudioManager] SFX = {v01:0.00}");
    }

    // ====== ВСПОМОГАТЕЛЬНОЕ ======
    static float ToDb(float v01)
    {
        // 0..1 → -80..0 dB (логарифмически)
        v01 = Mathf.Clamp(v01, 0.0001f, 1f);
        return Mathf.Log10(v01) * 20f;
    }

    bool SetMixerDb(string param, float db)
    {
        if (!mixer)
        {
            Debug.LogError("[AudioManager] Mixer не назначен на компоненте!");
            return false;
        }
        bool ok = mixer.SetFloat(param, db);
        if (!ok) Debug.LogError($"[AudioManager] Параметр '{param}' не найден в AudioMixer (Expose Volume и имя должно совпадать).");
        return ok;
    }

    // Можно дергать из UI-кнопок для звука интерфейса
    public void PlayUiClick(AudioClip clip)
    {
        if (uiSfxSource && clip && PlayerPrefs.GetFloat(SFX_VOL_KEY, 1f) > 0.001f)
            uiSfxSource.PlayOneShot(clip);
    }
}
