using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Configura e otimiza o hardware AR: limite de imagens móveis no ARCore, resolução/FPS da câmera, autofoco e raycast de plano.
/// </summary>
public class ARCameraOptimizer
{
    private readonly MonoBehaviour host;
    private readonly ARTrackedImageManager trackedImageManager;
    private ARCameraManager cameraManager;
    private ARRaycastManager raycastManager;
    private ARPlaneManager planeManager;
    private Camera arCamera;

    private static readonly List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();

    private bool cameraConfigApplied;
    private bool capacityAppliedToSubsystem;

    public ARCameraOptimizer(MonoBehaviour hostComponent, ARTrackedImageManager imageManager, ARCameraManager camManager, Camera mainArCamera)
    {
        host = hostComponent;
        trackedImageManager = imageManager;
        cameraManager = camManager;
        arCamera = mainArCamera;
    }

    public void EnsureRaycastAndPlaneSystems(bool snapToHorizontalPlane)
    {
        if (!snapToHorizontalPlane || host == null) return;

        raycastManager = host.GetComponent<ARRaycastManager>();
        if (raycastManager == null) raycastManager = UnityEngine.Object.FindAnyObjectByType<ARRaycastManager>();
        if (raycastManager == null && host.transform.parent != null) raycastManager = host.transform.parent.GetComponent<ARRaycastManager>();
        if (raycastManager == null)
        {
            raycastManager = host.gameObject.AddComponent<ARRaycastManager>();
        }

        planeManager = host.GetComponent<ARPlaneManager>();
        if (planeManager == null) planeManager = UnityEngine.Object.FindAnyObjectByType<ARPlaneManager>();
        if (planeManager == null && host.transform.parent != null) planeManager = host.transform.parent.GetComponent<ARPlaneManager>();
        if (planeManager == null)
        {
            planeManager = host.gameObject.AddComponent<ARPlaneManager>();
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        }
    }

    public void ApplyARCoreTrackingCapacity(int maxNumberOfMovingImages)
    {
        if (trackedImageManager == null) return;

        trackedImageManager.requestedMaxNumberOfMovingImages = maxNumberOfMovingImages;

        if (trackedImageManager.subsystem != null)
        {
            trackedImageManager.subsystem.requestedMaxNumberOfMovingImages = maxNumberOfMovingImages;
            capacityAppliedToSubsystem = true;
        }
    }

    public void EnsureSubsystemCapacityOnUpdate(int maxNumberOfMovingImages, bool forceAutoFocus)
    {
        if (!capacityAppliedToSubsystem && trackedImageManager != null && trackedImageManager.subsystem != null)
        {
            trackedImageManager.subsystem.requestedMaxNumberOfMovingImages = maxNumberOfMovingImages;
            capacityAppliedToSubsystem = true;
        }

        if (forceAutoFocus && cameraManager != null && Time.frameCount % 180 == 0)
        {
            cameraManager.autoFocusRequested = true;
        }
    }

    public void ApplyCameraSettings(bool forceAutoFocus, bool optimizeCameraResolution)
    {
        if (cameraManager == null)
        {
            cameraManager = UnityEngine.Object.FindAnyObjectByType<ARCameraManager>();
        }

        if (cameraManager == null) return;

        if (forceAutoFocus)
        {
            cameraManager.autoFocusRequested = true;
        }

        // Seleciona a maior resolução com framerate estável (24-40 fps) para leitura nítida dos cartões de 8cm
        if (optimizeCameraResolution && cameraManager.subsystem != null)
        {
            try
            {
                using (var configs = cameraManager.GetConfigurations(Allocator.Temp))
                {
                    if (configs.IsCreated && configs.Length > 0)
                    {
                        XRCameraConfiguration bestConfig = configs[0];
                        int bestScore = -1;

                        for (int i = 0; i < configs.Length; i++)
                        {
                            var cfg = configs[i];
                            int score = cfg.width * cfg.height;

                            if (cfg.framerate.HasValue && cfg.framerate.Value >= 24 && cfg.framerate.Value <= 40)
                            {
                                score += 1000000;
                            }

                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestConfig = cfg;
                            }
                        }

                        if (bestScore > 0 && (!cameraConfigApplied || cameraManager.currentConfiguration != bestConfig))
                        {
                            cameraManager.currentConfiguration = bestConfig;
                            cameraConfigApplied = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ARCameraOptimizer] Não foi possível ajustar configuração de câmera: {ex.Message}");
            }
        }
    }

    public void SnapPoseToTabletop(bool snapToHorizontalPlane, ref Vector3 position, ref Quaternion rotation)
    {
        if (!snapToHorizontalPlane || raycastManager == null) return;

        Ray ray = new Ray(position + Vector3.up * 0.15f, Vector3.down);
        s_Hits.Clear();
        if (raycastManager.Raycast(ray, s_Hits, TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds))
        {
            Pose hitPose = s_Hits[0].pose;
            if (Mathf.Abs(hitPose.position.y - position.y) <= 0.06f)
            {
                position.y = hitPose.position.y;
            }
        }
    }

    public bool IsTargetInCameraFrustum(Vector3 worldPos)
    {
        if (arCamera == null)
        {
            arCamera = Camera.main;
            if (arCamera == null)
            {
                var camObj = GameObject.FindWithTag("MainCamera");
                if (camObj != null) arCamera = camObj.GetComponent<Camera>();
            }
        }

        if (arCamera == null) return true;

        Vector3 vp = arCamera.WorldToViewportPoint(worldPos);
        return vp.z > 0.05f && vp.x >= -0.2f && vp.x <= 1.2f && vp.y >= -0.2f && vp.y <= 1.2f;
    }
}
