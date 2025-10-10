using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class UIButtonSoundRouter : MonoBehaviour
{
    public AudioClip clickSound;

    private readonly HashSet<Button> boundButtons = new HashSet<Button>();

    void Start()
    {
        BindAllButtons();
    }

    void OnTransformChildrenChanged()
    {
        // если кнопки создаются динамически
        BindAllButtons();
    }

    void BindAllButtons()
    {
        if (AudioManager.Instance == null) return;

        foreach (var btn in GetComponentsInChildren<Button>(true))
        {
            if (boundButtons.Contains(btn)) continue;
            boundButtons.Add(btn);

            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance.PlayUiClick(clickSound);
            });
        }
    }
}
