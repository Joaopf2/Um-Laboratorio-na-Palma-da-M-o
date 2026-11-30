using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Gerencia a instanciação, registro, mapeamento por nome e ajuste físico (CardLayoutFitter) dos prefabs 3D dos cartões AR.
/// </summary>
public class ARTrackedTargetRegistry
{
    private static readonly string[] RequiredFourCardsResistor =
    {
        "bateria",
        "lampada",
        "resistor",
        "cabo"
    };

    private static readonly string[] RequiredFourCardsPotentiometer =
    {
        "bateria",
        "lampada",
        "potentiometer_3d",
        "cabo"
    };

    private readonly Dictionary<string, TrackedTargetData> targetDataByName =
        new Dictionary<string, TrackedTargetData>(StringComparer.OrdinalIgnoreCase);

    private readonly List<TrackedTargetData> allTargets = new List<TrackedTargetData>();
    private float largestCardWidth;

    public IReadOnlyList<TrackedTargetData> AllTargets => allTargets;

    public bool UsesPotentiometer =>
        targetDataByName.ContainsKey("potentiometer_3d") ||
        targetDataByName.ContainsKey("potenciometro") ||
        targetDataByName.ContainsKey("potentiometer");

    public void InitializeTargets(List<GameObject> prefabsToSpawn, Transform parentTransform)
    {
        targetDataByName.Clear();
        allTargets.Clear();
        largestCardWidth = 0f;

        if (prefabsToSpawn == null) return;

        foreach (var prefab in prefabsToSpawn)
        {
            if (prefab == null) continue;

            string cleanName = NormalizeImageName(prefab.name);
            if (targetDataByName.ContainsKey(cleanName)) continue;

            GameObject arObject = UnityEngine.Object.Instantiate(prefab, Vector3.zero, prefab.transform.localRotation, parentTransform);
            arObject.name = prefab.name;
            arObject.transform.localPosition = Vector3.zero;
            arObject.transform.localRotation = prefab.transform.localRotation;
            arObject.transform.localScale = prefab.transform.localScale;

            EnsureCircuitComponentOnSpawnedObject(arObject, cleanName);
            arObject.SetActive(false);

            var data = new TrackedTargetData
            {
                CanonicalName = cleanName,
                SpawnedObject = arObject,
                State = TrackingState.None,
                LastReliableTrackedTime = -999f,
                LockedOriginPosition = Vector3.zero,
                LockedOriginRotation = Quaternion.identity,
                LastTestedPosition = Vector3.zero
            };

            targetDataByName.Add(cleanName, data);
            allTargets.Add(data);
        }
    }

    public static void EnsureCircuitComponentOnSpawnedObject(GameObject arObject, string cleanName)
    {
        if (arObject == null) return;

        CircuitComponent comp = arObject.GetComponent<CircuitComponent>();
        if (comp == null)
        {
            if (cleanName.Contains("potenciometro") || cleanName.Contains("potentiometer"))
            {
                comp = arObject.AddComponent<Potentiometer>();
                comp.type = ComponentType.Potentiometer;
            }
            else
            {
                comp = arObject.AddComponent<CircuitComponent>();
                if (cleanName.Contains("bateria")) comp.type = ComponentType.Battery;
                else if (cleanName.Contains("lampada")) comp.type = ComponentType.Lamp;
                else if (cleanName.Contains("resistor")) comp.type = ComponentType.Resistor;
                else comp.type = ComponentType.Wire;
            }
        }

        Transform[] children = arObject.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform t = children[i];
            if (t == null || t == arObject.transform) continue;
            if (t.CompareTag("Connector") && t.GetComponent<ConnectorPoint>() == null)
            {
                var cp = t.gameObject.AddComponent<ConnectorPoint>();
                cp.owner = comp;
            }
        }

        comp.RefreshConnectors();
    }

    public static string NormalizeImageName(string rawName)
    {
        if (string.IsNullOrEmpty(rawName)) return string.Empty;
        string s = rawName.Trim().Trim('_').ToLowerInvariant();
        return s.Replace("ã", "a")
                .Replace("õ", "o")
                .Replace("á", "a")
                .Replace("é", "e")
                .Replace("í", "i")
                .Replace("ó", "o")
                .Replace("ú", "u");
    }

    public TrackedTargetData FindTargetData(string imageName)
    {
        if (string.IsNullOrEmpty(imageName)) return null;

        string cleanName = NormalizeImageName(imageName);

        // Ignora cartões que pertencem exclusivamente ao outro desafio
        if (UsesPotentiometer && cleanName == "resistor") return null;
        if (!UsesPotentiometer && (cleanName.Contains("potentiometer") || cleanName.Contains("potenciometro") || cleanName.Contains("3487")))
            return null;

        if (targetDataByName.TryGetValue(cleanName, out TrackedTargetData data)) return data;
        if (targetDataByName.TryGetValue(imageName, out data)) return data;

        if (cleanName.Contains("potentiometer") || cleanName.Contains("potenciometro") || cleanName.Contains("3487"))
        {
            if (targetDataByName.TryGetValue("potentiometer_3d", out data)) return data;
            if (targetDataByName.TryGetValue("potenciometro", out data)) return data;
            if (targetDataByName.TryGetValue("potentiometer", out data)) return data;
            foreach (var kvp in targetDataByName)
            {
                if (kvp.Key.Contains("potenciometro") || kvp.Key.Contains("potentiometer"))
                    return kvp.Value;
            }
        }

        if (cleanName.StartsWith("cabo"))
        {
            if (targetDataByName.TryGetValue("cabo", out data)) return data;
            if (targetDataByName.TryGetValue("cabo 0", out data)) return data;
            if (targetDataByName.TryGetValue("cabo1", out data)) return data;
            foreach (var kvp in targetDataByName)
            {
                if (kvp.Key.StartsWith("cabo")) return kvp.Value;
            }
        }

        if (cleanName.Contains("bateria"))
        {
            foreach (var kvp in targetDataByName)
            {
                if (kvp.Key.Contains("bateria")) return kvp.Value;
            }
        }

        if (cleanName.Contains("lampada"))
        {
            foreach (var kvp in targetDataByName)
            {
                if (kvp.Key.Contains("lampada")) return kvp.Value;
            }
        }

        if (!UsesPotentiometer && cleanName.Contains("resistor"))
        {
            foreach (var kvp in targetDataByName)
            {
                if (kvp.Key.Contains("resistor")) return kvp.Value;
            }
        }

        return null;
    }

    public TrackedTargetData FindTargetByTrackableId(TrackableId id)
    {
        if (id == TrackableId.invalidId) return null;
        for (int i = 0; i < allTargets.Count; i++)
        {
            if (allTargets[i].BoundTrackableId == id) return allTargets[i];
        }
        return null;
    }

    public TrackedTargetData FindOrCreateTargetForTrackable(ARTrackedImage trackedImage, bool autoAssignDuplicateCards)
    {
        if (trackedImage == null || trackedImage.referenceImage == null) return null;

        TrackableId id = trackedImage.trackableId;

        for (int i = 0; i < allTargets.Count; i++)
        {
            if (allTargets[i].BoundTrackableId == id) return allTargets[i];
        }

        string refName = NormalizeImageName(trackedImage.referenceImage.name);
        TrackedTargetData defaultTarget = FindTargetData(refName);

        if (defaultTarget != null && (defaultTarget.BoundTrackableId == TrackableId.invalidId || !defaultTarget.IsVisible || defaultTarget.BoundTrackableId == id))
        {
            defaultTarget.BoundTrackableId = id;
            return defaultTarget;
        }

        if (autoAssignDuplicateCards && refName.StartsWith("cabo"))
        {
            for (int i = 0; i < allTargets.Count; i++)
            {
                var candidate = allTargets[i];
                if (candidate.CanonicalName.StartsWith("cabo") &&
                    (!candidate.IsVisible || candidate.BoundTrackableId == TrackableId.invalidId))
                {
                    candidate.BoundTrackableId = id;
                    return candidate;
                }
            }
        }

        if (defaultTarget != null)
        {
            defaultTarget.BoundTrackableId = id;
            return defaultTarget;
        }

        return null;
    }

    public bool AreAllFourCardsOnTable()
    {
        string[] requiredCards = UsesPotentiometer ? RequiredFourCardsPotentiometer : RequiredFourCardsResistor;
        bool allMatchedByName = true;
        for (int i = 0; i < requiredCards.Length; i++)
        {
            TrackedTargetData target = FindTargetData(requiredCards[i]);
            if (target == null || !target.IsVisible || target.SpawnedObject == null || !target.SpawnedObject.activeSelf)
            {
                allMatchedByName = false;
                break;
            }
        }
        if (allMatchedByName) return true;

        if (allTargets.Count >= 4)
        {
            int visibleCount = 0;
            for (int i = 0; i < allTargets.Count; i++)
            {
                var t = allTargets[i];
                if (t != null && t.IsVisible && t.SpawnedObject != null && t.SpawnedObject.activeSelf)
                {
                    visibleCount++;
                }
            }
            if (visibleCount >= 4) return true;
        }

        return false;
    }

    public void EnsureFittedToCard(TrackedTargetData target, ARTrackedImage trackedImage, CardLayoutSettings cardLayout, Vector2 fallbackCardSize)
    {
        if (target == null || target.IsFitted || cardLayout == null || !cardLayout.autoFit) return;

        Vector2 cardSize = GetCardSize(trackedImage, fallbackCardSize);
        target.Markers = CardLayoutFitter.Fit(target.SpawnedObject, cardSize, cardLayout);
        target.IsFitted = true;

        var component = target.SpawnedObject.GetComponent<CircuitComponent>();
        if (component != null) component.RefreshConnectors();

        float maxCardDim = Mathf.Max(cardSize.x, cardSize.y);
        if (cardLayout.autoConfigureConnectionRadius && maxCardDim > largestCardWidth)
        {
            largestCardWidth = maxCardDim;
            if (CircuitManager.Instance != null)
            {
                CircuitManager.Instance.connectionRadius = largestCardWidth * Mathf.Max(cardLayout.connectionRadiusFactor, 0.68f);
            }
        }

        CardLayoutFitter.RefreshMarkerColors(target.Markers);
    }

    public static Vector2 GetCardSize(ARTrackedImage trackedImage, Vector2 fallbackCardSize)
    {
        Vector2 size = fallbackCardSize;
        if (trackedImage != null)
        {
            if (trackedImage.referenceImage.specifySize && trackedImage.referenceImage.size.x > 0f)
                size = trackedImage.referenceImage.size;
            else if (trackedImage.size.x > 0f)
                size = trackedImage.size;
        }

        // Normaliza para a altura física padrão de 8 cm (0.08 m)
        if (size.y > 0.082f)
        {
            float scale = 0.08f / size.y;
            size = new Vector2(size.x * scale, 0.08f);
        }

        return size;
    }

    public void RefreshAllTerminalMarkers()
    {
        for (int i = 0; i < allTargets.Count; i++)
        {
            CardLayoutFitter.RefreshMarkerColors(allTargets[i].Markers);
        }
    }

    public void ResetAllTargets()
    {
        for (int i = 0; i < allTargets.Count; i++)
        {
            allTargets[i].IsVisible = false;
            allTargets[i].IsLocked = false;
            allTargets[i].BoundTrackableId = TrackableId.invalidId;
            allTargets[i].State = TrackingState.None;
            allTargets[i].LastReliableTrackedTime = -999f;
            if (allTargets[i].SpawnedObject != null)
            {
                Potentiometer pot = allTargets[i].SpawnedObject.GetComponent<Potentiometer>();
                if (pot != null) pot.HasInteractedInUI = false;
                allTargets[i].SpawnedObject.SetActive(false);
            }
        }
    }
}
