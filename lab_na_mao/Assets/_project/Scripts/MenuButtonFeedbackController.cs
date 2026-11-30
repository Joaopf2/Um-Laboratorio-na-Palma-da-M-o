using System.Collections;
using UnityEngine;

/// <summary>
/// Controla as animações dos botões de desafio no Menu Principal: flutuação em repouso,
/// compressão elástica ao clicar e vibração mecânica de cadeado trancado no Desafio 3.
/// </summary>
public class MenuButtonFeedbackController
{
    private bool isShakingLockedButton;
    private bool basePositionsCaptured;
    private Vector2 btn1BasePos;
    private Vector2 btn2BasePos;

    public bool IsShakingLockedButton => isShakingLockedButton;

    public void AnimateUnlockedButtonsIdle(RectTransform btn1Rect, RectTransform btn2Rect, bool isTransitioning)
    {
        if (isTransitioning) return;

        if (!basePositionsCaptured)
        {
            if (btn1Rect != null) btn1BasePos = btn1Rect.anchoredPosition;
            if (btn2Rect != null) btn2BasePos = btn2Rect.anchoredPosition;
            basePositionsCaptured = true;
        }

        float t = Time.unscaledTime;

        if (btn1Rect != null)
        {
            float y1 = Mathf.Sin(t * 2.1f) * 3.0f;
            btn1Rect.anchoredPosition = btn1BasePos + new Vector2(0f, y1);
        }

        if (btn2Rect != null)
        {
            float y2 = Mathf.Sin(t * 2.1f + 1.4f) * 3.0f;
            btn2Rect.anchoredPosition = btn2BasePos + new Vector2(0f, y2);
        }
    }

    public IEnumerator ShakeLockedButtonRoutine(RectTransform targetRect)
    {
        if (targetRect == null || isShakingLockedButton) yield break;

        isShakingLockedButton = true;
        Vector2 originPos = targetRect.anchoredPosition;
        float duration = 0.36f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (targetRect == null) break;
            elapsed += Time.unscaledDeltaTime;
            float progress = elapsed / duration;
            float damper = 1f - progress;
            float wave = Mathf.Sin(progress * Mathf.PI * 5f);

            targetRect.anchoredPosition = originPos + new Vector2(wave * 15f * damper, 0f);
            targetRect.localRotation = Quaternion.Euler(0f, 0f, -wave * 4.5f * damper);
            yield return null;
        }

        if (targetRect != null)
        {
            targetRect.anchoredPosition = originPos;
            targetRect.localRotation = Quaternion.identity;
        }

        isShakingLockedButton = false;
    }

    public IEnumerator AnimateButtonPressRoutine(Transform buttonTransform)
    {
        if (buttonTransform == null) yield break;

        Vector3 originalScale = buttonTransform.localScale;
        Vector3 pressedScale = originalScale * 0.93f;
        float halfDuration = 0.075f;

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            if (buttonTransform == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            buttonTransform.localScale = Vector3.Lerp(originalScale, pressedScale, elapsed / halfDuration);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            if (buttonTransform == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            buttonTransform.localScale = Vector3.Lerp(pressedScale, originalScale, elapsed / halfDuration);
            yield return null;
        }

        if (buttonTransform != null)
        {
            buttonTransform.localScale = originalScale;
        }
    }
}
