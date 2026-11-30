using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla a Bancada de Teste 2D do potenciômetro (Challenge 2): abre/fecha o painel e sincroniza
/// a rotação do knob, o brilho do preview da lâmpada e o mostrador digital (% e Ohms).
/// </summary>
public class PotentiometerUI : MonoBehaviour
{
    public static PotentiometerUI Instance { get; private set; }

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    [Header("Referências de UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private RectTransform knobTransform;
    [SerializeField] private Image ledIntensityImage;
    [SerializeField] private Text valueDisplayText;
    [SerializeField] private Button backButton;
    [SerializeField] private PotentiometerInteraction interactionArea;
    [SerializeField] private PotentiometerAudioController audioController;

    [Header("Cores do Preview da Lâmpada")]
    [SerializeField] private Color ledOffColor = new Color(0.52f, 0.56f, 0.62f, 0.96f);
    [SerializeField] private Color ledMidColor = new Color(1.00f, 0.78f, 0.28f, 1.00f);
    [SerializeField] private Color ledOnColor = new Color(1.00f, 0.96f, 0.48f, 1.00f);

    private Potentiometer activePotentiometer;
    private int lastVibratedStep = -1;

    private CircuitManager CircuitMgr =>
        CircuitManager.Instance != null ? CircuitManager.Instance : FindAnyObjectByType<CircuitManager>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (audioController == null)
        {
            audioController = GetComponent<PotentiometerAudioController>();
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(Close);
            backButton.onClick.AddListener(Close);
        }

        if (interactionArea != null)
        {
            interactionArea.OnAngleChanged += HandleValueChanged;
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (backButton != null) backButton.onClick.RemoveListener(Close);
        if (interactionArea != null) interactionArea.OnAngleChanged -= HandleValueChanged;
    }

    public void Open(Potentiometer target)
    {
        if (target == null) return;

        activePotentiometer = target;
        activePotentiometer.HasInteractedInUI = true;

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
        }

        SetChallengeMenuButtonVisible(false);

        float initialFactor = target.LampIntensityFactor;
        if (interactionArea != null)
        {
            interactionArea.SetCurrentValue(initialFactor);
        }

        lastVibratedStep = Mathf.RoundToInt(initialFactor * 15f);

        if (audioController != null)
        {
            audioController.ResetStep(initialFactor);
            audioController.PlayPanelToggle(1.05f);
        }

        UpdateVisuals(initialFactor);
    }

    public void Close()
    {
        if (!IsOpen) return;

        if (audioController != null)
        {
            audioController.PlayPanelToggle(0.95f);
        }

        MenuHapticFeedback.TriggerVibration(true, 20, 115);

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        SetChallengeMenuButtonVisible(true);

        if (activePotentiometer != null)
        {
            activePotentiometer.HasInteractedInUI = true;
        }

        var cm = CircuitMgr;
        if (cm != null)
        {
            cm.TestCircuit();
            cm.UpdateLampVisuals();
        }

        activePotentiometer = null;
    }

    private void SetChallengeMenuButtonVisible(bool visible)
    {
        ChallengeManager[] managers = FindObjectsByType<ChallengeManager>(FindObjectsInactive.Include);
        for (int i = 0; i < managers.Length; i++)
        {
            if (managers[i] != null && managers[i].BackButton != null && managers[i].BackButton != backButton)
            {
                managers[i].BackButton.gameObject.SetActive(visible);
            }
        }
    }

    private void HandleValueChanged(float normalizedValue)
    {
        if (activePotentiometer == null) return;

        activePotentiometer.SetDialPosition(normalizedValue);
        UpdateVisuals(normalizedValue);

        if (audioController != null)
        {
            audioController.PlayRotaryTick(normalizedValue);
        }

        int currentStep = Mathf.RoundToInt(normalizedValue * 15f);
        if (currentStep != lastVibratedStep)
        {
            lastVibratedStep = currentStep;
            MenuHapticFeedback.TriggerVibration(true, 20, 115);
        }

        var cm = CircuitMgr;
        if (cm != null)
        {
            cm.UpdateLampVisuals();
        }
    }

    private void UpdateVisuals(float value)
    {
        float clamped = Mathf.Clamp01(value);

        if (knobTransform != null)
        {
            knobTransform.localEulerAngles = new Vector3(0f, 0f, -clamped * 360f);
        }

        if (ledIntensityImage != null)
        {
            Color bulbColor = clamped < 0.5f
                ? Color.Lerp(ledOffColor, ledMidColor, clamped * 2f)
                : Color.Lerp(ledMidColor, ledOnColor, (clamped - 0.5f) * 2f);
            ledIntensityImage.color = bulbColor;

            float bulbScale = Mathf.Lerp(0.96f, 1.08f, clamped);
            ledIntensityImage.rectTransform.localScale = new Vector3(bulbScale, bulbScale, 1f);
        }

        // Calcula a resistência em Ohms inversamente proporcional ao brilho (Lei de Ohm)
        if (valueDisplayText != null)
        {
            int pct = Mathf.RoundToInt(clamped * 100f);
            float minOhms = activePotentiometer != null ? activePotentiometer.minResistance : 0f;
            float maxOhms = activePotentiometer != null ? activePotentiometer.maxResistance : 1000f;
            int ohms = Mathf.RoundToInt(Mathf.Lerp(minOhms, maxOhms, 1f - clamped));
            valueDisplayText.color = Color.Lerp(new Color(0.68f, 0.86f, 0.98f, 1f), new Color(1f, 0.92f, 0.32f, 1f), clamped);
            valueDisplayText.text = $"{pct}%  <size=28><color=#94A3B8>|  {ohms} Ω</color></size>";
        }
    }
}
