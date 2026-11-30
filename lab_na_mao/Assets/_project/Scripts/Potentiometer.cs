using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

/// <summary>
/// Representa o componente 3D do potenciômetro com detecção de toque para abrir a bancada 2D
/// e cálculo físico inverso entre resistência em série (Ohms) e brilho da lâmpada (Lei de Ohm: I = V / R).
/// </summary>
[RequireComponent(typeof(Collider))]
public class Potentiometer : CircuitComponent
{
    private static readonly RaycastHit[] s_RaycastHits = new RaycastHit[8];

    [Header("Controle do Cursor e Limites Físicos (Lei de Ohm)")]
    [FormerlySerializedAs("resistanceValue")]
    [Range(0f, 1f)]
    [SerializeField] private float dialPosition = 0.5f;

    public float minResistance = 0f;
    public float maxResistance = 1000f;

    [Header("Feedback Visual no Modelo 3D (Opcional)")]
    [SerializeField] private Transform rotatingShaft;
    [SerializeField] private Vector3 rotationAxis = Vector3.up;
    [SerializeField] private float minRotationAngle = -135f;
    [SerializeField] private float maxRotationAngle = 135f;

    public event Action<float> OnValueChanged;

    public bool HasInteractedInUI { get; set; }

    public float LampIntensityFactor => Mathf.Clamp01(dialPosition);
    public float NormalizedResistance => 1f - Mathf.Clamp01(dialPosition);
    public float CurrentResistanceOhms => Mathf.Lerp(minResistance, maxResistance, NormalizedResistance);
    public float CurrentResistance => CurrentResistanceOhms;

    public float resistanceValue
    {
        get => LampIntensityFactor;
        set => SetDialPosition(value);
    }

    private float lastOpenTime = -10f;
    private MutiplosObjetos cachedTracker;
    private Camera cachedMainCamera;

    protected override void Awake()
    {
        type = ComponentType.Potentiometer;
        base.Awake();
        Update3DVisuals();
    }

    private void OnValidate()
    {
        type = ComponentType.Potentiometer;
        dialPosition = Mathf.Clamp01(dialPosition);
        Update3DVisuals();
    }

    private void Update()
    {
        if (PotentiometerUI.Instance != null && PotentiometerUI.Instance.IsOpen)
            return;

        Vector2 screenPos = Vector2.zero;
        bool tapped = false;

        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.wasPressedThisFrame)
                {
                    screenPos = touches[i].position.ReadValue();
                    tapped = true;
                    break;
                }
            }
        }

        if (!tapped && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            screenPos = Pointer.current.position.ReadValue();
            tapped = true;
        }
        else if (!tapped && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            screenPos = Mouse.current.position.ReadValue();
            tapped = true;
        }

        if (!tapped)
        {
            try
            {
                if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
                {
                    screenPos = Input.GetTouch(0).position;
                    tapped = true;
                }
                else if (Input.GetMouseButtonDown(0))
                {
                    screenPos = Input.mousePosition;
                    tapped = true;
                }
            }
            catch { }
        }

        if (!tapped) return;

        if (cachedTracker == null)
        {
            cachedTracker = FindAnyObjectByType<MutiplosObjetos>();
        }
        if (cachedTracker != null && cachedTracker.IsScreenPointOnActiveContextButton(screenPos))
        {
            return;
        }

        if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
        {
            cachedMainCamera = Camera.main;
        }
        if (cachedMainCamera == null) return;

        Ray ray = cachedMainCamera.ScreenPointToRay(screenPos);
        int hitCount = Physics.RaycastNonAlloc(ray, s_RaycastHits, 10f);
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitT = s_RaycastHits[i].transform;
            if (hitT != null && (hitT == transform || hitT.IsChildOf(transform)))
            {
                OpenUI();
                break;
            }
        }
    }

    public void SetDialPosition(float normalizedConductance)
    {
        dialPosition = Mathf.Clamp01(normalizedConductance);
        HasInteractedInUI = true;
        Update3DVisuals();
        OnValueChanged?.Invoke(dialPosition);
    }

    public void SetResistance(float normalizedValue)
    {
        SetDialPosition(normalizedValue);
    }

    private void Update3DVisuals()
    {
        if (rotatingShaft != null)
        {
            float targetAngle = Mathf.Lerp(minRotationAngle, maxRotationAngle, LampIntensityFactor);
            rotatingShaft.localRotation = Quaternion.AngleAxis(targetAngle, rotationAxis);
        }
    }

    private void OnMouseDown()
    {
        if (PotentiometerUI.Instance != null && PotentiometerUI.Instance.IsOpen)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        OpenUI();
    }

    public void OpenUI()
    {
        if (Time.unscaledTime - lastOpenTime < 0.25f) return;
        lastOpenTime = Time.unscaledTime;

        HasInteractedInUI = true;

        if (PotentiometerUI.Instance != null)
        {
            PotentiometerUI.Instance.Open(this);
        }
    }
}
