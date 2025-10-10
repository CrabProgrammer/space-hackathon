using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class StartButtonLoader : MonoBehaviour
{
    public string sceneToLoad = "LoadingScreen";
    public AudioClip click;

    public void OnStartClicked()
    {
        // 1) Сначала звук (уже есть AudioManager, т.к. он поднят бутстрапом)
        if (AudioManager.Instance) AudioManager.Instance.PlayUiClick(click);

        // 2) Только на следующем кадре — смена сцены
        StartCoroutine(NextFrame());
    }

    IEnumerator NextFrame()
    {
        yield return null; // дать звуку стартануть
        SceneManager.LoadScene(sceneToLoad);
        // либо если у тебя свой Loader: Loader.Load("GameScene");
    }
}
