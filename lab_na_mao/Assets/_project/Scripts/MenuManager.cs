using UnityEngine;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button challenge1Button;
    [SerializeField] private Button challenge2Button;
    [SerializeField] private Button challenge3Button;

    private void Start()
    {
        challenge1Button.onClick.AddListener(() => OpenChallenge("Challenge1"));
        challenge2Button.onClick.AddListener(() => OpenChallenge("Challenge2"));
        challenge3Button.onClick.AddListener(() => OpenChallenge("Challenge3"));
    }

    private void OpenChallenge(string sceneName)
    {
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(sceneName);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
}