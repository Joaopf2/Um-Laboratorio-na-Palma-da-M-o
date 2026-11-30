using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Armazena o estado de rastreamento, pose travada na bancada e marcadores de terminais de cada cartão AR.
/// </summary>
public class TrackedTargetData
{
    public string CanonicalName;
    public GameObject SpawnedObject;
    public ARTrackedImage TrackedImage;
    public TrackableId BoundTrackableId = TrackableId.invalidId;
    public TrackingState State = TrackingState.None;
    public float LastReliableTrackedTime;
    public Vector3 LockedOriginPosition;
    public Quaternion LockedOriginRotation;
    public Vector3 LastTestedPosition;
    public bool IsVisible;
    public bool IsLocked;
    public bool IsFitted;
    public List<CardLayoutFitter.TerminalMarker> Markers = new List<CardLayoutFitter.TerminalMarker>();
}
