using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Gerencia o botão de retorno ao Menu Principal nas cenas de desafio (Challenge 1 e Challenge 2),
/// exibindo confirmação visual verde ao tocar e reinicializando a sessão AR antes de trocar de cena.
/// </summary>
public class ChallengeManager : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private Button backButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Sprites do Botão de Voltar (Azul -> Verde ao Tocar)")]
    [SerializeField] private Sprite normalBackButtonSprite;
    [SerializeField] private Sprite confirmGreenBackButtonSprite;

    public Button BackButton => backButton;

    private AudioSource sfxSource;
    private Image backButtonImage;
    private bool isReturning;

    private void Awake()
    {
        SetupAudio();
        ConfigureStaticBackButton();
    }

    private void Start()
    {
        ConfigureStaticBackButton();
    }

    private void SetupAudio()
    {
        sfxSource = gameObject.GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
    }

    private void ConfigureStaticBackButton()
    {
        if (backButton == null) return;

        isReturning = false;
        backButton.gameObject.SetActive(true);
        backButton.interactable = true;

        backButtonImage = backButton.GetComponent<Image>();
        if (backButtonImage != null)
        {
            if (normalBackButtonSprite != null) backButtonImage.sprite = normalBackButtonSprite;
            else if (backButtonImage.sprite != null) normalBackButtonSprite = backButtonImage.sprite;

            backButtonImage.color = Color.white;
            backButtonImage.type = Image.Type.Simple;
            backButtonImage.preserveAspect = true;
            backButtonImage.raycastTarget = true;
        }

        if (confirmGreenBackButtonSprite != null)
        {
            backButton.transition = Selectable.Transition.SpriteSwap;
            SpriteState st = backButton.spriteState;
            st.pressedSprite = confirmGreenBackButtonSprite;
            st.selectedSprite = confirmGreenBackButtonSprite;
            backButton.spriteState = st;
        }
        else
        {
            ColorBlock cb = backButton.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.45f, 1f, 0.58f, 1f);
            cb.selectedColor = Color.white;
            backButton.colors = cb;
        }

        Text[] legacyTexts = backButton.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < legacyTexts.Length; i++)
        {
            if (legacyTexts[i] != null && string.IsNullOrWhiteSpace(legacyTexts[i].text))
            {
                legacyTexts[i].raycastTarget = false;
                legacyTexts[i].gameObject.SetActive(false);
            }
        }

        RectTransform rect = backButton.GetComponent<RectTransform>();
        if (rect != null)
        {
            CanvasScaler scaler = backButton.GetComponentInParent<CanvasScaler>();
            bool isScaleWithScreen = scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize;

            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.localScale = Vector3.one;
            rect.anchoredPosition = isScaleWithScreen ? new Vector2(-32f, -40f) : new Vector2(-24f, -32f);
            rect.sizeDelta = isScaleWithScreen ? new Vector2(130f, 130f) : new Vector2(112f, 112f);
        }

        backButton.onClick.RemoveAllListeners();
        backButton.onClick.AddListener(ReturnToMenu);
    }

    public void ReturnToMenu()
    {
        if (isReturning) return;
        isReturning = true;

        ApplyGreenConfirmationVisual();
        PlayBackClickSound();
        TriggerHaptic();

        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(ReturnToMenuRoutine());
        }
        else
        {
            ExecuteSceneReturn();
        }
    }

    private void ApplyGreenConfirmationVisual()
    {
        if (backButtonImage == null && backButton != null)
        {
            backButtonImage = backButton.GetComponent<Image>();
        }

        if (backButtonImage != null)
        {
            if (confirmGreenBackButtonSprite != null)
            {
                backButtonImage.sprite = confirmGreenBackButtonSprite;
                backButtonImage.color = Color.white;
            }
            else
            {
                backButtonImage.color = new Color(0.42f, 1f, 0.56f, 1f);
            }
        }
    }

    private IEnumerator ReturnToMenuRoutine()
    {
        RectTransform rect = backButton != null ? backButton.GetComponent<RectTransform>() : null;

        if (rect != null) rect.localScale = new Vector3(0.90f, 0.90f, 1f);
        yield return new WaitForSecondsRealtime(0.09f);

        if (rect != null) rect.localScale = new Vector3(1.05f, 1.05f, 1f);
        yield return new WaitForSecondsRealtime(0.15f);

        if (rect != null) rect.localScale = Vector3.one;

        ExecuteSceneReturn();
    }

    private void ExecuteSceneReturn()
    {
        // Reseta a sessão AR e reinicializa o Loader XR antes de voltar ao Menu Principal
        ARSession arSession = FindAnyObjectByType<ARSession>();
        if (arSession != null)
        {
            arSession.Reset();
        }

        LoaderUtility.Deinitialize();
        LoaderUtility.Initialize();

        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(mainMenuSceneName);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
    }

    private void PlayBackClickSound()
    {
        if (sfxSource == null) return;

        int sampleRate = 44100;
        float duration = 0.14f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float tone1 = Mathf.Sin(2f * Mathf.PI * 660f * t) * Mathf.Exp(-34f * t);
            float tone2 = t >= 0.035f ? Mathf.Sin(2f * Mathf.PI * 880f * (t - 0.035f)) * Mathf.Exp(-26f * (t - 0.035f)) : 0f;
            samples[i] = Mathf.Clamp(tone1 * 0.48f + tone2 * 0.54f, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create("BackButtonConfirmClick", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        sfxSource.PlayOneShot(clip, 0.78f);
    }

    private void TriggerHaptic()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            Handheld.Vibrate();
        }
        catch { }
#endif
    }
}
