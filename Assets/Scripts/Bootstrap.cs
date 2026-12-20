using UnityEngine;
using UnityEngine.SceneManagement;

// Starts the game automatically. The scene itself can be empty:
// everything (world, player, zombies, UI) is created from code.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartGame();   // first scene (sceneLoaded does not fire for it)
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartGame();   // after "Restart" reloads the scene
    }

    static void StartGame()
    {
        Time.timeScale = 1f;
        Sfx.Init();

        // Remove the default camera/light of the empty scene
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
            Object.Destroy(go);

        new GameObject("Game").AddComponent<GameManager>();
    }
}
