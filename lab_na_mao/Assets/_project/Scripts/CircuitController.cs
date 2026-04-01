using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CircuitController : MonoBehaviour
{

    public GameObject bateria;
    public GameObject resistor;
    public GameObject lampada;
    
    public GameObject fioBateriaResistor;
    public GameObject fioResistorLampada;

    public Material Mat_Lampada_Acesa;
    public Material Mat_Lampada_Apagada;

    public bool bateriaconectada = false;
    public bool resistorconectada = false;

     private Renderer lampadaRenderer;

    void Start()
    {
        lampadaRenderer = lampada.GetComponent<Renderer>();
        AtualizarLampada();

        if (fioBateriaResistor != null)
            fioBateriaResistor.SetActive(false);
        
        if (fioResistorLampada != null)
            fioResistorLampada.SetActive(false);


    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void AtualizarLampada()
    {
        bool circuitoCompleto = bateriaconectada && resistorconectada;

        if (circuitoCompleto)
        {
            lampadaRenderer.material = Mat_Lampada_Acesa;
            Debug.Log("Ligou essa Bomba");
        }
        else
        {
            lampadaRenderer.material = Mat_Lampada_Apagada;
            Debug.Log("Desligado");
        }
    }

    public void ConectarBateria()
    {
        bateriaconectada = !bateriaconectada;

        if(fioBateriaResistor != null)
            fioBateriaResistor.SetActive(bateriaconectada);

        AtualizarLampada();
        Debug.Log("Bateria: " + (bateriaconectada ? "Conectada" : "Desconectada"));
            
        
    }

    public void ConectarResistor()
    {
        resistorconectada = !resistorconectada;

        if(fioResistorLampada != null)
            fioResistorLampada.SetActive(resistorconectada);
        
        AtualizarLampada();
        Debug.Log("Resistor: " + (resistorconectada ? "Conectado" : "Desconectado"));
    }

    
}
