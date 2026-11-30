using System.Collections.Generic;
using UnityEngine;

public enum TerminalLayout
{
    CantosDaBordaInferior,
    BordasLaterais
}

/// <summary>
/// Parâmetros de escala proporcional do modelo 3D e posicionamento dos terminais sobre o cartão físico.
/// </summary>
[System.Serializable]
public class CardLayoutSettings
{
    public bool autoFit = true;
    public TerminalLayout terminalLayout = TerminalLayout.BordasLaterais;
    public bool invertTerminalEdge = false;

    [Header("Tamanho do modelo 3D (fração do cartão)")]
    [Range(0.3f, 0.9f)] public float modelWidthFraction = 0.6f;
    [Range(0.3f, 0.9f)] public float modelDepthFraction = 0.55f;
    [Range(0.2f, 1.5f)] public float modelMaxHeightFraction = 0.5f;

    [Header("Terminais (fração do cartão)")]
    [Range(0.05f, 0.2f)] public float terminalMarkerFraction = 0.11f;
    [Range(0.02f, 0.15f)] public float terminalInsetXFraction = 0.08f;
    [Range(0.02f, 0.25f)] public float terminalInsetZFraction = 0.04f;
    public bool showTerminalMarkers = true;

    [Header("Raio de conexão")]
    public bool autoConfigureConnectionRadius = true;
    [Range(0.2f, 0.85f)] public float connectionRadiusFactor = 0.62f;
}

/// <summary>
/// Ajusta a escala do prefab 3D às dimensões reais do cartão rastreado e posiciona os 4 conectores
/// cardeais (Esquerdo, Direito, Superior, Inferior) com marcadores visuais codificados por cor e forma.
/// </summary>
public static class CardLayoutFitter
{
    public class TerminalMarker
    {
        public ConnectorPoint Point;
        public Material Material;
        public Color BaseColor;
    }

    public static readonly Color PositiveColor = new Color(0.92f, 0.35f, 0.05f);
    public static readonly Color NegativeColor = new Color(0.01f, 0.52f, 0.78f);
    public static readonly Color NeutralColor = new Color(0.89f, 0.91f, 0.94f);
    public static readonly Color ConnectedColor = new Color(0.06f, 0.73f, 0.51f);

    private const string VisualContainerName = "Visual";
    private const float SurfaceLift = 0.001f;

    private static Mesh sphereMesh;
    private static Mesh cubeMesh;
    private static Material baseMaterial;

    public static List<TerminalMarker> Fit(GameObject root, Vector2 cardSize, CardLayoutSettings s)
    {
        var markers = new List<TerminalMarker>();
        if (root == null || s == null) return markers;

        Transform rootT = root.transform;

        float parentScale = rootT.parent != null ? Mathf.Max(rootT.parent.lossyScale.x, 1e-4f) : 1f;
        float w = cardSize.x / parentScale;
        float h = cardSize.y / parentScale;

        ConnectorPoint[] connectors = root.GetComponentsInChildren<ConnectorPoint>(true);

        // Isola a malha 3D em um contêiner filho "Visual" para normalizar a raiz antes de posicionar os conectores
        Transform visual = rootT.Find(VisualContainerName);
        if (visual == null)
        {
            visual = new GameObject(VisualContainerName).transform;
            visual.SetParent(rootT, false);
            visual.localPosition = Vector3.zero;
            visual.localRotation = rootT.localRotation;
            visual.localScale = rootT.localScale;

            MeshFilter rootMf = root.GetComponent<MeshFilter>();
            MeshRenderer rootMr = root.GetComponent<MeshRenderer>();
            if (rootMf != null && rootMf.sharedMesh != null)
            {
                GameObject rootMeshChild = new GameObject("RootMesh");
                rootMeshChild.transform.SetParent(visual, false);
                var childMf = rootMeshChild.AddComponent<MeshFilter>();
                childMf.sharedMesh = rootMf.sharedMesh;
                if (rootMr != null)
                {
                    var childMr = rootMeshChild.AddComponent<MeshRenderer>();
                    childMr.sharedMaterials = rootMr.sharedMaterials;
                    SafeDestroyComponent(rootMr);
                }
                SafeDestroyComponent(rootMf);
            }

            var children = new List<Transform>();
            foreach (Transform child in rootT)
            {
                if (child != visual) children.Add(child);
            }
            foreach (var child in children)
            {
                child.SetParent(visual, false);
            }

            rootT.localPosition = Vector3.zero;
            rootT.localRotation = Quaternion.identity;
            rootT.localScale = Vector3.one;
            visual.SetSiblingIndex(0);
        }

        foreach (var c in connectors)
        {
            c.transform.SetParent(rootT, false);
        }

        // Compensa a margem branca das texturas quadradas para igualar a área útil de todas as 4 cartas 
        float physicalCardWidth = (w >= h * 0.95f) ? (h * 0.685f) : (w * 0.915f);
        float physicalCardHeight = h * 0.91f;

        if (visual != null && TryGetLocalBounds(rootT, visual, out Bounds b))
        {
            float sx = (physicalCardWidth * s.modelWidthFraction) / Mathf.Max(b.size.x, 1e-5f);
            float sz = (physicalCardHeight * s.modelDepthFraction) / Mathf.Max(b.size.z, 1e-5f);
            float scale = Mathf.Min(sx, sz);
            if (b.size.y > 1e-5f)
            {
                scale = Mathf.Min(scale, (physicalCardWidth * s.modelMaxHeightFraction) / b.size.y);
            }

            visual.localScale *= scale;
            visual.localPosition = new Vector3(-b.center.x * scale, -b.min.y * scale + SurfaceLift, -b.center.z * scale);

            var box = root.GetComponent<BoxCollider>();
            if (box != null)
            {
                Vector3 size = b.size * scale;
                float touchW = Mathf.Max(size.x, physicalCardWidth * 0.85f, 0.04f);
                float touchH = Mathf.Max(size.y, 0.035f);
                float touchD = Mathf.Max(size.z, physicalCardHeight * 0.85f, 0.04f);
                box.size = new Vector3(touchW, touchH, touchD);
                box.center = new Vector3(0f, touchH * 0.5f + SurfaceLift, 0f);
            }
        }

        CircuitComponent comp = root.GetComponent<CircuitComponent>();
        if (comp is Potentiometer)
        {
            comp.type = ComponentType.Potentiometer;
        }
        ComponentType compType = comp != null ? comp.type : ComponentType.Wire;

        const int neededCount = 4;
        var currentConnectors = new List<ConnectorPoint>(root.GetComponentsInChildren<ConnectorPoint>(true));

        while (currentConnectors.Count < neededCount)
        {
            GameObject newGo = new GameObject("Connector_" + currentConnectors.Count);
            newGo.transform.SetParent(rootT, false);
            var cp = newGo.AddComponent<ConnectorPoint>();
            cp.owner = comp;
            currentConnectors.Add(cp);
        }

        for (int i = neededCount; i < currentConnectors.Count; i++)
        {
            currentConnectors[i].gameObject.SetActive(false);
        }

        float markerDiameter = h * s.terminalMarkerFraction;
        float xEdge = physicalCardWidth * 0.5f;
        float zEdge = physicalCardHeight * 0.5f;
        float yPos = markerDiameter * 0.5f + SurfaceLift;

        string[] fourNames = compType == ComponentType.Battery
            ? new[]
            {
                "Conector_Esquerdo_Neg",
                "Conector_Direito_Pos",
                "Conector_Superior_Neg",
                "Conector_Inferior_Pos"
            }
            : new[]
            {
                "Conector_Esquerdo",
                "Conector_Direito",
                "Conector_Superior",
                "Conector_Inferior"
            };

        Vector3[] fourPositions =
        {
            new Vector3(-xEdge, yPos, 0f),
            new Vector3(+xEdge, yPos, 0f),
            new Vector3(0f, yPos, +zEdge),
            new Vector3(0f, yPos, -zEdge)
        };

        for (int i = 0; i < 4; i++)
        {
            ConnectorPoint cp = currentConnectors[i];
            cp.gameObject.SetActive(true);
            cp.name = fourNames[i];
            cp.owner = comp;

            if (compType == ComponentType.Battery)
            {
                cp.polarity = (i == 0 || i == 2) ? TerminalPolarity.Negative : TerminalPolarity.Positive;
            }
            else
            {
                cp.polarity = TerminalPolarity.Neutral;
            }

            Transform ct = cp.transform;
            ct.SetParent(rootT, false);
            ct.localPosition = fourPositions[i];
            ct.localRotation = Quaternion.identity;
            ct.localScale = Vector3.one * markerDiameter;

            if (s.showTerminalMarkers)
            {
                TerminalMarker marker = CreateMarker(cp);
                if (marker != null) markers.Add(marker);
            }
        }

        if (comp != null)
        {
            comp.RefreshConnectors();
        }

        return markers;
    }

    public static void RefreshMarkerColors(List<TerminalMarker> markers)
    {
        if (markers == null) return;
        foreach (var m in markers)
        {
            if (m == null || m.Point == null || m.Material == null) continue;
            Color c = m.Point.connectedTo != null ? ConnectedColor : m.BaseColor;
            m.Material.color = c;
            m.Material.SetColor("_EmissionColor", c * 0.5f);
        }
    }

    private static TerminalMarker CreateMarker(ConnectorPoint point)
    {
        EnsurePrimitives();
        if (baseMaterial == null) return null;

        TerminalPolarity pol = point.EffectivePolarity;
        Color baseColor = pol == TerminalPolarity.Positive
            ? PositiveColor
            : pol == TerminalPolarity.Negative
                ? NegativeColor
                : NeutralColor;

        GameObject go = point.gameObject;
        var filter = go.GetComponent<MeshFilter>();
        if (filter == null) filter = go.AddComponent<MeshFilter>();
        // Dupla codificação: polo negativo = cubo azul; polo positivo/neutro = esfera
        filter.sharedMesh = pol == TerminalPolarity.Negative ? cubeMesh : sphereMesh;

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer == null) renderer = go.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        var mat = new Material(baseMaterial) { color = baseColor };
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", baseColor * 0.5f);
        renderer.sharedMaterial = mat;

        return new TerminalMarker { Point = point, Material = mat, BaseColor = baseColor };
    }

    private static void EnsurePrimitives()
    {
        if (sphereMesh != null && cubeMesh != null && baseMaterial != null) return;

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.SetActive(false);
        sphereMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
        var smr = sphere.GetComponent<MeshRenderer>();
        if (smr != null && smr.sharedMaterial != null)
        {
            baseMaterial = smr.sharedMaterial;
        }
        else
        {
            Shader s = Shader.Find("Standard") ?? Shader.Find("Mobile/Diffuse") ?? Shader.Find("Diffuse") ?? Shader.Find("Unlit/Color");
            if (s != null) baseMaterial = new Material(s);
        }
        SafeDestroy(sphere);

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.SetActive(false);
        cubeMesh = cube.GetComponent<MeshFilter>().sharedMesh;
        SafeDestroy(cube);
    }

    private static void SafeDestroy(GameObject obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    private static void SafeDestroyComponent(Component comp)
    {
        if (comp == null) return;
        if (Application.isPlaying) Object.Destroy(comp);
        else Object.DestroyImmediate(comp);
    }

    private static bool TryGetLocalBounds(Transform root, Transform visual, out Bounds bounds)
    {
        bounds = default;
        bool has = false;

        foreach (var mf in visual.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh != null) Encapsulate(root, mf.transform, mf.sharedMesh.bounds, ref bounds, ref has);
        }
        foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.sharedMesh != null) Encapsulate(root, smr.transform, smr.sharedMesh.bounds, ref bounds, ref has);
        }

        return has;
    }

    private static void Encapsulate(Transform root, Transform t, Bounds meshBounds, ref Bounds bounds, ref bool has)
    {
        Vector3 c = meshBounds.center;
        Vector3 e = meshBounds.extents;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
            Vector3 p = root.InverseTransformPoint(t.TransformPoint(corner));
            if (!has)
            {
                bounds = new Bounds(p, Vector3.zero);
                has = true;
            }
            else
            {
                bounds.Encapsulate(p);
            }
        }
    }
}
