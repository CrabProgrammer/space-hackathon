using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameOptions : MonoBehaviour
{
    [Header("Music")]
    public Slider musicSlider;          // 0..1
    public TMP_Text musicValueText;     // "0..100%"

    [Header("SFX")]
    public Slider sfxSlider;            // 0..1
    public TMP_Text sfxValueText;       // "0..100%"

    void OnEnable()
    {
        // Инициализация значениями из PlayerPrefs
        if (musicSlider)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.wholeNumbers = false;
            musicSlider.value = PlayerPrefs.GetFloat(AudioManager.MUSIC_VOL_KEY, 1f);
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
            UpdateMusicPercent(musicSlider.value);
        }

        if (sfxSlider)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.wholeNumbers = false;
            sfxSlider.value = PlayerPrefs.GetFloat(AudioManager.SFX_VOL_KEY, 1f);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            UpdateSfxPercent(sfxSlider.value);
        }

        // Применить к микшеру
        if (AudioManager.Instance) AudioManager.Instance.ApplySavedState();

        Debug.Log("[GameOptions] Sliders ready");
    }

    void OnDisable()
    {
        if (musicSlider) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (sfxSlider) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
    }

    void OnMusicChanged(float v)
    {
        if (AudioManager.Instance) AudioManager.Instance.SetMusicVolume01(v);
        UpdateMusicPercent(v);
        Debug.Log($"[GameOptions] MusicSlider -> {v:0.00}");
    }

    void OnSfxChanged(float v)
    {
        if (AudioManager.Instance) AudioManager.Instance.SetSfxVolume01(v);
        UpdateSfxPercent(v);
        Debug.Log($"[GameOptions] SfxSlider -> {v:0.00}");
    }

    void UpdateMusicPercent(float v)
    {
        if (musicValueText) musicValueText.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    void UpdateSfxPercent(float v)
    {
        if (sfxValueText) sfxValueText.text = Mathf.RoundToInt(v * 100f) + "%";
    }
}
