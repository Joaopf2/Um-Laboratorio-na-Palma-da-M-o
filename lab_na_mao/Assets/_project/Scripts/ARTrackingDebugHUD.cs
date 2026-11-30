using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Renderiza o HUD técnico de diagnóstico de rastreamento AR e o botão de reset da bancada.
/// </summary>
public static class ARTrackingDebugHUD
{
    public static void DrawHUD(
        bool showDebugHUD,
        IReadOnlyList<TrackedTargetData> allTargets,
        float freezeDuration,
        bool snapToHorizontalPlane,
        Action onResetClicked)
    {
        if (!showDebugHUD || allTargets == null) return;
        if (PotentiometerUI.Instance != null && PotentiometerUI.Instance.IsOpen) return;

        GUI.color = Color.white;
        int activeCount = 0;
        for (int i = 0; i < allTargets.Count; i++)
        {
            if (allTargets[i].IsVisible) activeCount++;
        }

        GUILayout.BeginArea(new Rect(20, 235, 420, 270), GUI.skin.box);
        GUILayout.Label($"<b>AR Multi-Tracking</b> ({activeCount}/4 Cartas na Mesa)");
        GUILayout.Label($"Fixação por Origem: <b><color=#00FF66>{freezeDuration:F0}s</color></b> (sem drift lateral)");
        GUILayout.Label($"Mesa (Raycast): <b>{(snapToHorizontalPlane ? "<color=#00FF66>Alinhamento Ativo</color>" : "Desligado")}</b>");
        GUILayout.Space(4);

        for (int i = 0; i < allTargets.Count; i++)
        {
            var t = allTargets[i];
            string status;
            if (t.IsVisible)
            {
                if (t.State == TrackingState.Tracking)
                {
                    status = "<color=#00FF00>● Rastreando</color>";
                }
                else if (t.IsLocked)
                {
                    float remaining = Mathf.Max(0f, freezeDuration - (Time.time - t.LastReliableTrackedTime));
                    status = $"<color=#38BDF8>[Fixo {remaining:F0}s]</color>";
                }
                else
                {
                    status = "<color=#F59E0B>Aguardando</color>";
                }
            }
            else
            {
                status = "<color=#888888>Fora de cena</color>";
            }

            GUILayout.Label($"• {t.CanonicalName}: {status}");
        }

        GUILayout.Space(5);
        if (GUILayout.Button("Limpar / Resetar Bancada", GUILayout.Height(30)))
        {
            onResetClicked?.Invoke();
        }

        GUILayout.EndArea();
    }
}
