// Potentiometer.cs
using System;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Potentiometer : CircuitComponent
{
    [Header("Valores de Resistência")]
    [Range(0f, 1f)] 
    public float resistanceValue = 0.5f; // 0.0 (0%) a 1.0 (100%)
    public float minResistance = 0f;
    public float maxResistance = 1000f;

    public event Action<float> OnValueChanged;

    public float CurrentResistance => Mathf.Lerp(minResistance, maxResistance, resistanceValue);

    protected override void Awake()
    {
        type = ComponentType.Potentiometer;
        base.Awake();
    }

    public void SetResistance(float normalizedValue)
    {
        resistanceValue = Mathf.Clamp01(normalizedValue);
        OnValueChanged?.Invoke(resistanceValue);
    }

    private void OnMouseDown()
    {
        // Abre a interface 2D passando a referência desta instância
        if (PotentiometerUI.Instance != null)
        {
            PotentiometerUI.Instance.Open(this);
        }
    }
}