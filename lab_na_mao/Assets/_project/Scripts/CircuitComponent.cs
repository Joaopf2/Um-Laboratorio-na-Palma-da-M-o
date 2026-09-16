// CircuitComponent.cs (Atualizado)
using System.Collections.Generic;
using UnityEngine;

public enum ComponentType
{
    Battery,
    Wire,
    Resistor,
    Lamp,
    Potentiometer // Novo componente adicionado
}

public class CircuitComponent : MonoBehaviour
{
    public ComponentType type;
    public List<ConnectorPoint> connectors = new List<ConnectorPoint>();

    protected virtual void Awake()
    {
        connectors.Clear();
        connectors.AddRange(GetComponentsInChildren<ConnectorPoint>());
        
        foreach (var c in connectors)
            c.owner = this;
    }
}