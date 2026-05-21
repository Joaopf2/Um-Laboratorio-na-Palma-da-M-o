using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(ARRaycastManager))]
public class PlaceOnPlaceNewInputSystem : MonoBehaviour
{
    [Header("Prefabs para Instanciar")]
    [SerializeField]
     GameObject prefab1; // Primeiro objeto
    [SerializeField]
     GameObject prefab2; // Segundo objeto
    [SerializeField]
     GameObject prefab3; // Terceiro objeto
    
    [Header("Botões da UI")]
    [SerializeField] 
     Button button1; // Botão para selecionar prefab1
    [SerializeField] 
    Button button2; // Botão para selecionar prefab2
    [SerializeField]
     Button button3; // Botão para selecionar prefab3
    
    [SerializeField]
    float moveThreshold = 0.02f;
    
    private GameObject currentPrefab; // Prefab atualmente selecionado
    List<GameObject> spawnedObjects = new List<GameObject>();
    GameObject selectedObject = null;
    TouchControls controls;
    
    bool isDragging = false;
    bool isMoving = false;
    Vector2 startTouchPosition;
    Vector3 startObjectPosition;

    ARRaycastManager aRRaycastManager;
    static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private void Awake()
    {
        aRRaycastManager = GetComponent<ARRaycastManager>();
        controls = new TouchControls();
    }
    
    private void Start()
    {
        // Define o prefab inicial (o primeiro)
        currentPrefab = prefab1;
        
        // Configura os botões
        if (button1 != null)
            button1.onClick.AddListener(() => SelectPrefab(1));
        
        if (button2 != null)
            button2.onClick.AddListener(() => SelectPrefab(2));
        
        if (button3 != null)
            button3.onClick.AddListener(() => SelectPrefab(3));
    }
    
    void SelectPrefab(int prefabIndex)
    {
        switch(prefabIndex)
        {
            case 1:
                currentPrefab = prefab1;
                Debug.Log($"Prefab selecionado: {prefab1.name}");
                break;
            case 2:
                currentPrefab = prefab2;
                Debug.Log($"Prefab selecionado: {prefab2.name}");
                break;
            case 3:
                currentPrefab = prefab3;
                Debug.Log($"Prefab selecionado: {prefab3.name}");
                break;
            default:
                Debug.LogWarning("Índice de prefab inválido!");
                break;
        }
    }
    
    void Update()
    {
        if(Pointer.current == null)
            return;
            
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        var touchPosition = Pointer.current.position.ReadValue();
        
        if (controls.control.touch.WasPressedThisFrame())
        {
            OnTouchBegan(touchPosition);
        }
        
        if (controls.control.touch.IsPressed())
        {
            if (isDragging && selectedObject != null)
            {
                OnTouchDragged(touchPosition);
            }
        }
        
        if (controls.control.touch.WasReleasedThisFrame())
        {
            OnTouchEnded();
        }
    }
    
    void OnTouchBegan(Vector2 touchPosition)
    {
        startTouchPosition = touchPosition;
        
        selectedObject = GetTouchedObject(touchPosition);
        
        if (selectedObject != null)
        {
            isDragging = true;
            isMoving = false;
            startObjectPosition = selectedObject.transform.position;
        }
        else
        {
            // Usa o prefab atual
            if (aRRaycastManager.Raycast(touchPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                var hitPose = hits[0].pose;
                GameObject newObject = Instantiate(currentPrefab, hitPose.position, hitPose.rotation);
                spawnedObjects.Add(newObject);
                selectedObject = newObject;
                
                MakeObjectLookAtCamera(selectedObject);
                isDragging = false;
            }
        }
    }
    
    void OnTouchDragged(Vector2 currentTouchPosition)
    {
        float distance = Vector2.Distance(startTouchPosition, currentTouchPosition);
        
        if (!isMoving && distance > moveThreshold)
        {
            isMoving = true;
        }
        
        if (isMoving && selectedObject != null)
        {
            if (aRRaycastManager.Raycast(currentTouchPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                var hitPose = hits[0].pose;
                selectedObject.transform.position = hitPose.position;
                MakeObjectLookAtCamera(selectedObject);
            }
        }
    }
    
    void OnTouchEnded()
    {
        if (!isMoving && selectedObject != null && !isDragging)
        {
            Debug.Log($"Objeto {selectedObject.name} selecionado");
        }
        
        isDragging = false;
        isMoving = false;
        selectedObject = null;
    }
    
    GameObject GetTouchedObject(Vector2 touchPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(touchPosition);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit))
        {
            GameObject hitObject = hit.collider.gameObject;
            
            while (hitObject.transform.parent != null && !spawnedObjects.Contains(hitObject))
            {
                hitObject = hitObject.transform.parent.gameObject;
            }
            
            if (spawnedObjects.Contains(hitObject))
            {
                return hitObject;
            }
        }
        
        return null;
    }
    
    void MakeObjectLookAtCamera(GameObject obj)
    {
        if (obj != null && Camera.main != null)
        {
            Vector3 lookpos = Camera.main.transform.position - obj.transform.position;
            lookpos.y = 0;
            if (lookpos != Vector3.zero)
            {
                obj.transform.rotation = Quaternion.LookRotation(lookpos);
            }
        }
    }
    
    public void DeleteObject(GameObject obj)
    {
        if (spawnedObjects.Contains(obj))
        {
            spawnedObjects.Remove(obj);
            Destroy(obj);
        }
    }
    
    public void DeleteAllObjects()
    {
        foreach (GameObject obj in spawnedObjects)
        {
            Destroy(obj);
        }
        spawnedObjects.Clear();
        selectedObject = null;
    }

    private void OnEnable() 
    {
        controls.control.Enable();
    }
    
    private void OnDisable()
    {
        controls.control.Disable();
    }
}