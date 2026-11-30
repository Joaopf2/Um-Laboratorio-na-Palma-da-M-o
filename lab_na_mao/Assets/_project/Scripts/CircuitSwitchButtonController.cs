using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Controla o Botão Interruptor de Contexto ("Btn_FecharCircuito") no Challenge 1:
/// exibição condicional quando as 4 cartas estão na mesa, animação 3D Ligado/Desligado, áudio e acionamento do circuito.
/// </summary>
public class CircuitSwitchButtonController
{
    private const float SwitchToggleAnimDuration = 0.26f;

    private readonly MonoBehaviour host;
    private readonly Action onSwitchToggledCallback;
    private readonly Func<bool> areAllFourCardsOnTableProvider;

    private Button contextCircuitButton;
    private Sprite switchOffSprite;
    private Sprite switchMidSprite;
    private Sprite switchOnSprite;

    private bool isSwitchOn;
    private float lastPressTime = -10f;
    private float flashTimer;
    private float toggleAnimTimer;
    private Vector2 baseAnchoredPosition = new Vector2(0f, 135f);

    private AudioSource switchAudioSource;
    private Image buttonImage;
    private RectTransform buttonRect;
    private TMP_Text tmpLabel;
    private Text legacyLabel;

    public bool IsSwitchOn => isSwitchOn;

    public CircuitSwitchButtonController(
        MonoBehaviour hostComponent,
        Func<bool> allFourCardsProvider,
        Action onSwitchToggled)
    {
        host = hostComponent;
        areAllFourCardsOnTableProvider = allFourCardsProvider;
        onSwitchToggledCallback = onSwitchToggled;
    }

    public void Initialize(
        Button configuredButton,
        Sprite offSprite,
        Sprite midSprite,
        Sprite onSprite,
        bool usesPotentiometer)
    {
        contextCircuitButton = configuredButton;
        switchOffSprite = offSprite;
        switchMidSprite = midSprite;
        switchOnSprite = onSprite;

        EnsureWorkingEventSystem();

        // No Challenge 2 (Potenciômetro), não existe botão interruptor de fechar circuito
        if (usesPotentiometer || UnityEngine.Object.FindAnyObjectByType<PotentiometerUI>(FindObjectsInactive.Include) != null)
        {
            if (contextCircuitButton != null && !IsReservedNavigationOrPanelButton(contextCircuitButton))
            {
                contextCircuitButton.gameObject.SetActive(false);
            }
            contextCircuitButton = null;
            return;
        }

        if (contextCircuitButton != null && IsReservedNavigationOrPanelButton(contextCircuitButton))
        {
            contextCircuitButton = null;
        }

        Canvas canvas = contextCircuitButton != null
            ? contextCircuitButton.GetComponentInParent<Canvas>()
            : UnityEngine.Object.FindAnyObjectByType<Canvas>();

        if (canvas != null)
        {
            canvas.sortingOrder = 100;
            if (canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            if (contextCircuitButton == null)
            {
                Button[] allButtons = canvas.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < allButtons.Length; i++)
                {
                    Button candidate = allButtons[i];
                    if (IsReservedNavigationOrPanelButton(candidate)) continue;

                    if (candidate.name.IndexOf("fechar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        candidate.name.IndexOf("circuito", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        candidate.name.IndexOf("context", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        contextCircuitButton = candidate;
                        break;
                    }
                }

                if (contextCircuitButton == null)
                {
                    GameObject btnObj = new GameObject("Btn_FecharCircuito", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                    btnObj.transform.SetParent(canvas.transform, false);
                    contextCircuitButton = btnObj.GetComponent<Button>();

                    GameObject txtObj = new GameObject("Text (Legacy)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                    txtObj.transform.SetParent(btnObj.transform, false);
                    RectTransform txtRect = txtObj.GetComponent<RectTransform>();
                    txtRect.anchorMin = Vector2.zero;
                    txtRect.anchorMax = Vector2.one;
                    txtRect.anchoredPosition = Vector2.zero;
                    txtRect.sizeDelta = Vector2.zero;

                    Text legacyTxt = txtObj.GetComponent<Text>();
                    legacyTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    legacyTxt.alignment = TextAnchor.MiddleCenter;
                    legacyTxt.fontSize = 24;
                    legacyTxt.fontStyle = FontStyle.Bold;
                    legacyTxt.color = Color.white;
                    legacyTxt.text = "Fechar Circuito";
                }
            }
        }

        if (contextCircuitButton == null) return;

        contextCircuitButton.interactable = true;
        isSwitchOn = false;

        if (CircuitManager.Instance != null)
        {
            CircuitManager.Instance.SetCircuitSwitchPowered(false);
        }

        ColorBlock cb = contextCircuitButton.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        cb.disabledColor = new Color(1f, 1f, 1f, 0.5f);
        contextCircuitButton.colors = cb;

        buttonRect = contextCircuitButton.GetComponent<RectTransform>();
        if (buttonRect != null)
        {
            var scaler = canvas != null ? canvas.GetComponentInParent<CanvasScaler>() : null;
            bool isScaleWithScreen = scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize;

            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            baseAnchoredPosition = new Vector2(0f, isScaleWithScreen ? 155f : 135f);
            buttonRect.anchoredPosition = baseAnchoredPosition;
            buttonRect.sizeDelta = isScaleWithScreen ? new Vector2(185f, 195f) : new Vector2(170f, 180f);
            buttonRect.localScale = Vector3.one;
            buttonRect.localRotation = Quaternion.identity;
        }

        buttonImage = contextCircuitButton.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.raycastTarget = true;
            if (switchOffSprite != null)
            {
                buttonImage.sprite = switchOffSprite;
            }
            buttonImage.type = Image.Type.Simple;
            buttonImage.preserveAspect = true;
            buttonImage.color = Color.white;
        }

        tmpLabel = contextCircuitButton.GetComponentInChildren<TMP_Text>(true);
        if (tmpLabel != null)
        {
            tmpLabel.text = string.Empty;
            tmpLabel.raycastTarget = false;
            tmpLabel.gameObject.SetActive(false);
        }

        legacyLabel = contextCircuitButton.GetComponentInChildren<Text>(true);
        if (legacyLabel != null)
        {
            legacyLabel.text = string.Empty;
            legacyLabel.raycastTarget = false;
            legacyLabel.gameObject.SetActive(false);
        }

        if (host != null && switchAudioSource == null)
        {
            switchAudioSource = host.GetComponent<AudioSource>();
            if (switchAudioSource == null)
            {
                switchAudioSource = host.gameObject.AddComponent<AudioSource>();
                switchAudioSource.playOnAwake = false;
                switchAudioSource.loop = false;
                switchAudioSource.spatialBlend = 0f;
            }
        }

        contextCircuitButton.onClick.RemoveAllListeners();
        contextCircuitButton.onClick.AddListener(ToggleSwitch);
        contextCircuitButton.gameObject.SetActive(false);
    }

    public void UpdateVisibilityAndInput(bool allFourOnTable)
    {
        if (!allFourOnTable && isSwitchOn)
        {
            isSwitchOn = false;
            if (CircuitManager.Instance != null)
            {
                CircuitManager.Instance.SetCircuitSwitchPowered(false);
            }
        }

        if (contextCircuitButton != null)
        {
            bool potUiOpen = PotentiometerUI.Instance != null && PotentiometerUI.Instance.IsOpen;
            bool shouldShowButton = allFourOnTable && !potUiOpen;

            if (contextCircuitButton.gameObject.activeSelf != shouldShowButton)
            {
                contextCircuitButton.gameObject.SetActive(shouldShowButton);
            }

            if (shouldShowButton)
            {
                AnimateSwitchButtonVisuals(isSwitchOn);
            }
        }

        CheckDirectTouch(allFourOnTable);
    }

    public void ResetSwitchState()
    {
        isSwitchOn = false;
        UpdateVisibilityAndInput(false);
    }

    public void ToggleSwitch()
    {
        if (Time.unscaledTime - lastPressTime < 0.22f) return;
        lastPressTime = Time.unscaledTime;

        isSwitchOn = !isSwitchOn;
        flashTimer = 0.35f;
        toggleAnimTimer = SwitchToggleAnimDuration;

        PlaySwitchToggleSound(isSwitchOn);

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            Handheld.Vibrate();
        }
        catch { }
#endif

        if (CircuitManager.Instance != null)
        {
            CircuitManager.Instance.SetCircuitSwitchPowered(isSwitchOn);
            onSwitchToggledCallback?.Invoke();

            if (TEAFeedbackManager.Instance != null)
            {
                if (isSwitchOn)
                {
                    if (CircuitManager.Instance.IsCircuitCompleteStatus)
                    {
                        TEAFeedbackManager.Instance.ShowDiagnosticBanner("Interruptor LIGADO! O circuito esta fechado e a lampada acesa.", 2.8f);
                    }
                    else
                    {
                        string hint = !string.IsNullOrEmpty(CircuitManager.Instance.LastDiagnosticHint)
                            ? CircuitManager.Instance.LastDiagnosticHint
                            : "Interruptor LIGADO! Aproxime os conectores que ainda estao brancos.";
                        TEAFeedbackManager.Instance.ShowDiagnosticBanner(hint, 3.2f);
                    }
                }
                else
                {
                    TEAFeedbackManager.Instance.ShowDiagnosticBanner("Interruptor DESLIGADO! Circuito aberto e lampada apagada.", 2.5f);
                }
            }
        }
    }

    public bool IsScreenPointOnActiveButton(Vector2 screenPos)
    {
        if (contextCircuitButton == null || !contextCircuitButton.gameObject.activeInHierarchy)
            return false;
        return IsScreenPointInsideButton(screenPos);
    }

    private void CheckDirectTouch(bool allFourOnTable)
    {
        if (!allFourOnTable) return;
        if (PotentiometerUI.Instance != null && PotentiometerUI.Instance.IsOpen) return;

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
        }

        Vector2 touchPos = Vector2.zero;
        bool pressedThisFrame = false;

        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.wasPressedThisFrame)
                {
                    touchPos = touches[i].position.ReadValue();
                    pressedThisFrame = true;
                    break;
                }
            }
        }

        if (!pressedThisFrame && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            touchPos = Pointer.current.position.ReadValue();
            pressedThisFrame = true;
        }
        else if (!pressedThisFrame && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            touchPos = Mouse.current.position.ReadValue();
            pressedThisFrame = true;
        }

        if (!pressedThisFrame)
        {
            try
            {
                if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
                {
                    touchPos = Input.GetTouch(0).position;
                    pressedThisFrame = true;
                }
                else if (Input.GetMouseButtonDown(0))
                {
                    touchPos = Input.mousePosition;
                    pressedThisFrame = true;
                }
            }
            catch { }
        }

        if (!pressedThisFrame) return;

        if (IsScreenPointInsideButton(touchPos))
        {
            ToggleSwitch();
        }
    }

    private bool IsScreenPointInsideButton(Vector2 screenPos)
    {
        if (buttonRect != null && contextCircuitButton != null && contextCircuitButton.gameObject.activeInHierarchy)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(buttonRect, screenPos, null))
            {
                return true;
            }
        }

        float btnW = Mathf.Min(Screen.width * 0.55f, 240f);
        float btnH = 220f;
        float minX = (Screen.width - btnW) * 0.5f;
        float maxX = minX + btnW;
        float minY = 25f;
        float maxY = minY + btnH;

        return screenPos.x >= minX && screenPos.x <= maxX && screenPos.y >= minY && screenPos.y <= maxY;
    }

    private void AnimateSwitchButtonVisuals(bool switchActive)
    {
        if (toggleAnimTimer > 0f)
        {
            toggleAnimTimer = Mathf.Max(0f, toggleAnimTimer - Time.unscaledDeltaTime);
        }

        float t = Time.unscaledTime;

        if (toggleAnimTimer > 0f)
        {
            float progress = 1f - Mathf.Clamp01(toggleAnimTimer / SwitchToggleAnimDuration);
            float arch = Mathf.Sin(progress * Mathf.PI);

            if (buttonImage != null)
            {
                if (progress > 0.14f && progress < 0.48f && switchMidSprite != null)
                {
                    buttonImage.sprite = switchMidSprite;
                }
                else
                {
                    Sprite targetSprite = switchActive
                        ? (switchOnSprite != null ? switchOnSprite : switchOffSprite)
                        : switchOffSprite;
                    if (targetSprite != null) buttonImage.sprite = targetSprite;
                }
                buttonImage.color = Color.white;
            }

            if (buttonRect != null)
            {
                float startYaw = switchActive ? -9.5f : 9.5f;
                float endYaw = switchActive ? 9.5f : -9.5f;
                float overshootYaw = (switchActive ? 6.5f : -6.5f) * Mathf.Sin(progress * Mathf.PI);
                float yaw = Mathf.Lerp(startYaw, endYaw, progress) + overshootYaw;
                float pitch = 11.0f * arch;
                float roll = (switchActive ? -4.0f : 4.0f) * arch;

                buttonRect.localRotation = Quaternion.Euler(pitch, yaw, roll);

                float pressScale = 1.0f - 0.11f * Mathf.Sin(Mathf.Clamp01(progress * 1.6f) * Mathf.PI)
                                   + 0.06f * Mathf.Sin(Mathf.Clamp01((progress - 0.45f) * 1.8f) * Mathf.PI);
                buttonRect.localScale = new Vector3(pressScale, pressScale, 1f);
                buttonRect.anchoredPosition = baseAnchoredPosition + new Vector2(0f, -8f * arch);
            }
            return;
        }

        if (switchActive)
        {
            if (buttonImage != null)
            {
                Sprite onSpr = switchOnSprite != null ? switchOnSprite : switchOffSprite;
                if (onSpr != null && buttonImage.sprite != onSpr)
                {
                    buttonImage.sprite = onSpr;
                }
                float pulseGlow = 0.96f + 0.04f * Mathf.Sin(t * 4.4f);
                buttonImage.color = new Color(pulseGlow, 1f, pulseGlow, 0.98f);
            }

            if (buttonRect != null)
            {
                Vector2 moveOffset = new Vector2(
                    Mathf.Cos(t * 2.8f) * 3.2f,
                    Mathf.Sin(t * 3.6f) * 6.5f
                );
                buttonRect.anchoredPosition = baseAnchoredPosition + moveOffset;

                float yawY = 8.5f + Mathf.Sin(t * 3.6f) * 3.2f;
                float pitchX = 3.0f + Mathf.Cos(t * 2.8f) * 2.2f;
                float rollZ = -2.0f * Mathf.Sin(t * 2.8f);
                buttonRect.localRotation = Quaternion.Euler(pitchX, yawY, rollZ);

                float scaleX = 1.025f + 0.035f * Mathf.Sin(t * 4.0f);
                float scaleY = 1.025f + 0.035f * Mathf.Cos(t * 4.0f);
                buttonRect.localScale = new Vector3(scaleX, scaleY, 1f);
            }
        }
        else
        {
            if (buttonImage != null)
            {
                if (switchOffSprite != null && buttonImage.sprite != switchOffSprite)
                {
                    buttonImage.sprite = switchOffSprite;
                }
                buttonImage.color = new Color(0.95f, 0.96f, 0.98f, 0.96f);
            }

            if (buttonRect != null)
            {
                Vector2 moveOffset = new Vector2(
                    Mathf.Sin(t * 1.6f) * 2.2f,
                    Mathf.Sin(t * 2.2f) * 5.2f
                );
                buttonRect.anchoredPosition = baseAnchoredPosition + moveOffset;

                float yawY = -8.5f + Mathf.Sin(t * 2.2f) * 2.5f;
                float pitchX = 2.5f + Mathf.Cos(t * 1.8f) * 1.8f;
                float rollZ = 1.6f * Mathf.Sin(t * 1.6f);
                buttonRect.localRotation = Quaternion.Euler(pitchX, yawY, rollZ);

                float scale = 0.985f + 0.028f * Mathf.Sin(t * 2.2f);
                buttonRect.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }

    private void PlaySwitchToggleSound(bool turnedOn)
    {
        if (switchAudioSource == null) return;

        int sampleRate = 44100;
        float duration = 0.11f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float clickFreqA = turnedOn ? 780f : 620f;
        float clickFreqB = turnedOn ? 1180f : 480f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float snap1 = Mathf.Sin(2f * Mathf.PI * clickFreqA * t) * Mathf.Exp(-95f * t);
            float snap2 = 0f;
            if (t >= 0.026f)
            {
                float t2 = t - 0.026f;
                snap2 = Mathf.Sin(2f * Mathf.PI * clickFreqB * t2) * Mathf.Exp(-70f * t2);
            }
            samples[i] = Mathf.Clamp((snap1 * 0.55f + snap2 * 0.65f), -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create(turnedOn ? "SwitchOnClick" : "SwitchOffClick", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        switchAudioSource.PlayOneShot(clip, 0.75f);
    }

    private static void EnsureWorkingEventSystem()
    {
        EventSystem es = EventSystem.current;
        if (es == null) es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            es = esObj.AddComponent<EventSystem>();
        }

        var newInputModule = es.GetComponent<InputSystemUIInputModule>();
        if (newInputModule == null)
        {
            newInputModule = es.gameObject.AddComponent<InputSystemUIInputModule>();
        }
        newInputModule.enabled = true;

        var oldStandalone = es.GetComponent<StandaloneInputModule>();
        if (oldStandalone != null)
        {
            oldStandalone.enabled = false;
        }
    }

    private static bool IsReservedNavigationOrPanelButton(Button candidate)
    {
        if (candidate == null) return true;
        if (candidate.GetComponentInParent<PotentiometerUI>() != null) return true;
        if (candidate.GetComponent<ChallengeManager>() != null) return true;

        ChallengeManager[] managers = UnityEngine.Object.FindObjectsByType<ChallengeManager>(FindObjectsInactive.Include);
        for (int i = 0; i < managers.Length; i++)
        {
            if (managers[i] != null && managers[i].BackButton == candidate)
            {
                return true;
            }
        }

        string btnName = candidate.name;
        return btnName.IndexOf("back", StringComparison.OrdinalIgnoreCase) >= 0 ||
               btnName.IndexOf("voltar", StringComparison.OrdinalIgnoreCase) >= 0 ||
               btnName.IndexOf("menu", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
