using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Coordenador principal de rastreamento de imagens AR com ancoragem persistente na mesa 20s sem drift,
/// prevenção de sobreposição espacial entre cartas e disparo cadenciado da avaliação do circuito.
/// </summary>
[DisallowMultipleComponent]
public class MutiplosObjetos : MonoBehaviour
{
    [Header("Fixação dos Objetos na Mesa (Desafios)")]
    [SerializeField] private float freezeDuration = 20.0f;
    [SerializeField] private bool snapToHorizontalPlane = false;
    [SerializeField] private float minCardSeparation = 0.048f;
    [SerializeField] private bool autoAssignDuplicateCards = false;

    [Header("Configurações do ARCore (4 Cartas por Desafio)")]
    [Range(1, 20)]
    [SerializeField] private int maxNumberOfMovingImages = 4;

    [Header("Botão Interruptor do Circuito (Canvas)")]
    [SerializeField] private Button contextCircuitButton;
    [SerializeField] private Sprite switchOffSprite;
    [SerializeField] private Sprite switchMidSprite;
    [SerializeField] private Sprite switchOnSprite;

    [Header("Prefabs Rastreados")]
    [SerializeField] private List<GameObject> prefabsToSpawn = new List<GameObject>();

    [Header("Ajuste Automático ao Cartão")]
    [SerializeField] private CardLayoutSettings cardLayout = new CardLayoutSettings();
    [SerializeField] private Vector2 fallbackCardSize = new Vector2(0.08f, 0.0533f);

    [Header("Otimizações da Câmera")]
    [SerializeField] private bool forceAutoFocus = true;
    [SerializeField] private bool optimizeCameraResolution = true;

    [Header("Integração com o Circuito")]
    [SerializeField] private bool autoUpdateCircuit = true;
    [SerializeField] private float circuitUpdateCadence = 0.12f;
    [SerializeField] private float circuitMoveThreshold = 0.008f;

    [Header("Diagnóstico e Controle (Desenvolvedor)")]
    [SerializeField] private bool enableDeveloperDebugHUD = false;

    private ARTrackedImageManager trackedImageManager;
    private ARCameraOptimizer cameraOptimizer;
    private ARTrackedTargetRegistry targetRegistry;
    private CircuitSwitchButtonController switchButtonController;
    private System.Action cachedResetAllAnchorsAction;

    private float nextCircuitCheckTime;
    private bool circuitNeedsUpdate;

    public bool UsesPotentiometer => targetRegistry != null && targetRegistry.UsesPotentiometer;

    private void Awake()
    {
        trackedImageManager = GetComponent<ARTrackedImageManager>();
        if (trackedImageManager == null)
        {
            trackedImageManager = FindAnyObjectByType<ARTrackedImageManager>();
        }

        ARCameraManager cameraManager = FindAnyObjectByType<ARCameraManager>();
        Camera arCamera = Camera.main;
        if (arCamera == null)
        {
            var camObj = GameObject.FindWithTag("MainCamera");
            if (camObj != null) arCamera = camObj.GetComponent<Camera>();
        }

        cameraOptimizer = new ARCameraOptimizer(this, trackedImageManager, cameraManager, arCamera);
        cameraOptimizer.ApplyARCoreTrackingCapacity(maxNumberOfMovingImages);
        cameraOptimizer.EnsureRaycastAndPlaneSystems(snapToHorizontalPlane);

        targetRegistry = new ARTrackedTargetRegistry();
        targetRegistry.InitializeTargets(prefabsToSpawn, transform);

        cachedResetAllAnchorsAction = ResetAllAnchors;

        switchButtonController = new CircuitSwitchButtonController(
            this,
            AreAllFourCardsOnTable,
            () => targetRegistry.RefreshAllTerminalMarkers());

        switchButtonController.Initialize(
            contextCircuitButton,
            switchOffSprite,
            switchMidSprite,
            switchOnSprite,
            UsesPotentiometer);
    }

    private void Start()
    {
        cameraOptimizer?.ApplyARCoreTrackingCapacity(maxNumberOfMovingImages);
        cameraOptimizer?.ApplyCameraSettings(forceAutoFocus, optimizeCameraResolution);
    }

    private void OnEnable()
    {
        if (trackedImageManager != null)
        {
            cameraOptimizer?.ApplyARCoreTrackingCapacity(maxNumberOfMovingImages);
            trackedImageManager.trackablesChanged.AddListener(OnTrackablesChanged);
        }

        cameraOptimizer?.ApplyCameraSettings(forceAutoFocus, optimizeCameraResolution);
    }

    private void OnDisable()
    {
        if (trackedImageManager != null)
        {
            trackedImageManager.trackablesChanged.RemoveListener(OnTrackablesChanged);
        }
    }

    private void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
    {
        foreach (var trackedImage in eventArgs.added)
        {
            ProcessImageDetected(trackedImage);
        }

        foreach (var trackedImage in eventArgs.updated)
        {
            ProcessImageDetected(trackedImage);
        }

        foreach (var kvp in eventArgs.removed)
        {
            ProcessImageRemoved(kvp.Key);
        }
    }

    private void ProcessImageDetected(ARTrackedImage trackedImage)
    {
        if (trackedImage == null || trackedImage.referenceImage == null || targetRegistry == null) return;

        TrackedTargetData target = targetRegistry.FindOrCreateTargetForTrackable(trackedImage, autoAssignDuplicateCards);
        if (target == null) return;

        target.TrackedImage = trackedImage;

        if (trackedImage.trackingState == TrackingState.Tracking)
        {
            Vector3 worldPos = trackedImage.transform.position;
            Quaternion worldRot = trackedImage.transform.rotation;

            cameraOptimizer?.SnapPoseToTabletop(snapToHorizontalPlane, ref worldPos, ref worldRot);

            if (!CanTargetOccupyCardPosition(target, worldPos))
            {
                return;
            }

            target.State = TrackingState.Tracking;
            target.LastReliableTrackedTime = Time.time;
            target.LockedOriginPosition = worldPos;
            target.LockedOriginRotation = worldRot;
            target.IsLocked = true;

            targetRegistry.EnsureFittedToCard(target, trackedImage, cardLayout, fallbackCardSize);
            target.SpawnedObject.transform.SetPositionAndRotation(worldPos, worldRot);

            if (!target.IsVisible)
            {
                target.SpawnedObject.SetActive(true);
                target.IsVisible = true;
                circuitNeedsUpdate = true;
            }
        }
    }

    private void ProcessImageRemoved(TrackableId trackableId)
    {
        if (targetRegistry == null) return;
        TrackedTargetData target = targetRegistry.FindTargetByTrackableId(trackableId);
        if (target != null)
        {
            target.BoundTrackableId = TrackableId.invalidId;
            target.TrackedImage = null;
        }
    }

    // Impede que dois prefabs diferentes ocupem a mesma carta física na mesa
    private bool CanTargetOccupyCardPosition(TrackedTargetData target, Vector3 worldPos)
    {
        if (targetRegistry == null) return true;

        float minSep = Mathf.Max(minCardSeparation, 0.04f);
        var allTargets = targetRegistry.AllTargets;

        for (int i = 0; i < allTargets.Count; i++)
        {
            TrackedTargetData other = allTargets[i];
            if (other == null || other == target || !other.IsVisible || !other.IsLocked) continue;

            float distToOther = Vector3.Distance(other.LockedOriginPosition, worldPos);
            if (distToOther < minSep)
            {
                if (target.IsVisible && target.IsLocked && Vector3.Distance(target.LockedOriginPosition, worldPos) >= minSep)
                {
                    return false;
                }

                bool otherActivelyTracking = other.TrackedImage != null &&
                                             other.TrackedImage != target.TrackedImage &&
                                             other.TrackedImage.trackingState == TrackingState.Tracking &&
                                             (Time.time - other.LastReliableTrackedTime) < 0.25f;

                if (otherActivelyTracking)
                {
                    return false;
                }

                other.SpawnedObject.SetActive(false);
                other.IsVisible = false;
                other.IsLocked = false;
                other.State = TrackingState.None;
                circuitNeedsUpdate = true;
            }
        }

        return true;
    }

    private void Update()
    {
        float currentTime = Time.time;

        cameraOptimizer?.EnsureSubsystemCapacityOnUpdate(maxNumberOfMovingImages, forceAutoFocus);

        var allTargets = targetRegistry != null ? targetRegistry.AllTargets : null;
        if (allTargets != null)
        {
            for (int i = 0; i < allTargets.Count; i++)
            {
                TrackedTargetData target = allTargets[i];
                bool isCurrentlyTracking = target.TrackedImage != null && target.TrackedImage.trackingState == TrackingState.Tracking;

                if (isCurrentlyTracking)
                {
                    Vector3 currentPos = target.TrackedImage.transform.position;
                    Quaternion currentRot = target.TrackedImage.transform.rotation;

                    cameraOptimizer?.SnapPoseToTabletop(snapToHorizontalPlane, ref currentPos, ref currentRot);

                    if (CanTargetOccupyCardPosition(target, currentPos))
                    {
                        target.LastReliableTrackedTime = currentTime;
                        target.State = TrackingState.Tracking;
                        target.LockedOriginPosition = currentPos;
                        target.LockedOriginRotation = currentRot;
                        target.IsLocked = true;

                        if (!target.IsVisible)
                        {
                            targetRegistry.EnsureFittedToCard(target, target.TrackedImage, cardLayout, fallbackCardSize);
                            target.SpawnedObject.SetActive(true);
                            target.IsVisible = true;
                            circuitNeedsUpdate = true;
                        }

                        Transform objTransform = target.SpawnedObject.transform;
                        objTransform.SetPositionAndRotation(currentPos, currentRot);

                        if (Vector3.Distance(target.LastTestedPosition, objTransform.position) >= circuitMoveThreshold)
                        {
                            circuitNeedsUpdate = true;
                        }
                    }
                    else if (target.IsLocked && target.IsVisible)
                    {
                        target.SpawnedObject.transform.SetPositionAndRotation(target.LockedOriginPosition, target.LockedOriginRotation);
                    }
                }
                else if (target.IsLocked && target.IsVisible)
                {
                    // Pausa o timer de expiração enquanto a bancada 2D do potenciômetro estiver aberta
                    if (PotentiometerUI.Instance != null && PotentiometerUI.Instance.IsOpen)
                    {
                        target.LastReliableTrackedTime = currentTime;
                    }

                    float timeSinceSeen = currentTime - target.LastReliableTrackedTime;

                    if (timeSinceSeen <= freezeDuration)
                    {
                        // Mantém o prefab fixo na pose de origem na mesa, ignorando poses instáveis (Limited)
                        target.SpawnedObject.transform.SetPositionAndRotation(target.LockedOriginPosition, target.LockedOriginRotation);
                        target.State = TrackingState.Limited;
                    }
                    else
                    {
                        target.SpawnedObject.SetActive(false);
                        target.IsVisible = false;
                        target.IsLocked = false;
                        target.State = TrackingState.None;
                        circuitNeedsUpdate = true;
                    }
                }
            }
        }

        bool allFourOnTable = AreAllFourCardsOnTable();
        switchButtonController?.UpdateVisibilityAndInput(allFourOnTable);

        if (autoUpdateCircuit && circuitNeedsUpdate && currentTime >= nextCircuitCheckTime)
        {
            nextCircuitCheckTime = currentTime + circuitUpdateCadence;
            circuitNeedsUpdate = false;
            TriggerCircuitUpdate();
        }
    }

    private void TriggerCircuitUpdate()
    {
        if (CircuitManager.Instance == null || targetRegistry == null) return;

        CircuitManager.Instance.FindAndConnectAll();

        if (UsesPotentiometer)
        {
            CircuitManager.Instance.TestCircuit();
        }
        else if (switchButtonController != null && switchButtonController.IsSwitchOn)
        {
            CircuitManager.Instance.SetCircuitSwitchPowered(true);
        }

        var allTargets = targetRegistry.AllTargets;
        for (int i = 0; i < allTargets.Count; i++)
        {
            if (allTargets[i].IsVisible)
            {
                allTargets[i].LastTestedPosition = allTargets[i].SpawnedObject.transform.position;
            }
        }

        targetRegistry.RefreshAllTerminalMarkers();
    }

    public bool AreAllFourCardsOnTable()
    {
        return targetRegistry != null && targetRegistry.AreAllFourCardsOnTable();
    }

    public bool IsScreenPointOnActiveContextButton(Vector2 screenPos)
    {
        return switchButtonController != null && switchButtonController.IsScreenPointOnActiveButton(screenPos);
    }

    public void OnContextCircuitButtonClicked()
    {
        switchButtonController?.ToggleSwitch();
    }

    public void ResetAllAnchors()
    {
        targetRegistry?.ResetAllTargets();
        switchButtonController?.ResetSwitchState();

        if (CircuitManager.Instance != null)
        {
            if (!UsesPotentiometer)
            {
                CircuitManager.Instance.SetCircuitSwitchPowered(false);
            }
            CircuitManager.Instance.DisconnectAll();
            CircuitManager.Instance.TestCircuit();
        }

        targetRegistry?.RefreshAllTerminalMarkers();
    }

    public GameObject GetTrackedObject(string referenceImageName)
    {
        if (targetRegistry == null) return null;
        TrackedTargetData target = targetRegistry.FindTargetData(referenceImageName);
        return target != null ? target.SpawnedObject : null;
    }

    public void RequestRefocus()
    {
        cameraOptimizer?.ApplyCameraSettings(forceAutoFocus, optimizeCameraResolution);
    }

    private void OnGUI()
    {
        if (!enableDeveloperDebugHUD || targetRegistry == null) return;

        ARTrackingDebugHUD.DrawHUD(
            true,
            targetRegistry.AllTargets,
            freezeDuration,
            snapToHorizontalPlane,
            cachedResetAllAnchorsAction);
    }
}
