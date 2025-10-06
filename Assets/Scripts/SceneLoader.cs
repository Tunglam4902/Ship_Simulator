using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour {
    /// <summary>
    /// Load scene bất đồng bộ, reset sạch sẽ trước khi load.
    /// </summary>
    public void LoadScene(string sceneName) {
        // Xoá toàn bộ object "DontDestroyOnLoad" để tránh tràn dữ liệu
        CleanupDontDestroyOnLoad();

        // Load scene mới
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);

        // Reset mọi thứ liên quan đến time scale (phòng khi Pause)
        Time.timeScale = 1f;
    }

    /// <summary>
    /// Thoát game (khi bấm Quit trong Menu).
    /// </summary>
    public void QuitGame() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Hàm helper xoá tất cả object trong DontDestroyOnLoad scene.
    /// </summary>
    private void CleanupDontDestroyOnLoad() {
        var ddolScene = SceneManager.GetSceneByName("DontDestroyOnLoad");
        if (ddolScene.isLoaded) {
            var roots = ddolScene.GetRootGameObjects();
            foreach (var go in roots) {
                Destroy(go);
            }
        }
    }
}
