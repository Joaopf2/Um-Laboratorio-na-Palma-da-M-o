using UnityEngine;

/// <summary>
/// Controla os efeitos sonoros da bancada do potenciômetro (cliques de rotação com pitch variável e som de abertura/fechamento).
/// </summary>
public class PotentiometerAudioController : MonoBehaviour
{
    [SerializeField] private AudioClip rotateTickSound;
    [SerializeField] [Range(0f, 1f)] private float rotateSoundVolume = 0.80f;
    [SerializeField] [Range(20, 80)] private int rotaryAudioSteps = 45;
    [SerializeField] private AudioClip panelToggleSound;

    private AudioSource audioSource;
    private int lastAudioTickStep = -1;
    private float lastAudioTickTime = -10f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    public void ResetStep(float normalizedValue)
    {
        int steps = Mathf.Max(20, rotaryAudioSteps);
        lastAudioTickStep = Mathf.RoundToInt(normalizedValue * steps);
    }

    public void PlayRotaryTick(float normalizedValue)
    {
        if (audioSource == null || rotateTickSound == null || rotateSoundVolume <= 0f) return;

        int steps = Mathf.Max(20, rotaryAudioSteps);
        int currentStep = Mathf.RoundToInt(normalizedValue * steps);
        if (currentStep == lastAudioTickStep) return;

        lastAudioTickStep = currentStep;

        float now = Time.unscaledTime;
        if (now - lastAudioTickTime < 0.024f) return;
        lastAudioTickTime = now;

        // Modula o pitch proporcionalmente ao brilho (0% a 100%)
        audioSource.pitch = Mathf.Lerp(0.80f, 1.38f, Mathf.Clamp01(normalizedValue));
        audioSource.PlayOneShot(rotateTickSound, rotateSoundVolume);
    }

    public void PlayPanelToggle(float pitch)
    {
        if (audioSource == null || panelToggleSound == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(panelToggleSound, 0.55f);
    }
}

