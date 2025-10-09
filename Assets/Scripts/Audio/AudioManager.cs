using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    public AudioMixer mixer;
    public string musicParam = "MusicVolume";
    public string sfxParam = "SFXVolume";

    [Header("Sources")]
    public AudioSource musicSource;
    public AudioSource uiSfxSource;

    public const string MUSIC_VOL_KEY = "MusicVolume01";
    public const string SFX_VOL_KEY = "SfxVolume01";

    const float MIN_DB = -80f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (!PlayerPrefs.HasKey(MUSIC_VOL_KEY)) PlayerPrefs.SetFloat(MUSIC_VOL_KEY, 1f);
        if (!PlayerPrefs.HasKey(SFX_VOL_KEY)) PlayerPrefs.SetFloat(SFX_VOL_KEY, 1f);

        ApplySavedState();
        Debug.Log("[AudioManager] Инициализация завершена");
    }

    public void ApplySavedState()
    {
        SetMusicVolume01(PlayerPrefs.GetFloat(MUSIC_VOL_KEY, 1f));
        SetSfxVolume01(PlayerPrefs.GetFloat(SFX_VOL_KEY, 1f));

        if (musicSource && !musicSource.isPlaying)
            musicSource.Play();
    }

    public void SetMusicVolume01(float v01)
    {
        Debug.Log($"[AudioManager] Устанавливаю громкость музыки: {v01:0.00}");

        PlayerPrefs.SetFloat(MUSIC_VOL_KEY, v01);
        if (mixer) mixer.SetFloat(musicParam, ToDb(v01));

        if (v01 <= 0.001f && musicSource.isPlaying)
            musicSource.Pause();
        else if (v01 > 0.001f && !musicSource.isPlaying)
            musicSource.Play();
    }

    public void SetSfxVolume01(float v01)
    {
        Debug.Log($"[AudioManager] Устанавливаю громкость SFX: {v01:0.00}");

        PlayerPrefs.SetFloat(SFX_VOL_KEY, v01);
        if (mixer) mixer.SetFloat(sfxParam, ToDb(v01));
    }

    static float ToDb(float v01)
    {
        v01 = Mathf.Clamp(v01, 0.0001f, 1f);
        return Mathf.Log10(v01) * 20f;
    }
}
