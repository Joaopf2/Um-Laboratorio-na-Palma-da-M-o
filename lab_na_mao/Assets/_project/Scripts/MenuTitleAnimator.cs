using TMPro;
using UnityEngine;

/// <summary>
/// Anima individualmente os vértices e cores das letras do título do projeto no visor LCD do Menu Principal.
/// </summary>
public class MenuTitleAnimator
{
    private readonly float menuOpenTime;

    public MenuTitleAnimator(float openTime)
    {
        menuOpenTime = openTime;
    }

    public void AnimateLetters(
        TMP_Text projectTitleText,
        float letterWaveSpeed,
        float letterWaveAmplitude,
        float letterTiltAmplitude)
    {
        if (projectTitleText == null) return;

        projectTitleText.ForceMeshUpdate();
        TMP_TextInfo textInfo = projectTitleText.textInfo;
        int charCount = textInfo.characterCount;
        if (charCount == 0) return;

        float t = Time.unscaledTime;
        float entranceT = Mathf.Clamp01((t - menuOpenTime) / 0.85f);

        Color32 topGold = new Color32(255, 251, 235, 255);
        Color32 bottomAmber = new Color32(252, 211, 77, 255);
        Color32 electricCrest = new Color32(125, 211, 252, 255);

        for (int i = 0; i < charCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int matIndex = charInfo.materialReferenceIndex;
            int vertIndex = charInfo.vertexIndex;

            Vector3[] verts = textInfo.meshInfo[matIndex].vertices;
            Color32[] cols = textInfo.meshInfo[matIndex].colors32;

            Vector3 charCenter = (verts[vertIndex] + verts[vertIndex + 2]) * 0.5f;

            float phase = t * letterWaveSpeed - i * 0.30f;
            float waveSin = Mathf.Sin(phase);
            float waveCos = Mathf.Cos(phase * 0.75f);
            float crest = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2.8f - i * 0.25f), 4f);

            float charEntrance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((entranceT * 1.4f) - (i * 0.018f)));
            float scale = charEntrance * (1.0f + 0.13f * crest);
            float angleDeg = Mathf.Sin(t * 2.4f - i * 0.35f) * letterTiltAmplitude;

            Vector3 offset = new Vector3(
                waveCos * 1.4f,
                waveSin * letterWaveAmplitude + crest * 3.5f,
                0f
            );

            Quaternion rot = Quaternion.Euler(0f, 0f, angleDeg);
            Matrix4x4 matrix = Matrix4x4.TRS(offset, rot, new Vector3(scale, scale, 1f));

            // Aplica translação, rotação e escala nos 4 vértices do caractere em torno do seu centro
            for (int v = 0; v < 4; v++)
            {
                Vector3 localPos = verts[vertIndex + v] - charCenter;
                verts[vertIndex + v] = charCenter + matrix.MultiplyPoint3x4(localPos);
            }

            Color32 botCol = Color32.Lerp(bottomAmber, electricCrest, crest * 0.55f);
            Color32 topCol = Color32.Lerp(topGold, electricCrest, crest * 0.35f);

            cols[vertIndex + 0] = botCol;
            cols[vertIndex + 1] = topCol;
            cols[vertIndex + 2] = topCol;
            cols[vertIndex + 3] = botCol;
        }

        for (int m = 0; m < textInfo.meshInfo.Length; m++)
        {
            textInfo.meshInfo[m].mesh.vertices = textInfo.meshInfo[m].vertices;
            textInfo.meshInfo[m].mesh.colors32 = textInfo.meshInfo[m].colors32;
            projectTitleText.UpdateGeometry(textInfo.meshInfo[m].mesh, m);
        }
    }
}
