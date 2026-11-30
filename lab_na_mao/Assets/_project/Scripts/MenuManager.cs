using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Coordenador principal da tela de Menu (MainMenu): gerencia a seleção de desafios e a transição de cenas,
/// delegando animação do título, feedback dos botões/cadeado, áudio e vibração aos controladores específicos.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button challenge1Button;
    [SerializeField] private Button challenge2Button;
    [SerializeField] private Button challenge3Button;

    [Header("Título Animado do Projeto")]
    [SerializeField] private TMP_Text projectTitleText;
    [SerializeField] private bool animateTitleLetters = true;
    [SerializeField] private float letterWaveSpeed = 3.2f;
    [SerializeField] private float letterWaveAmplitude = 6.5f;
    [SerializeField] private float letterTiltAmplitude = 4.0f;

    [Header("Estado de Bloqueio do Desafio 3 (Cadeado)")]
    [SerializeField] private bool lockChallenge3IfUnavailable = true;

    [Header("Música da Tela Principal")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.35f;
    [SerializeField] private float musicFadeInDuration = 0.8f;
    [SerializeField] private float musicFadeOutDuration = 0.3f;

    [Header("Sons da Tela Principal e Botões")]
    [SerializeField] private AudioClip menuWelcomeSound;
    [SerializeField] [Range(0f, 1f)] private float welcomeSoundVolume = 0.45f;
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField] [Range(0f, 1f)] private float buttonClickVolume = 0.85f;

    [Header("Vibração ao Clicar (Haptics)")]
    [SerializeField] private bool enableVibration = true;
    [SerializeField] [Range(15, 200)] private int vibrationDurationMs = 45;
    [SerializeField] [Range(1, 255)] private int vibrationAmplitude = 165;

    private MenuTitleAnimator titleAnimator;
    private MenuButtonFeedbackController buttonFeedbackController;
    private MenuAudioController audioController;

    private RectTransform btn1Rect;
    private RectTransform btn2Rect;
    private bool isTransitioning;

    private void Awake()
    {
        titleAnimator = new MenuTitleAnimator(Time.unscaledTime);
        buttonFeedbackController = new MenuButtonFeedbackController();
        audioController = new MenuAudioController(this);

        audioController.Initialize(backgroundMusic, menuWelcomeSound, buttonClickSound);

        if (challenge1Button != null)
            btn1Rect = challenge1Button.GetComponent<RectTransform>();

        if (challenge2Button != null)
            btn2Rect = challenge2Button.GetComponent<RectTransform>();
    }

    private void Start()
    {
        RegisterChallengeButton(challenge1Button, "Challenge1", 1.00f, false);
        RegisterChallengeButton(challenge2Button, "Challenge2", 1.06f, false);

        bool challenge3Ready = Application.CanStreamedLevelBeLoaded("Challenge3");
        bool isChallenge3Locked = lockChallenge3IfUnavailable && !challenge3Ready;
        RegisterChallengeButton(challenge3Button, "Challenge3", 1.12f, isChallenge3Locked);

        audioController?.StartMenuAudio(welcomeSoundVolume, musicVolume, musicFadeInDuration);
    }

    private void Update()
    {
        if (animateTitleLetters && projectTitleText != null)
        {
            titleAnimator?.AnimateLetters(
                projectTitleText,
                letterWaveSpeed,
                letterWaveAmplitude,
                letterTiltAmplitude);
        }

        buttonFeedbackController?.AnimateUnlockedButtonsIdle(btn1Rect, btn2Rect, isTransitioning);
    }

    private void RegisterChallengeButton(Button button, string sceneName, float clickPitch, bool isLockedWithPadlock)
    {
        if (button == null) return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => OnChallengeSelected(button, sceneName, clickPitch, isLockedWithPadlock));
    }

    private void OnChallengeSelected(Button clickedButton, string sceneName, float clickPitch, bool isLockedWithPadlock)
    {
        if (isTransitioning) return;

        // Dispara feedback de cadeado trancado se o Desafio 3 ainda não estiver disponível
        if (isLockedWithPadlock || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            audioController?.PlayLockedPadlockSound();
            TriggerButtonVibration();

            if (buttonFeedbackController != null &&
                !buttonFeedbackController.IsShakingLockedButton &&
                clickedButton != null &&
                clickedButton.gameObject.activeInHierarchy)
            {
                StartCoroutine(buttonFeedbackController.ShakeLockedButtonRoutine(clickedButton.GetComponent<RectTransform>()));
            }
            return;
        }

        audioController?.PlayButtonClickSound(buttonClickVolume, clickPitch);
        TriggerButtonVibration();

        if (buttonFeedbackController != null && clickedButton != null && clickedButton.gameObject.activeInHierarchy)
        {
            StartCoroutine(buttonFeedbackController.AnimateButtonPressRoutine(clickedButton.transform));
        }

        isTransitioning = true;
        StartCoroutine(TransitionToChallengeRoutine(sceneName));
    }

    public void TriggerButtonVibration()
    {
        MenuHapticFeedback.TriggerVibration(enableVibration, vibrationDurationMs, vibrationAmplitude);
    }

    private IEnumerator TransitionToChallengeRoutine(string sceneName)
    {
        audioController?.FadeMusicTo(0f, musicFadeOutDuration);
        yield return new WaitForSecondsRealtime(0.18f);
        OpenChallenge(sceneName);
    }

    private void OpenChallenge(string sceneName)
    {
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }
}
