using UnityEngine;

public class ConnectorPoint : MonoBehaviour
{
    [HideInInspector] public CircuitComponent owner;
    [HideInInspector] public ConnectorPoint connectedTo;

    void Awake()
    {
        owner = GetComponentInParent<CircuitComponent>();
        if (owner == null)
        {
            Debug.LogError($"ConnectorPoint {name} não encontrou um CircuitComponent no pai!", this);
        }
    }

    public void ConnectTo(ConnectorPoint other)
    {
        if (other == null || other == this) return;
        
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

    void OnDrawGizmos()
    {
        if (connectedTo == null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.15f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.3f);
        }
        else
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.15f);
            Gizmos.DrawLine(transform.position, connectedTo.transform.position);
        }

        if (transform.parent != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(transform.position, transform.parent.position);
        }
    }

    #if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.Label(
            transform.position + Vector3.up * 0.4f, 
            $"{name}\nOwner: {(owner != null ? owner.name : "NULL")}\nConnected: {(connectedTo != null ? connectedTo.name : "NONE")}"
        );
    }
    #endif
}