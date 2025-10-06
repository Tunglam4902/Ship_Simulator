using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class LoadingSceneController : MonoBehaviour {
    [Header("UI Refs")]
    public Text loadingText;   // chỉ hiện chữ

    [Header("Target Scene")]
    public string sceneToLoad = "MainScene";  // đổi tên scene chính của bạn

    private void Start() {
        StartCoroutine(LoadMainAsync());
    }

    private IEnumerator LoadMainAsync() {
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneToLoad);
        op.allowSceneActivation = false;

        while (!op.isDone) {
            // hiển thị % hoặc chỉ "Loading..."
            float progress = Mathf.Clamp01(op.progress / 0.9f);

            if (loadingText)
                loadingText.text = $"Loading... ";

            if (op.progress >= 0.9f) {
                if (loadingText) loadingText.text = "Press any key to continue";

                // chờ người chơi nhấn phím bất kỳ để vào game
                if (Input.anyKeyDown) {
                    op.allowSceneActivation = true;
                }
            }

            yield return null;
        }
    }
}
