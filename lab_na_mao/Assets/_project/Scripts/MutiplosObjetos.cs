using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class MutiplosObjetos : MonoBehaviour
{
    // gera o prefab de acordo com a imagem rastreada
    [SerializeField] List<GameObject> prefabsToSpawn = new List<GameObject>();

    // ARTrackedImageManager para gerenciar imagens rastreadas
    private ARTrackedImageManager trackedImageManager;
    // Dicionário para armazenar os objetos AR instanciados
    private Dictionary<string, GameObject> arObjects;

    private void Start()
    {
        trackedImageManager = GetComponent<ARTrackedImageManager>();
        if (trackedImageManager == null) return;
        trackedImageManager.trackedImagesChanged += OnImagesTrackedChanged; // Corrigido: trackedImagesChanged
        arObjects = new Dictionary<string, GameObject>();
        SetupSceneElements();
    }

    private void OnDestroy() // Corrigido: OnDestroy
    {
        if (trackedImageManager != null)
            trackedImageManager.trackedImagesChanged -= OnImagesTrackedChanged; // Corrigido: trackedImagesChanged e RemoveListener
    }

    private void SetupSceneElements()
    {
        foreach (var prefab in prefabsToSpawn)
        {
            var arObject = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            arObject.name = prefab.name;
            arObject.gameObject.SetActive(false);
            arObjects.Add(prefab.name, arObject);
        }        
    }

    // Corrigido: nome do método com I maiúsculo
    private void OnImagesTrackedChanged(ARTrackedImagesChangedEventArgs eventArgs) // Corrigido: tipo não genérico
    {
        foreach (var trackedImage in eventArgs.added)
        {
            UpdateTrackedImage(trackedImage); // Corrigido: UpdateTrackedImage
        }

        foreach (var trackedImage in eventArgs.updated)
        {
            UpdateTrackedImage(trackedImage); // Corrigido: UpdateTrackedImage
        }

        foreach (var trackedImage in eventArgs.removed)
        {
            // Corrigido: passar trackedImage diretamente, não trackedImage.value
            if (arObjects.ContainsKey(trackedImage.referenceImage.name))
            {
                arObjects[trackedImage.referenceImage.name].gameObject.SetActive(false);
            }
        }
    }

    private void UpdateTrackedImage(ARTrackedImage trackedImage)
    {
        if(trackedImage == null) return;
        if (trackedImage.trackingState is TrackingState.Limited or TrackingState.None)
        {
            arObjects[trackedImage.referenceImage.name].gameObject.SetActive(false);
            return;
        }
        arObjects[trackedImage.referenceImage.name].gameObject.SetActive(true);
        arObjects[trackedImage.referenceImage.name].transform.position = trackedImage.transform.position;
        arObjects[trackedImage.referenceImage.name].transform.rotation = trackedImage.transform.rotation;
    }
    
}