using UnityEngine;
using UnityEngine.EventSystems;  // Necessário para detectar toques

public class TouchInteraction : MonoBehaviour
{
    // Referência para o script que controla o circuito
    private CircuitController circuitController;
    
    void Start()
    {
        // Encontra o objeto que tem o script CircuitController na cena
        // FindObjectOfType procura automaticamente
        circuitController = FindObjectOfType<CircuitController>();
        
        // Se não encontrar, mostra erro
        if (circuitController == null)
        {
            Debug.LogError("CircuitController não encontrado na cena!");
        }
    }
    
    void Update()
    {
        // Update roda a cada frame (cerca de 60 vezes por segundo)
        
        // Verifica se tem pelo menos um toque na tela
        if (Input.touchCount > 0)
        {
            // Pega o primeiro toque (índice 0)
            Touch touch = Input.GetTouch(0);
            
            // Verifica se o toque acabou de começar (fase Began)
            if (touch.phase == TouchPhase.Began)
            {
                // Cria um raio que sai da câmera na direção do toque
                Ray ray = Camera.main.ScreenPointToRay(touch.position);
                RaycastHit hit;
                
                // Dispara o raio e verifica se acertou algum objeto
                if (Physics.Raycast(ray, out hit))
                {
                    // Se acertou, verifica se o objeto atingido é este (o próprio objeto)
                    if (hit.collider.gameObject == gameObject)
                    {
                        // Verifica qual objeto foi tocado pelo nome
                        if (gameObject.name.Contains("Bateria"))
                        {
                            circuitController.ConectarBateria();
                        }
                        else if (gameObject.name.Contains("Resistor"))
                        {
                            circuitController.ConectarResistor();
                        }
                    }
                }
            }
        }
    }
}