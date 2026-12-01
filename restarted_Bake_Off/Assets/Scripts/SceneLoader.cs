using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Simple VR-friendly scene loader.
/// - Call LoadScene("SceneName") / LoadSceneByIndex(1) from a UI Button OnClick,
///   or from an XR Simple Interactable's "Select Entered" event.
/// - Optional fade: assign a CanvasGroup on a black Image parented to the camera
///   (World Space canvas, a few cm in front of the camera).
/// - Remember to add every scene to File > Build Profiles (Scene List).
/// </summary>
public class SceneLoader : MonoBehaviour
{
    [Header("Optional fade (CanvasGroup on a black full-view image)")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Fade in when a scene starts")]
    [SerializeField] private bool fadeInOnStart = true;

    private bool isLoading;

    private void Start()
    {
        if (fadeGroup != null && fadeInOnStart)
        {
            fadeGroup.alpha = 1f;
            StartCoroutine(Fade(1f, 0f));
        }
    }

    // ---------- Public methods (hook these up in the Inspector) ----------

    public void LoadScene(string sceneName)
    {
        if (isLoading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"SceneLoader: '{sceneName}' isn't in the Build Scene List.");
            return;
        }
        StartCoroutine(LoadRoutine(sceneName, -1));
    }

    public void LoadSceneByIndex(int buildIndex)
    {
        if (isLoading) return;
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError($"SceneLoader: build index {buildIndex} is out of range.");
            return;
        }
        StartCoroutine(LoadRoutine(null, buildIndex));
    }

    public void ReloadCurrentScene()
    {
        LoadSceneByIndex(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadNextScene()
    {
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next >= SceneManager.sceneCountInBuildSettings) next = 0; // loop back to menu
        LoadSceneByIndex(next);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Internals ----------

    private IEnumerator LoadRoutine(string sceneName, int buildIndex)
    {
        isLoading = true;

        if (fadeGroup != null)
            yield return Fade(fadeGroup.alpha, 1f);

        AsyncOperation op = sceneName != null
            ? SceneManager.LoadSceneAsync(sceneName)
            : SceneManager.LoadSceneAsync(buildIndex);

        op.allowSceneActivation = false;

        // Unity reports 0.9 when loading is done and it's waiting to activate
        while (op.progress < 0.9f)
            yield return null;

        op.allowSceneActivation = true;
        // isLoading resets naturally because this object is destroyed with the old scene
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        fadeGroup.blocksRaycasts = true;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        fadeGroup.alpha = to;
        fadeGroup.blocksRaycasts = to > 0.01f;
    }
}
