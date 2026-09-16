using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

public class ChallengeManager : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private Button backButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private void Start()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(ReturnToMenu);
        }
    }

    public void ReturnToMenu()
    {
        // 1. Reseta a ARSession se existir
        ARSession arSession = FindObjectOfType<ARSession>();
        if (arSession != null)
        {
            arSession.Reset();
        }

        // 2. Destrói e recria completamente os subsistemas XR/Simulação
        // Isso descarta o cache da câmera antiga destruída
        LoaderUtility.Deinitialize();
        LoaderUtility.Initialize();

        // 3. Carrega o Menu Principal
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(mainMenuSceneName);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
    }
}