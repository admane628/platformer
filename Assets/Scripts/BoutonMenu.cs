using UnityEngine;
using UnityEngine.SceneManagement;

public class BoutonMenu : MonoBehaviour
{
    [Tooltip("Name of the scene you want to load.")]
    [SerializeField] private string sceneName;
    [SerializeField] private bool quitBtn = false;

    private void OnMouseDown()
    {
        if (quitBtn){
            // If we are running in the Unity Editor, stop playing the scene
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            // If the game is built and running as a standalone app, quit the application
            Application.Quit();
            #endif
        }
        else {
            // Check if the scene name is assigned before loading
            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning("Scene name is not specified in the inspector!");
            }
        }
        
    }
}