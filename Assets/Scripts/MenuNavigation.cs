using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuNavigation : MonoBehaviour
{
    [Header("Scene Navigation")]
    [SerializeField] private string sceneToLoad = "Main";

    public void GoToMainMenu()
    {
        LoadScene();
    }

    public void LoadScene()
    {
        if (string.IsNullOrWhiteSpace(sceneToLoad))
        {
            Debug.LogError("Please enter a scene name in the Inspector.");
            return;
        }

        SceneManager.LoadScene(sceneToLoad);
    }
}
