using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class PotentiometerInteraction : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public event Action<float> OnAngleChanged;

    [Header("Configuração de Ângulo")]
    [Tooltip("Arco total em graus para ir de 0 a 100%. Padrão industrial: 270°")]
    public float totalRotationAngle = 270f;

    private RectTransform rectTransform;
    private Canvas parentCanvas;
    private float previousAngle;
    private float currentValue = 0.5f;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
    }

    /// <summary>
    /// Sincroniza o valor inicial com o potenciômetro antes do usuário tocar.
    /// </summary>
    public void SetCurrentValue(float value)
    {
        currentValue = Mathf.Clamp01(value);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        previousAngle = CalculatePointerAngle(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        float currentTouchAngle = CalculatePointerAngle(eventData.position);

        // Calcula a menor diferença angular entre o quadro anterior e o atual (-180° a +180°)
        float deltaAngle = Mathf.DeltaAngle(previousAngle, currentTouchAngle);

        // Sentido horário (esquerda -> direita): deltaAngle negativo no plano cartesiano
        // Invertemos o sinal para somar positivamente ao valor
        float deltaNormalized = -deltaAngle / totalRotationAngle;

        // Trava estritamente entre 0.0 (0%) e 1.0 (100%)
        currentValue = Mathf.Clamp01(currentValue + deltaNormalized);

        previousAngle = currentTouchAngle;

        OnAngleChanged?.Invoke(currentValue);
    }

    private float CalculatePointerAngle(Vector2 screenPosition)
    {
        Camera cam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? parentCanvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, cam, out Vector2 localPoint))
        {
            return Mathf.Atan2(localPoint.y, localPoint.x) * Mathf.Rad2Deg;
        }

        return 0f;
    }
}