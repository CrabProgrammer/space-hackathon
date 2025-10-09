using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameOptions : MonoBehaviour
{
    [Header("Music")]
    public Slider musicSlider;
    public TMP_Text musicValueText;

    [Header("SFX")]
    public Slider sfxSlider;
    public TMP_Text sfxValueText;

    void OnEnable()
    {
        if (musicSlider)
        {
            musicSlider.value = PlayerPrefs.GetFloat(AudioManager.MUSIC_VOL_KEY, 1f);
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
            UpdateMusicPercent(musicSlider.value);
        }

        if (sfxSlider)
        {
            sfxSlider.value = PlayerPrefs.GetFloat(AudioManager.SFX_VOL_KEY, 1f);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            UpdateSfxPercent(sfxSlider.value);
        }

        if (AudioManager.Instance)
            AudioManager.Instance.ApplySavedState();

        Debug.Log("[GameOptions] Слайдеры инициализированы");
    }

    void OnDisable()
    {
        if (musicSlider) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (sfxSlider) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
    }

    void OnMusicChanged(float v)
    {
        Debug.Log($"[GameOptions] MusicSlider изменён: {v:0.00}");

        if (AudioManager.Instance)
            AudioManager.Instance.SetMusicVolume01(v);

        UpdateMusicPercent(v);
    }

    void OnSfxChanged(float v)
    {
        Debug.Log($"[GameOptions] SfxSlider изменён: {v:0.00}");

        if (AudioManager.Instance)
            AudioManager.Instance.SetSfxVolume01(v);

        UpdateSfxPercent(v);
    }

    void UpdateMusicPercent(float v)
    {
        if (musicValueText)
            musicValueText.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    void UpdateSfxPercent(float v)
    {
        if (sfxValueText)
            sfxValueText.text = Mathf.RoundToInt(v * 100f) + "%";
    }
}
