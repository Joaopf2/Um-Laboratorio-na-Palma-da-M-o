using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerencia o circuito elétrico: conexões entre componentes, validação do caminho e feedback visual.
/// </summary>
public class CircuitManager : MonoBehaviour
{
    [Header("Configurações do Circuito")]
    public float connectionRadius = 0.5f;      // Raio máximo para conectar dois pontos
    public Material lampOnMaterial;            // Material da lâmpada quando acesa

    private Material originalLampMaterial;     // Material original da lâmpada (para restaurar)

    /// <summary>
    /// Inicialização: guarda o material original da lâmpada para poder restaurar depois.
    /// </summary>
    void Start()
    {
        // Procura o primeiro componente do tipo Lâmpada
        CircuitComponent lamp = FindComponentOfType(ComponentType.Lamp);
        if (lamp != null)
        {
            // Tenta pegar o renderer do filho (onde o material está aplicado)
            var renderer = lamp.GetComponentInChildren<MeshRenderer>();
            if (renderer != null)
            {
                originalLampMaterial = renderer.material; // Salva o material original
            }
        }
    }

    /// <summary>
    /// Busca um componente pelo tipo especificado.
    /// </summary>
    /// <param name="targetType">Tipo do componente (Bateria, Lâmpada, etc.)</param>
    /// <returns>O primeiro componente encontrado ou null</returns>
    public CircuitComponent FindComponentOfType(ComponentType targetType)
    {
        CircuitComponent[] allComponents = FindObjectsOfType<CircuitComponent>();
        foreach (var comp in allComponents)
        {
            if (comp.type == targetType)
                return comp;
        }
        return null;
    }

    /// <summary>
    /// Desconecta todos os pontos de conexão do circuito.
    /// Usado antes de recalcular as conexões.
    /// </summary>
    public void DisconnectAll()
    {
        ConnectorPoint[] allPoints = FindObjectsOfType<ConnectorPoint>();
        foreach (var point in allPoints)
        {
            point.Disconnect(); // Remove qualquer conexão existente
        }
    }

    /// <summary>
    /// Encontra e conecta automaticamente pontos de conexão próximos entre si.
    /// Usa o raio de conexão definido em connectionRadius.
    /// </summary>
    public void FindAndConnectAll()
    {
        // Limpa todas as conexões antigas
        DisconnectAll();

        ConnectorPoint[] allPoints = FindObjectsOfType<ConnectorPoint>();

        // Para cada ponto, tenta encontrar o melhor parceiro próximo
        foreach (var point in allPoints)
        {
            // Se já está conectado, pula
            if (point.connectedTo != null) continue;

            ConnectorPoint bestOther = null;
            float bestDist = connectionRadius; // Distância máxima permitida

            // Procura entre todos os outros pontos
            foreach (var other in allPoints)
            {
                // Ignora o próprio ponto
                if (other == point) continue;
                // Ignora pontos já conectados
                if (other.connectedTo != null) continue;
                // Ignora pontos do mesmo componente (não conectamos internamente)
                if (other.owner != null && point.owner != null && other.owner == point.owner) continue;

                // Calcula a distância entre os pontos
                float d = Vector3.Distance(point.transform.position, other.transform.position);
                if (d < bestDist) // Se for a menor distância até agora
                {
                    bestDist = d;
                    bestOther = other;
                }
            }

            // Se encontrou um parceiro válido, conecta
            if (bestOther != null)
            {
                point.ConnectTo(bestOther);
                Debug.Log($"🔗 Conectado: [{point.owner?.name ?? "Sem Dono"} -> {point.name}] com [{bestOther.owner?.name ?? "Sem Dono"} -> {bestOther.name}]");
            }
        }
    }

    /// <summary>
    /// Verifica se o circuito está completo (fechado) e contém uma lâmpada.
    /// </summary>
    /// <returns>True se o circuito estiver completo e com lâmpada</returns>
    public bool IsCircuitComplete()
    {
        // 1. Encontra a bateria
        CircuitComponent battery = FindComponentOfType(ComponentType.Battery);
        if (battery == null || battery.connectors == null || battery.connectors.Count < 2)
        {
            Debug.LogWarning("⚠️ Bateria não encontrada ou conectores insuficientes.");
            return false;
        }

        // 2. Pega os terminais positivo e negativo
        ConnectorPoint positive = battery.connectors[0 ];
        ConnectorPoint negative = battery.connectors[1];

        if (positive == null || negative == null)
        {
            Debug.LogWarning("❌ Um dos terminais da bateria está nulo.");
            return false;
        }

        // 3. Verifica se o polo positivo tem conexão externa
        if (positive.connectedTo == null)
        {
            Debug.Log("❌ O polo inicial da bateria não possui conexão externa.");
            return false;
        }

        // 4. Prepara estruturas para a busca DFS (busca em profundidade)
        HashSet<ConnectorPoint> visitedInPath = new HashSet<ConnectorPoint>();
        List<CircuitComponent> componentsInPath = new List<CircuitComponent>();

        // Marca o polo positivo como visitado e adiciona a bateria ao caminho
        visitedInPath.Add(positive);
        componentsInPath.Add(battery);

        Debug.Log("🔍 Iniciando rastreamento do circuito...");

        // 5. Inicia a busca a partir do ponto conectado ao positivo, tentando chegar ao negativo
        bool circuitClosed = DFS(positive.connectedTo, negative, visitedInPath, componentsInPath, 1);

        // 6. Verifica se o caminho encontrado contém uma lâmpada
        bool hasLamp = componentsInPath.Exists(c => c.type == ComponentType.Lamp);

        Debug.Log($"📊 Diagnóstico final -> Circuito Fechado: {circuitClosed} | Contém Carga/Lâmpada: {hasLamp}");

        // 7. O circuito é válido se estiver fechado E tiver uma lâmpada
        return circuitClosed && hasLamp;
    }

    /// <summary>
    /// Busca em profundidade (DFS) para encontrar um caminho entre dois pontos.
    /// Usa backtracking para explorar todas as possibilidades.
    /// </summary>
    /// <param name="currentPoint">Ponto atual da busca</param>
    /// <param name="target">Ponto alvo (terminal negativo da bateria)</param>
    /// <param name="visited">Conjunto de pontos já visitados no caminho atual</param>
    /// <param name="pathComponents">Lista de componentes no caminho atual</param>
    /// <param name="depth">Profundidade atual (para evitar loops infinitos)</param>
    /// <returns>True se encontrou um caminho até o alvo</returns>
    private bool DFS(ConnectorPoint currentPoint, ConnectorPoint target, HashSet<ConnectorPoint> visited, List<CircuitComponent> pathComponents, int depth)
    {
        const int MAX_DEPTH = 50; // Limite de segurança para evitar loops
        if (depth > MAX_DEPTH)
        {
            Debug.LogWarning("⚠️ Limite de profundidade de busca atingido.");
            return false;
        }

        if (currentPoint == null) return false;

        // Debug para visualizar a profundidade da busca
        string indent = new string('-', depth * 2);
        Debug.Log($"{indent}> Passo {depth}: Entrando em [{currentPoint.owner?.name} > {currentPoint.name}]");

        // CASO BASE: Chegou ao terminal alvo (negativo)
        if (currentPoint == target)
        {
            Debug.Log($"{indent}🎯 Terminal alvo atingido com sucesso: [{target.owner?.name} > {target.name}]");
            return true;
        }

        // Evita ciclos: se já visitou este ponto, não prossegue
        if (visited.Contains(currentPoint))
        {
            return false;
        }

        // Marca o ponto atual como visitado
        visited.Add(currentPoint);
        CircuitComponent currentComp = currentPoint.owner;

        // Adiciona o componente ao caminho se ainda não estiver
        if (currentComp != null && !pathComponents.Contains(currentComp))
        {
            pathComponents.Add(currentComp);
        }

        // EXPLORAÇÃO: Navega pelos outros conectores do mesmo componente
        if (currentComp != null && currentComp.connectors != null)
        {
            foreach (var internalConn in currentComp.connectors)
            {
                // Ignora o próprio ponto ou conexões nulas
                if (internalConn == null || internalConn == currentPoint) continue;
                if (internalConn.connectedTo == null) continue;

                // Não segue para conexões já visitadas no caminho atual
                if (visited.Contains(internalConn)) continue;

                visited.Add(internalConn);

                // RECURSÃO: Avança para o componente externo conectado a este conector
                if (DFS(internalConn.connectedTo, target, visited, pathComponents, depth + 1))
                {
                    return true; // Encontrou o caminho
                }

                // BACKTRACKING: Remove o conector interno se esta ramificação falhou
                visited.Remove(internalConn);
            }
        }

        // BACKTRACKING: Remove o ponto atual e seu componente se a rota falhou
        visited.Remove(currentPoint);
        if (currentComp != null && pathComponents.Contains(currentComp))
        {
            pathComponents.Remove(currentComp);
        }

        return false; // Nenhum caminho encontrado por esta rota
    }

    /// <summary>
    /// Método público para testar o circuito:
    /// - Reconecta todos os componentes
    /// - Verifica se o circuito está completo
    /// - Atualiza visualmente a lâmpada (acesa/apagada)
    /// </summary>
    // Adicione/substitua este trecho em CircuitManager.cs
    public void TestCircuit()
    {
        FindAndConnectAll();
        bool isWorking = IsCircuitComplete();

        CircuitComponent lamp = FindComponentOfType(ComponentType.Lamp);
        if (lamp == null) return;

        var renderer = lamp.GetComponentInChildren<MeshRenderer>();
        var lightComponent = lamp.GetComponentInChildren<Light>();

        if (renderer == null) return;

         // Obtém o valor do potenciômetro se ele existir
        Potentiometer pot = FindComponentOfType(ComponentType.Potentiometer) as Potentiometer;
        float intensity = (pot != null) ? pot.resistanceValue : 1f;

        // Só acende se o circuito estiver fechado E a intensidade for maior que o limiar mínimo (1%)
        if (isWorking && intensity > 0.01f)
        {
            if (lampOnMaterial != null)
            {
                renderer.material = lampOnMaterial;
                renderer.material.EnableKeyword("_EMISSION");
                renderer.material.SetColor("_EmissionColor", Color.yellow * Mathf.LinearToGammaSpace(intensity));
            }

            if (lightComponent != null)
            {
                lightComponent.enabled = true;
                lightComponent.intensity = intensity * 2f;
            }

            Debug.Log($"💡 Lâmpada ACESA com intensidade: {intensity * 100:F0}%");
        }
        else
        {
            // Restaura o material original (apagado) e desliga a fonte de luz
            if (originalLampMaterial != null)
            {
                renderer.material = originalLampMaterial;
            }

            if (lightComponent != null)
            {
                lightComponent.enabled = false;
            }

            Debug.Log("⚫ Lâmpada APAGADA (Intensidade 0% ou circuito aberto).");
        }
    }
}