using System.Collections.Generic;
using UnityEngine;

public enum ComponentType
{
    Battery,
    Wire,
    Resistor,
    Lamp,
    Potentiometer
}

/// <summary>
/// Classe base para os componentes do circuito elétrico (Bateria, Cabo, Resistor, Lâmpada e Potenciômetro).
/// Mantém o registro estático ActiveComponents e sincroniza seus terminais ConnectorPoint.
/// </summary>
public class CircuitComponent : MonoBehaviour
{
    private static readonly List<CircuitComponent> s_ActiveComponents = new List<CircuitComponent>(16);

    public static IReadOnlyList<CircuitComponent> ActiveComponents => s_ActiveComponents;

    [Header("Tipo do Componente")]
    public ComponentType type;

    [Header("Conectores")]
    public List<ConnectorPoint> connectors = new List<ConnectorPoint>();

    protected virtual void Awake()
    {
        RefreshConnectors();
    }

    protected virtual void OnEnable()
    {
        if (!s_ActiveComponents.Contains(this))
        {
            s_ActiveComponents.Add(this);
        }
    }

    public void RefreshConnectors()
    {
        connectors.Clear();
        connectors.AddRange(GetComponentsInChildren<ConnectorPoint>(true));

        for (int i = 0; i < connectors.Count; i++)
        {
            var connector = connectors[i];
            if (connector != null)
            {
                connector.owner = this;
            }
        }
    }

    protected virtual void OnDisable()
    {
        s_ActiveComponents.Remove(this);

        if (connectors == null) return;
        for (int i = 0; i < connectors.Count; i++)
        {
            if (connectors[i] != null)
            {
                connectors[i].Disconnect();
            }
        }
    }

    protected virtual void OnDestroy()
    {
        s_ActiveComponents.Remove(this);

        if (connectors == null) return;
        for (int i = 0; i < connectors.Count; i++)
        {
            if (connectors[i] != null)
            {
                connectors[i].Disconnect();
            }
        }
    }
}
