using System;
using System.Collections.Generic;
using UnityEngine;

public enum TerminalPolarity
{
    Neutral = 0,
    Positive = 1,
    Negative = -1
}

/// <summary>
/// Chave estrutural imutável (Zero-GC) para identificar pares únicos de componentes ou conectores.
/// </summary>
public readonly struct EntityPairKey : IEquatable<EntityPairKey>
{
    public readonly ulong Min;
    public readonly ulong Max;

    public EntityPairKey(ulong a, ulong b)
    {
        if (a < b)
        {
            Min = a;
            Max = b;
        }
        else
        {
            Min = b;
            Max = a;
        }
    }

    public bool Equals(EntityPairKey other) => Min == other.Min && Max == other.Max;
    public override bool Equals(object obj) => obj is EntityPairKey other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Min, Max);
}

/// <summary>
/// Representa um terminal de conexão elétrica em uma das bordas do cartão físico,
/// gerenciando pareamento bidirecional e polaridade (+ / - / Neutro).
/// </summary>
public class ConnectorPoint : MonoBehaviour
{
    private static readonly List<ConnectorPoint> s_ActivePoints = new List<ConnectorPoint>(32);

    public static IReadOnlyList<ConnectorPoint> ActivePoints => s_ActivePoints;

    [HideInInspector] public CircuitComponent owner;
    [HideInInspector] public ConnectorPoint connectedTo;

    public TerminalPolarity polarity = TerminalPolarity.Neutral;

    public TerminalPolarity EffectivePolarity
    {
        get
        {
            if (polarity != TerminalPolarity.Neutral) return polarity;
            if (string.IsNullOrEmpty(name)) return TerminalPolarity.Neutral;

            string n = name.ToLowerInvariant();
            if (n.Contains("pos") || n.Contains("+")) return TerminalPolarity.Positive;
            if (n.Contains("neg") || n.Contains("-")) return TerminalPolarity.Negative;
            return TerminalPolarity.Neutral;
        }
    }

    public CircuitComponent Owner
    {
        get
        {
            if (owner == null)
            {
                owner = GetComponentInParent<CircuitComponent>(true);
            }
            return owner;
        }
        set => owner = value;
    }

    private void Awake()
    {
        if (owner == null)
        {
            owner = GetComponentInParent<CircuitComponent>(true);
        }
    }

    private void OnEnable()
    {
        if (!s_ActivePoints.Contains(this))
        {
            s_ActivePoints.Add(this);
        }
    }

    private void OnDisable()
    {
        s_ActivePoints.Remove(this);
        Disconnect();
    }

    private void OnDestroy()
    {
        s_ActivePoints.Remove(this);
        Disconnect();
    }

    // Estabelece conexão bidirecional e limpa vínculos anteriores em ambos os lados
    public void ConnectTo(ConnectorPoint other)
    {
        if (other == null || other == this) return;

        if (connectedTo != null && connectedTo != other)
        {
            connectedTo.connectedTo = null;
        }

        if (other.connectedTo != null && other.connectedTo != this)
        {
            other.connectedTo.connectedTo = null;
        }

        connectedTo = other;
        other.connectedTo = this;
    }

    public void Disconnect()
    {
        if (connectedTo != null)
        {
            connectedTo.connectedTo = null;
            connectedTo = null;
        }
    }

    public string GetSideDescription()
    {
        string n = name.ToLowerInvariant();
        if (n.Contains("esq") || n.Contains("left")) return "Lateral Esquerdo";
        if (n.Contains("dir") || n.Contains("right")) return "Lateral Direito";
        if (n.Contains("sup") || n.Contains("top")) return "Superior";
        if (n.Contains("inf") || n.Contains("bot")) return "Inferior";
        if (EffectivePolarity == TerminalPolarity.Positive) return "Polo Positivo (+)";
        if (EffectivePolarity == TerminalPolarity.Negative) return "Polo Negativo (-)";
        return name;
    }

    private void OnDrawGizmos()
    {
        if (connectedTo == null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.05f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.1f);
        }
        else
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.05f);
            Gizmos.DrawLine(transform.position, connectedTo.transform.position);
        }

        if (transform.parent != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(transform.position, transform.parent.position);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        string ownerName = Owner != null ? Owner.name : "NULL";
        string connName = connectedTo != null ? connectedTo.name : "NONE";

        UnityEditor.Handles.Label(
            transform.position + Vector3.up * 0.15f,
            $"{name} ({EffectivePolarity})\nOwner: {ownerName}\nConnected: {connName}"
        );
    }
#endif
}
