using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Renderiza os feixes visuais de conexão entre terminais (LineRenderer em pool) e anima o fluxo de corrente elétrica.
/// </summary>
[RequireComponent(typeof(CircuitManager))]
public class CircuitVisualizer : MonoBehaviour
{
    public static CircuitVisualizer Instance { get; private set; }

    [Header("Estilo Visual dos Feixes de Energia")]
    [SerializeField] private Material energyBeamMaterial;
    [SerializeField] private float beamWidth = 0.008f;
    [SerializeField] private Color activeCurrentColor = new Color(0.99f, 0.88f, 0.28f, 0.95f);
    [SerializeField] private Color connectedStandbyColor = new Color(0.22f, 0.74f, 0.97f, 0.6f);
    [SerializeField] private float flowSpeed = 2.0f;

    [Header("Acessibilidade e Feedback Háptico")]
    [SerializeField] private bool enableHapticFeedback = true;

    private readonly List<LineRenderer> linePool = new List<LineRenderer>(8);
    private readonly HashSet<EntityPairKey> processedPairs = new HashSet<EntityPairKey>(16);
    private CircuitManager circuitManager;
    private Material runtimeBeamMaterial;
    private Texture2D proceduralPulseTexture;
    private int previousConnectionCount;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        circuitManager = GetComponent<CircuitManager>();

        InitializeBeamMaterial();
    }

    private void InitializeBeamMaterial()
    {
        if (energyBeamMaterial != null)
        {
            runtimeBeamMaterial = new Material(energyBeamMaterial);
        }
        else
        {
            Shader unlitShader = Shader.Find("Mobile/Particles/Additive");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");

            runtimeBeamMaterial = new Material(unlitShader)
            {
                color = Color.white
            };

            proceduralPulseTexture = CreateProceduralPulseTexture();
            runtimeBeamMaterial.mainTexture = proceduralPulseTexture;
            runtimeBeamMaterial.mainTextureScale = new Vector2(3f, 1f);
        }
    }

    private static Texture2D CreateProceduralPulseTexture()
    {
        const int width = 32;
        const int height = 4;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };

        Color[] pixels = new Color[width * height];
        for (int x = 0; x < width; x++)
        {
            float phase = (float)x / width;
            float pulse = 0.45f + 0.55f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(phase * Mathf.PI * 2f), 1.5f);
            Color c = new Color(1f, 1f, 1f, pulse);
            for (int y = 0; y < height; y++)
            {
                pixels[y * width + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private void LateUpdate()
    {
        UpdateEnergyBeams();
    }

    private void UpdateEnergyBeams()
    {
        var allPoints = ConnectorPoint.ActivePoints;
        processedPairs.Clear();

        int lineIndex = 0;
        bool isCircuitActive = circuitManager != null && circuitManager.IsCircuitCompleteStatus;

        for (int i = 0; i < allPoints.Count; i++)
        {
            ConnectorPoint p1 = allPoints[i];
            if (p1 == null || !p1.gameObject.activeInHierarchy || p1.connectedTo == null) continue;

            ConnectorPoint p2 = p1.connectedTo;
            if (!p2.gameObject.activeInHierarchy) continue;

            // Chave estrutural ordenada para desenhar apenas uma linha por par conectado
            ulong id1 = EntityId.ToULong(p1.GetEntityId());
            ulong id2 = EntityId.ToULong(p2.GetEntityId());
            EntityPairKey pairKey = new EntityPairKey(id1, id2);

            if (processedPairs.Contains(pairKey)) continue;
            processedPairs.Add(pairKey);

            LineRenderer line = GetOrCreateLineRenderer(lineIndex);
            line.enabled = true;

            line.SetPosition(0, p1.transform.position);
            line.SetPosition(1, p2.transform.position);

            Color currentColor = isCircuitActive ? activeCurrentColor : connectedStandbyColor;
            line.startColor = currentColor;
            line.endColor = currentColor;
            line.startWidth = beamWidth;
            line.endWidth = beamWidth;

            lineIndex++;
        }

        if (isCircuitActive && runtimeBeamMaterial != null && lineIndex > 0)
        {
            float offset = -Time.time * flowSpeed;
            runtimeBeamMaterial.mainTextureOffset = new Vector2(offset, 0f);
        }

        for (int i = lineIndex; i < linePool.Count; i++)
        {
            linePool[i].enabled = false;
        }

        if (enableHapticFeedback && lineIndex > previousConnectionCount)
        {
            TriggerSubtleHaptic();
        }
        previousConnectionCount = lineIndex;
    }

    private LineRenderer GetOrCreateLineRenderer(int index)
    {
        if (index < linePool.Count)
        {
            return linePool[index];
        }

        GameObject beamObj = new GameObject($"EnergyBeam_{index}");
        beamObj.transform.SetParent(transform, false);

        LineRenderer lr = beamObj.AddComponent<LineRenderer>();
        lr.sharedMaterial = runtimeBeamMaterial;
        lr.textureMode = LineTextureMode.Tile;
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.startWidth = beamWidth;
        lr.endWidth = beamWidth;

        linePool.Add(lr);
        return lr;
    }

    private void TriggerSubtleHaptic()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            Handheld.Vibrate();
        }
        catch { }
#endif
    }

    private void OnDestroy()
    {
        if (runtimeBeamMaterial != null)
        {
            Destroy(runtimeBeamMaterial);
        }

        if (proceduralPulseTexture != null)
        {
            Destroy(proceduralPulseTexture);
        }
    }
}
