// PotentiometerUI.cs
using UnityEngine;
using UnityEngine.UI;

public class PotentiometerUI : MonoBehaviour
{
    public static PotentiometerUI Instance { get; private set; }

    [Header("Referências de UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private RectTransform knobTransform;
    [SerializeField] private Image ledIntensityImage;
    [SerializeField] private Text valueDisplayText;
    [SerializeField] private Button backButton;
    [SerializeField] private PotentiometerInteraction interactionArea;

    [Header("Cores do LED da UI")]
    [SerializeField] private Color ledOffColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color ledOnColor = Color.yellow;

    private Potentiometer activePotentiometer;
    private CircuitManager circuitManager;
   

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        circuitManager = FindObjectOfType<CircuitManager>();

        if (backButton != null)
            backButton.onClick.AddListener(Close);

        if (interactionArea != null)
            interactionArea.OnAngleChanged += HandleValueChanged;

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (interactionArea != null)
            interactionArea.OnAngleChanged -= HandleValueChanged;
    }

    public void Open(Potentiometer target)
    {
        activePotentiometer = target;
        panelRoot.SetActive(true);

        // Sincroniza o ponto de partida do script de toque
        if (interactionArea != null)
        {
            interactionArea.SetCurrentValue(activePotentiometer.resistanceValue);
        }

        UpdateVisuals(activePotentiometer.resistanceValue);
    }

    public void Close()
    {
        panelRoot.SetActive(false);

        if (circuitManager != null)
        {
            circuitManager.TestCircuit();
        }

        activePotentiometer = null;
    }

    private void HandleValueChanged(float normalizedValue)
    {
        if (activePotentiometer == null) return;

        activePotentiometer.SetResistance(normalizedValue);
        UpdateVisuals(normalizedValue);

        // Feedback háptico leve em dispositivos móveis
        #if UNITY_ANDROID || UNITY_IOS
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Moved)
            Handheld.Vibrate();
        #endif
    }

        private void UpdateVisuals(float value)
    {
        // Limita o arco visual entre +135° (esquerda/mínimo) e -135° (direita/máximo)
        if (knobTransform != null)
        {
            float startAngle = 135f;
            float endAngle = -135f;
            float currentAngle = Mathf.Lerp(startAngle, endAngle, value);
            knobTransform.localEulerAngles = new Vector3(0f, 0f, currentAngle);
        }

        if (ledIntensityImage != null)
        {
            ledIntensityImage.color = Color.Lerp(ledOffColor, ledOnColor, value);
        }

        if (valueDisplayText != null)
        {
            valueDisplayText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }
    }
}