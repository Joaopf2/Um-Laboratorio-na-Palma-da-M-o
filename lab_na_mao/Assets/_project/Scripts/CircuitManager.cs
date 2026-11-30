using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerencia o circuito elétrico: pareamento automático entre terminais próximos, validação de malha fechada
/// via DFS entre polos opostos da bateria (+ -> -) e controle de brilho das lâmpadas via MaterialPropertyBlock.
/// </summary>
public class CircuitManager : MonoBehaviour
{
    public static CircuitManager Instance { get; private set; }

    private static readonly int ColorPropId = Shader.PropertyToID("_Color");
    private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorPropId = Shader.PropertyToID("_EmissionColor");

    [Header("Configurações do Circuito")]
    public float connectionRadius = 0.5f;
    public Material lampOnMaterial;
    [SerializeField] private Material lampOffMaterial;

    private readonly Dictionary<MeshRenderer, Material> originalLampMaterials = new Dictionary<MeshRenderer, Material>();
    private readonly Dictionary<CircuitComponent, MeshRenderer[]> lampBulbRenderersCache = new Dictionary<CircuitComponent, MeshRenderer[]>();
    private readonly Dictionary<MeshRenderer, bool> lampRendererIsOnState = new Dictionary<MeshRenderer, bool>();
    private readonly List<CircuitComponent> activeCircuitPath = new List<CircuitComponent>(8);
    private readonly List<CircuitComponent> dfsTempPath = new List<CircuitComponent>(8);
    private readonly List<ConnectorPoint> connectedBatteryPoints = new List<ConnectorPoint>(8);
    private readonly HashSet<ConnectorPoint> dfsVisited = new HashSet<ConnectorPoint>(16);
    private readonly List<ConnectionCandidate> connectionCandidates = new List<ConnectionCandidate>(32);
    private readonly HashSet<EntityPairKey> connectedComponentPairs = new HashSet<EntityPairKey>(16);
    private MaterialPropertyBlock lampPropBlock;

    private bool isCircuitComplete;
    private bool isCircuitSwitchPowered = true;

    public bool IsCircuitCompleteStatus => isCircuitComplete;
    public bool IsCircuitSwitchPowered => isCircuitSwitchPowered;
    public IReadOnlyList<CircuitComponent> ActiveCircuitPath => activeCircuitPath;
    public string LastDiagnosticHint { get; private set; } = string.Empty;

    public static event Action<bool, float> OnCircuitEvaluated;

    public void SetCircuitSwitchPowered(bool powered)
    {
        isCircuitSwitchPowered = powered;
        TestCircuit();
    }

    public void SetCircuitSwitchPowered(bool powered, bool _)
    {
        SetCircuitSwitchPowered(powered);
    }

    private struct ConnectionCandidate
    {
        public ConnectorPoint PointA;
        public ConnectorPoint PointB;
        public float Distance;
        public float SortScore;
    }

    private static bool AreOppositeCardSides(string nameA, string nameB)
    {
        if (string.IsNullOrEmpty(nameA) || string.IsNullOrEmpty(nameB)) return false;

        bool aLeft = nameA.IndexOf("esquerdo", StringComparison.OrdinalIgnoreCase) >= 0;
        bool aRight = nameA.IndexOf("direito", StringComparison.OrdinalIgnoreCase) >= 0;
        bool aTop = nameA.IndexOf("superior", StringComparison.OrdinalIgnoreCase) >= 0;
        bool aBottom = nameA.IndexOf("inferior", StringComparison.OrdinalIgnoreCase) >= 0;

        bool bLeft = nameB.IndexOf("esquerdo", StringComparison.OrdinalIgnoreCase) >= 0;
        bool bRight = nameB.IndexOf("direito", StringComparison.OrdinalIgnoreCase) >= 0;
        bool bTop = nameB.IndexOf("superior", StringComparison.OrdinalIgnoreCase) >= 0;
        bool bBottom = nameB.IndexOf("inferior", StringComparison.OrdinalIgnoreCase) >= 0;

        return (aLeft && bRight) || (aRight && bLeft) || (aTop && bBottom) || (aBottom && bTop);
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Debug.LogWarning("[CircuitManager] Mais de uma instância ativa detectada na cena.", this);
        }

        lampPropBlock = new MaterialPropertyBlock();
        EnsureFeedbackSystems();
    }

    private void EnsureFeedbackSystems()
    {
        if (GetComponent<CircuitVisualizer>() == null)
        {
            gameObject.AddComponent<CircuitVisualizer>();
        }
        if (GetComponent<TEAFeedbackManager>() == null)
        {
            gameObject.AddComponent<TEAFeedbackManager>();
        }
    }

    private void Start()
    {
        CacheSceneLampMaterials();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void CacheSceneLampMaterials()
    {
        var allComponents = CircuitComponent.ActiveComponents;
        for (int i = 0; i < allComponents.Count; i++)
        {
            var comp = allComponents[i];
            if (comp != null && comp.type == ComponentType.Lamp)
            {
                GetOrCacheLampBulbRenderers(comp);
            }
        }
    }

    private MeshRenderer[] GetOrCacheLampBulbRenderers(CircuitComponent lampComp)
    {
        if (lampComp == null) return Array.Empty<MeshRenderer>();

        if (lampBulbRenderersCache.TryGetValue(lampComp, out MeshRenderer[] cached) && cached != null)
        {
            return cached;
        }

        MeshRenderer[] allRenderers = lampComp.GetComponentsInChildren<MeshRenderer>(true);
        List<MeshRenderer> bulbList = new List<MeshRenderer>(allRenderers.Length);

        for (int i = 0; i < allRenderers.Length; i++)
        {
            MeshRenderer r = allRenderers[i];
            if (r == null) continue;
            if (r.GetComponent<ConnectorPoint>() != null) continue;
            if (IsLampBaseMesh(r.gameObject.name)) continue;

            bulbList.Add(r);
            if (!originalLampMaterials.ContainsKey(r))
            {
                originalLampMaterials[r] = r.sharedMaterial;
            }
        }

        MeshRenderer[] result = bulbList.ToArray();
        lampBulbRenderersCache[lampComp] = result;
        return result;
    }

    public CircuitComponent FindComponentOfType(ComponentType targetType)
    {
        var allComponents = CircuitComponent.ActiveComponents;
        for (int i = 0; i < allComponents.Count; i++)
        {
            var comp = allComponents[i];
            if (comp != null && comp.gameObject.activeInHierarchy && comp.type == targetType)
            {
                return comp;
            }
        }
        return null;
    }

    public void DisconnectAll()
    {
        var allPoints = ConnectorPoint.ActivePoints;
        for (int i = 0; i < allPoints.Count; i++)
        {
            var point = allPoints[i];
            if (point != null)
            {
                point.Disconnect();
            }
        }
    }

    // Conecta pares de terminais dentro do connectionRadius, priorizando lados opostos frente a frente na grade 2x2
    public void FindAndConnectAll()
    {
        DisconnectAll();

        var allPoints = ConnectorPoint.ActivePoints;
        if (allPoints == null || allPoints.Count < 2) return;

        connectionCandidates.Clear();

        for (int i = 0; i < allPoints.Count; i++)
        {
            ConnectorPoint p1 = allPoints[i];
            if (p1 == null || !p1.gameObject.activeInHierarchy) continue;

            for (int j = i + 1; j < allPoints.Count; j++)
            {
                ConnectorPoint p2 = allPoints[j];
                if (p2 == null || !p2.gameObject.activeInHierarchy) continue;
                if (p1.Owner != null && p2.Owner != null && p1.Owner == p2.Owner) continue;

                Vector3 diff = p1.transform.position - p2.transform.position;
                float dist = Mathf.Sqrt(diff.x * diff.x + diff.z * diff.z + (diff.y * diff.y * 0.15f));

                if (dist <= connectionRadius)
                {
                    bool oppositeSides = AreOppositeCardSides(p1.name, p2.name);
                    float sortScore = oppositeSides ? (dist * 0.6f) : (dist * 1.25f);

                    connectionCandidates.Add(new ConnectionCandidate
                    {
                        PointA = p1,
                        PointB = p2,
                        Distance = dist,
                        SortScore = sortScore
                    });
                }
            }
        }

        connectionCandidates.Sort((a, b) => a.SortScore.CompareTo(b.SortScore));
        connectedComponentPairs.Clear();

        for (int i = 0; i < connectionCandidates.Count; i++)
        {
            var candidate = connectionCandidates[i];
            if (candidate.PointA.connectedTo == null && candidate.PointB.connectedTo == null)
            {
                CircuitComponent ownerA = candidate.PointA.Owner;
                CircuitComponent ownerB = candidate.PointB.Owner;

                if (ownerA != null && ownerB != null)
                {
                    ulong idA = EntityId.ToULong(ownerA.GetEntityId());
                    ulong idB = EntityId.ToULong(ownerB.GetEntityId());
                    EntityPairKey pairKey = new EntityPairKey(idA, idB);

                    if (connectedComponentPairs.Contains(pairKey)) continue;
                    connectedComponentPairs.Add(pairKey);
                }

                candidate.PointA.ConnectTo(candidate.PointB);
            }
        }
    }

    private ConnectorPoint activeResistorEntry;
    private ConnectorPoint activeResistorExit;
    private ConnectorPoint activePotentiometerEntry;
    private ConnectorPoint activePotentiometerExit;
    private ConnectorPoint activeLampEntry;
    private ConnectorPoint activeLampExit;

    public ConnectorPoint ActiveResistorEntry => activeResistorEntry;
    public ConnectorPoint ActiveResistorExit => activeResistorExit;
    public ConnectorPoint ActivePotentiometerEntry => activePotentiometerEntry;
    public ConnectorPoint ActivePotentiometerExit => activePotentiometerExit;
    public ConnectorPoint ActiveLampEntry => activeLampEntry;
    public ConnectorPoint ActiveLampExit => activeLampExit;

    public bool IsCircuitComplete()
    {
        return IsCircuitComplete(out _);
    }

    // Valida se as 4 cartas formam um ciclo fechado saindo de um polo Positivo (+) e retornando a um Negativo (-) da Bateria
    public bool IsCircuitComplete(out List<CircuitComponent> componentsInPath)
    {
        dfsTempPath.Clear();
        componentsInPath = dfsTempPath;
        LastDiagnosticHint = string.Empty;

        activeResistorEntry = null;
        activeResistorExit = null;
        activePotentiometerEntry = null;
        activePotentiometerExit = null;
        activeLampEntry = null;
        activeLampExit = null;

        CircuitComponent battery = FindComponentOfType(ComponentType.Battery);
        if (battery == null || battery.connectors == null || battery.connectors.Count < 2)
        {
            LastDiagnosticHint = "Coloque a carta da Bateria na mesa para alimentar o circuito.";
            return false;
        }

        connectedBatteryPoints.Clear();
        bool hasPositiveConnected = false;
        bool hasNegativeConnected = false;

        for (int i = 0; i < battery.connectors.Count; i++)
        {
            var c = battery.connectors[i];
            if (c != null && c.connectedTo != null)
            {
                connectedBatteryPoints.Add(c);
                TerminalPolarity pol = c.EffectivePolarity;
                if (pol == TerminalPolarity.Positive) hasPositiveConnected = true;
                else if (pol == TerminalPolarity.Negative) hasNegativeConnected = true;
            }
        }

        if (connectedBatteryPoints.Count < 2)
        {
            LastDiagnosticHint = "Interruptor LIGADO! Aproxime os conectores que ainda estao brancos.";
            return false;
        }

        if (!hasPositiveConnected || !hasNegativeConnected)
        {
            LastDiagnosticHint = "Conecte um terminal Positivo (+ laranja) e um Negativo (- azul) da Bateria!";
            return false;
        }

        CircuitComponent resistorInScene = FindComponentOfType(ComponentType.Resistor);
        bool requireResistor = resistorInScene != null && resistorInScene.gameObject.activeInHierarchy;

        CircuitComponent potentiometerInScene = FindComponentOfType(ComponentType.Potentiometer);
        bool requirePotentiometer = potentiometerInScene != null && potentiometerInScene.gameObject.activeInHierarchy;

        for (int i = 0; i < connectedBatteryPoints.Count; i++)
        {
            ConnectorPoint startPole = connectedBatteryPoints[i];
            if (startPole.EffectivePolarity != TerminalPolarity.Positive || startPole.connectedTo == null)
                continue;

            for (int j = 0; j < connectedBatteryPoints.Count; j++)
            {
                if (i == j) continue;

                ConnectorPoint returnPole = connectedBatteryPoints[j];
                if (returnPole.EffectivePolarity != TerminalPolarity.Negative || returnPole.connectedTo == null)
                    continue;

                dfsTempPath.Clear();
                activeResistorEntry = null;
                activeResistorExit = null;
                activePotentiometerEntry = null;
                activePotentiometerExit = null;
                activeLampEntry = null;
                activeLampExit = null;

                dfsVisited.Clear();
                dfsVisited.Add(startPole);
                dfsTempPath.Add(battery);

                bool circuitClosed = DFS(startPole.connectedTo, returnPole, dfsVisited, dfsTempPath, 1);
                if (!circuitClosed) continue;

                bool hasLamp = false;
                for (int k = 0; k < dfsTempPath.Count; k++)
                {
                    if (dfsTempPath[k] != null && dfsTempPath[k].type == ComponentType.Lamp)
                    {
                        hasLamp = true;
                        break;
                    }
                }

                bool lampValid = hasLamp && activeLampEntry != null && activeLampExit != null && activeLampEntry != activeLampExit;

                bool resistorValid = true;
                if (requireResistor)
                {
                    resistorValid = dfsTempPath.Contains(resistorInScene) &&
                                    activeResistorEntry != null &&
                                    activeResistorExit != null &&
                                    activeResistorEntry != activeResistorExit;
                }

                bool potentiometerValid = true;
                if (requirePotentiometer)
                {
                    potentiometerValid = dfsTempPath.Contains(potentiometerInScene) &&
                                         activePotentiometerEntry != null &&
                                         activePotentiometerExit != null &&
                                         activePotentiometerEntry != activePotentiometerExit;
                }

                if (circuitClosed && lampValid && resistorValid && potentiometerValid)
                {
                    LastDiagnosticHint = string.Empty;
                    return true;
                }
            }
        }

        LastDiagnosticHint = "Interruptor LIGADO! Aproxime os conectores que ainda estao brancos.";
        return false;
    }

    private bool DFS(ConnectorPoint currentPoint, ConnectorPoint target, HashSet<ConnectorPoint> visited, List<CircuitComponent> pathComponents, int depth)
    {
        const int MAX_DEPTH = 50;
        if (depth > MAX_DEPTH || currentPoint == null) return false;
        if (currentPoint == target) return true;
        if (visited.Contains(currentPoint)) return false;

        CircuitComponent currentComp = currentPoint.Owner;
        if (currentComp != null && currentComp.type == ComponentType.Battery) return false;

        visited.Add(currentPoint);

        bool addedComponent = false;
        if (currentComp != null && !pathComponents.Contains(currentComp))
        {
            pathComponents.Add(currentComp);
            addedComponent = true;
        }

        if (currentComp != null && currentComp.connectors != null)
        {
            for (int i = 0; i < currentComp.connectors.Count; i++)
            {
                var internalConn = currentComp.connectors[i];
                if (internalConn == null || internalConn == currentPoint) continue;
                if (internalConn.connectedTo == null) continue;
                if (visited.Contains(internalConn)) continue;

                visited.Add(internalConn);

                if (currentComp.type == ComponentType.Resistor)
                {
                    activeResistorEntry = currentPoint;
                    activeResistorExit = internalConn;
                }
                else if (currentComp.type == ComponentType.Potentiometer)
                {
                    activePotentiometerEntry = currentPoint;
                    activePotentiometerExit = internalConn;
                }
                else if (currentComp.type == ComponentType.Lamp)
                {
                    activeLampEntry = currentPoint;
                    activeLampExit = internalConn;
                }

                if (DFS(internalConn.connectedTo, target, visited, pathComponents, depth + 1))
                {
                    return true;
                }

                if (currentComp.type == ComponentType.Resistor)
                {
                    activeResistorEntry = null;
                    activeResistorExit = null;
                }
                else if (currentComp.type == ComponentType.Potentiometer)
                {
                    activePotentiometerEntry = null;
                    activePotentiometerExit = null;
                }
                else if (currentComp.type == ComponentType.Lamp)
                {
                    activeLampEntry = null;
                    activeLampExit = null;
                }

                visited.Remove(internalConn);
            }
        }

        visited.Remove(currentPoint);
        if (addedComponent && currentComp != null)
        {
            pathComponents.Remove(currentComp);
        }

        return false;
    }

    public Potentiometer GetActivePotentiometerInCircuit()
    {
        for (int i = 0; i < activeCircuitPath.Count; i++)
        {
            if (activeCircuitPath[i] is Potentiometer potInPath)
                return potInPath;
        }

        return FindComponentOfType(ComponentType.Potentiometer) as Potentiometer;
    }

    public void UpdateLampVisuals()
    {
        if (!isCircuitSwitchPowered || !isCircuitComplete)
        {
            ApplyLampIntensityToActivePath(0f);
            return;
        }

        Potentiometer pot = GetActivePotentiometerInCircuit();
        float intensity = (pot != null) ? pot.LampIntensityFactor : 1f;
        ApplyLampIntensityToActivePath(intensity);
    }

    private void ApplyLampIntensityToActivePath(float intensity)
    {
        var allComponents = CircuitComponent.ActiveComponents;
        for (int i = 0; i < allComponents.Count; i++)
        {
            var comp = allComponents[i];
            if (comp != null && comp.type == ComponentType.Lamp)
            {
                if (isCircuitComplete && activeCircuitPath.Contains(comp) && intensity > 0.01f)
                {
                    TurnLampOn(comp, intensity);
                }
                else
                {
                    TurnLampOff(comp);
                }
            }
        }
    }

    private static bool IsLampBaseMesh(string objName)
    {
        if (string.IsNullOrEmpty(objName)) return false;
        return objName.Equals("Cube", StringComparison.OrdinalIgnoreCase) ||
               objName.Equals("Bottom", StringComparison.OrdinalIgnoreCase) ||
               objName.Equals("Helix", StringComparison.OrdinalIgnoreCase);
    }

    private void TurnLampOn(CircuitComponent lampComp, float intensity)
    {
        if (lampPropBlock == null) lampPropBlock = new MaterialPropertyBlock();

        float clampedIntensity = Mathf.Clamp01(intensity);
        Color dimBulbColor = new Color(0.38f, 0.35f, 0.12f, 1f);
        Color fullBulbColor = new Color(1f, 0.95f, 0.05f, 1f);
        Color targetBulbColor = Color.Lerp(dimBulbColor, fullBulbColor, clampedIntensity);
        float emissionStrength = Mathf.Lerp(0.15f, 3.5f, clampedIntensity);
        Color targetEmission = new Color(0.95f, 1f, 0.1f, 1f) * emissionStrength;

        MeshRenderer[] renderers = GetOrCacheLampBulbRenderers(lampComp);
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer renderer = renderers[i];
            if (renderer == null) continue;

            if (!lampRendererIsOnState.TryGetValue(renderer, out bool wasOn) || !wasOn)
            {
                if (lampOnMaterial != null)
                {
                    lampOnMaterial.EnableKeyword("_EMISSION");
                    renderer.sharedMaterial = lampOnMaterial;
                }
                else if (renderer.sharedMaterial != null)
                {
                    renderer.sharedMaterial.EnableKeyword("_EMISSION");
                }
                lampRendererIsOnState[renderer] = true;
            }

            renderer.GetPropertyBlock(lampPropBlock);
            lampPropBlock.SetColor(ColorPropId, targetBulbColor);
            lampPropBlock.SetColor(BaseColorPropId, targetBulbColor);
            lampPropBlock.SetColor(EmissionColorPropId, targetEmission);
            renderer.SetPropertyBlock(lampPropBlock);
        }

        var lightComponent = lampComp.GetComponentInChildren<Light>(true);
        if (lightComponent == null)
        {
            GameObject lightGo = new GameObject("LampPointLight");
            lightGo.transform.SetParent(lampComp.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            lightComponent = lightGo.AddComponent<Light>();
            lightComponent.type = LightType.Point;
            lightComponent.color = new Color(1f, 0.92f, 0.2f);
            lightComponent.range = 0.25f;
        }

        lightComponent.enabled = true;
        lightComponent.intensity = clampedIntensity * 3.0f;
    }

    private void TurnLampOff(CircuitComponent lampComp)
    {
        if (lampPropBlock == null) lampPropBlock = new MaterialPropertyBlock();

        MeshRenderer[] renderers = GetOrCacheLampBulbRenderers(lampComp);
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer renderer = renderers[i];
            if (renderer == null) continue;

            if (!lampRendererIsOnState.TryGetValue(renderer, out bool wasOn) || wasOn)
            {
                if (lampOffMaterial != null)
                {
                    renderer.sharedMaterial = lampOffMaterial;
                }
                else if (originalLampMaterials.TryGetValue(renderer, out Material originalMat) && originalMat != null)
                {
                    renderer.sharedMaterial = originalMat;
                }
                lampRendererIsOnState[renderer] = false;
            }

            lampPropBlock.Clear();
            renderer.SetPropertyBlock(lampPropBlock);
        }

        var lightComponent = lampComp.GetComponentInChildren<Light>(true);
        if (lightComponent != null)
        {
            lightComponent.enabled = false;
        }
    }

    public void TestCircuit()
    {
        FindAndConnectAll();

        if (!isCircuitSwitchPowered)
        {
            isCircuitComplete = false;
            activeCircuitPath.Clear();
            ApplyLampIntensityToActivePath(0f);
            OnCircuitEvaluated?.Invoke(false, 0f);
            return;
        }

        isCircuitComplete = IsCircuitComplete(out List<CircuitComponent> path);
        activeCircuitPath.Clear();
        if (isCircuitComplete && path != null)
        {
            activeCircuitPath.AddRange(path);
        }

        Potentiometer pot = isCircuitComplete ? GetActivePotentiometerInCircuit() : null;
        float intensity = isCircuitComplete ? ((pot != null) ? pot.LampIntensityFactor : 1f) : 0f;

        ApplyLampIntensityToActivePath(intensity);
        OnCircuitEvaluated?.Invoke(isCircuitComplete, intensity);
    }
}
