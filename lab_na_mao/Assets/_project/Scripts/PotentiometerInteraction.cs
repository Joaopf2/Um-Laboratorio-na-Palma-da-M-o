using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Captura o toque e arraste circular sobre o dial 2D do potenciômetro, convertendo a posição
/// angular 0 a 360 no sentido horário em valor normalizado 0.0 a 1.0 com proteção anti-salto na costura.
/// </summary>
public class PotentiometerInteraction : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public event Action<float> OnAngleChanged;

    [Header("Configurações")]
    [SerializeField] private bool preventSeamJump = true;

    private RectTransform rectTransform;
    private Canvas parentCanvas;
    private float lastNormalizedValue = 0.5f;
    private bool isDirectDragging;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        isDirectDragging = false;
    }

    public void SetCurrentValue(float normalizedValue)
    {
        lastNormalizedValue = Mathf.Clamp01(normalizedValue);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData != null) ProcessScreenPosition(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData != null) ProcessScreenPosition(eventData.position);
    }

    private void Update()
    {
        if (rectTransform == null) return;

        Vector2 screenPos = Vector2.zero;
        bool pressedThisFrame = false;
        bool isPressed = false;

        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.isPressed)
                {
                    screenPos = touches[i].position.ReadValue();
                    isPressed = true;
                    pressedThisFrame = touches[i].press.wasPressedThisFrame;
                    break;
                }
            }
        }

        if (!isPressed && Pointer.current != null && Pointer.current.press.isPressed)
        {
            screenPos = Pointer.current.position.ReadValue();
            isPressed = true;
            pressedThisFrame = Pointer.current.press.wasPressedThisFrame;
        }
        else if (!isPressed && Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            screenPos = Mouse.current.position.ReadValue();
            isPressed = true;
            pressedThisFrame = Mouse.current.leftButton.wasPressedThisFrame;
        }

        if (!isPressed)
        {
            isDirectDragging = false;
            return;
        }

        if (pressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPos, null))
        {
            isDirectDragging = true;
        }

        if (isDirectDragging)
        {
            ProcessScreenPosition(screenPos);
        }
    }

    private void ProcessScreenPosition(Vector2 screenPosition)
    {
        if (rectTransform == null) return;

        Camera cam = null;
        if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            cam = parentCanvas.worldCamera != null ? parentCanvas.worldCamera : Camera.main;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, cam, out Vector2 localPoint))
            return;

        if (localPoint.sqrMagnitude < 50f)
            return;

        // Converte coordenadas locais em ângulo horário (0° no topo +Y, crescendo no sentido horário)
        float angle = Mathf.Atan2(localPoint.x, localPoint.y) * Mathf.Rad2Deg;
        if (angle < 0f)
        {
            angle += 360f;
        }

        float normalized = Mathf.Clamp01(angle / 360f);

        // Trava nos extremos (0% ou 100%) ao cruzar a linha superior de transição 0°/360°
        if (preventSeamJump)
        {
            if (lastNormalizedValue < 0.2f && normalized > 0.8f)
            {
                normalized = 0f;
            }
            else if (lastNormalizedValue > 0.8f && normalized < 0.2f)
            {
                normalized = 1f;
            }
        }

        lastNormalizedValue = normalized;
        OnAngleChanged?.Invoke(normalized);
    }
}
