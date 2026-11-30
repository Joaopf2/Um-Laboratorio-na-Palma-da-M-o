using UnityEngine;

/// <summary>
/// Sistema de feedback pedagógico e sensorial adaptado para estudantes com TEA (Autismo):
/// exibe o checklist passo a passo (Task Analysis), banner de reforço positivo calmo e controle global de som.
/// </summary>
public class TEAFeedbackManager : MonoBehaviour
{
    public const string AudioPrefKey = "LabNaMao_AudioEnabled";

    public static TEAFeedbackManager Instance { get; private set; }
    public static bool IsAudioEnabled { get; private set; } = true;

    public static void ApplyGlobalAudioState(bool enabled)
    {
        IsAudioEnabled = enabled;
        AudioListener.pause = false;
        AudioListener.volume = enabled ? 1f : 0f;
        PlayerPrefs.SetInt(AudioPrefKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    [Header("Configurações Sensoriais de Áudio")]
    [SerializeField] private bool audioEnabled = true;
    [Range(0.05f, 0.5f)]
    [SerializeField] private float audioVolume = 0.25f;

    [Header("Reforço Positivo Não-Intrusivo")]
    [SerializeField] private float celebrationBannerDuration = 4.0f;

    [Header("Interface e Apoios Visuais")]
    [SerializeField] private bool showVisualChecklist = true;

    private AudioSource proceduralAudioSource;
    private AudioClip cachedCalmChordClip;
    private MutiplosObjetos cachedTracker;
    private float nextTrackerLookupTime;

    private bool wasCircuitClosedPreviously;
    private float bannerDisplayTimer;
    private bool isBannerVisible;
    private string currentFeedbackMessage = string.Empty;

    private bool hasBattery;
    private bool hasLamp;
    private bool hasResistor;
    private bool hasWire;
    private bool usesPotentiometer;
    private bool isCircuitClosed;

    private bool checklistDirty = true;
    private bool prevHasBattery;
    private bool prevHasLamp;
    private bool prevHasResistor;
    private bool prevHasWire;
    private bool prevUsesPotentiometer;
    private bool prevIsCircuitClosed;

    private string cachedStep1 = string.Empty;
    private string cachedStep2 = string.Empty;
    private string cachedStep3 = string.Empty;

    private GUIStyle bannerTextStyle;
    private GUIStyle headerStyle;
    private GUIStyle itemStyle;
    private GUIStyle muteBtnStyle;
    private int lastStyledScreenHeight = -1;

    private void Awake()
    {
        if (Instance == null) Instance = this;

        bool savedAudio = PlayerPrefs.GetInt(AudioPrefKey, audioEnabled ? 1 : 0) == 1;
        audioEnabled = savedAudio;
        ApplyGlobalAudioState(savedAudio);

        SetupProceduralAudio();
    }

    private void OnEnable()
    {
        CircuitManager.OnCircuitEvaluated += HandleCircuitEvaluated;
    }

    private void OnDisable()
    {
        CircuitManager.OnCircuitEvaluated -= HandleCircuitEvaluated;
    }

    private void SetupProceduralAudio()
    {
        proceduralAudioSource = gameObject.GetComponent<AudioSource>();
        if (proceduralAudioSource == null)
        {
            proceduralAudioSource = gameObject.AddComponent<AudioSource>();
        }
        proceduralAudioSource.playOnAwake = false;
        proceduralAudioSource.loop = false;
        proceduralAudioSource.spatialBlend = 0f;
        proceduralAudioSource.volume = audioVolume;
        proceduralAudioSource.mute = !audioEnabled;

        cachedCalmChordClip = CreateCalmChordClip();
    }

    private void HandleCircuitEvaluated(bool isComplete, float intensity)
    {
        if (isCircuitClosed != isComplete)
        {
            isCircuitClosed = isComplete;
            checklistDirty = true;
        }

        if (isComplete && !wasCircuitClosedPreviously)
        {
            TriggerCalmCelebration();
        }

        wasCircuitClosedPreviously = isComplete;
    }

    public void ShowDiagnosticBanner(string message, float duration = 3.0f)
    {
        currentFeedbackMessage = message;
        isBannerVisible = true;
        bannerDisplayTimer = duration;
    }

    private void TriggerCalmCelebration()
    {
        currentFeedbackMessage = "Muito bem! O circuito está completo e funcionando!";
        isBannerVisible = true;
        bannerDisplayTimer = celebrationBannerDuration;

        if (audioEnabled && IsAudioEnabled)
        {
            PlayCalmChord();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            Handheld.Vibrate();
        }
        catch { }
#endif
    }

    // Sintetiza um acorde senoidal suave (Dó Maior 7M) livre de frequências agudas aversivas
    private AudioClip CreateCalmChordClip()
    {
        int sampleRate = 44100;
        float duration = 1.2f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float[] freqs = { 261.63f, 329.63f, 392.00f, 493.88f };

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-3.2f * t);

            float sum = 0f;
            for (int f = 0; f < freqs.Length; f++)
            {
                sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
            }

            samples[i] = (sum / freqs.Length) * envelope * audioVolume;
        }

        AudioClip clip = AudioClip.Create("CalmChord", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void PlayCalmChord()
    {
        if (proceduralAudioSource == null) return;
        if (cachedCalmChordClip == null)
        {
            cachedCalmChordClip = CreateCalmChordClip();
        }

        proceduralAudioSource.clip = cachedCalmChordClip;
        proceduralAudioSource.Play();
    }

    private void Update()
    {
        if (cachedTracker == null && Time.unscaledTime >= nextTrackerLookupTime)
        {
            cachedTracker = FindAnyObjectByType<MutiplosObjetos>();
            nextTrackerLookupTime = Time.unscaledTime + 0.5f;
        }

        if (cachedTracker != null)
        {
            usesPotentiometer = cachedTracker.UsesPotentiometer;

            GameObject batObj = cachedTracker.GetTrackedObject("bateria");
            hasBattery = batObj != null && batObj.activeSelf;

            GameObject lampObj = cachedTracker.GetTrackedObject("lampada");
            hasLamp = lampObj != null && lampObj.activeSelf;

            string thirdCardName = usesPotentiometer ? "potentiometer_3d" : "resistor";
            GameObject resObj = cachedTracker.GetTrackedObject(thirdCardName);
            hasResistor = resObj != null && resObj.activeSelf;

            GameObject wireObj = cachedTracker.GetTrackedObject("cabo");
            if (wireObj == null) wireObj = cachedTracker.GetTrackedObject("cabo 0");
            hasWire = wireObj != null && wireObj.activeSelf;

            if (hasBattery != prevHasBattery ||
                hasLamp != prevHasLamp ||
                hasResistor != prevHasResistor ||
                hasWire != prevHasWire ||
                usesPotentiometer != prevUsesPotentiometer ||
                isCircuitClosed != prevIsCircuitClosed)
            {
                checklistDirty = true;
            }
        }

        if (checklistDirty)
        {
            RebuildChecklistStrings();
        }

        if (isBannerVisible)
        {
            bannerDisplayTimer -= Time.deltaTime;
            if (bannerDisplayTimer <= 0f)
            {
                isBannerVisible = false;
            }
        }
    }

    private void RebuildChecklistStrings()
    {
        checklistDirty = false;
        prevHasBattery = hasBattery;
        prevHasLamp = hasLamp;
        prevHasResistor = hasResistor;
        prevHasWire = hasWire;
        prevUsesPotentiometer = usesPotentiometer;
        prevIsCircuitClosed = isCircuitClosed;

        bool allFourOnTable = hasBattery && hasLamp && hasResistor && hasWire;
        string resistorOrPotName = usesPotentiometer ? "Potenciômetro" : "Resistor";

        cachedStep1 = hasBattery
            ? "<color=#10B981>[OK] 1. Bateria posicionada</color>"
            : "<color=#94A3B8>[ ] 1. Coloque a Bateria na mesa</color>";

        cachedStep2 = allFourOnTable
            ? "<color=#10B981>[OK] 2. As 4 cartas estão na mesa!</color>"
            : (!hasLamp ? "<color=#94A3B8>[ ] 2. Coloque a Lâmpada na mesa</color>"
            : (!hasResistor ? $"<color=#94A3B8>[ ] 2. Coloque o {resistorOrPotName} na mesa</color>"
            : "<color=#94A3B8>[ ] 2. Coloque o Cabo na mesa</color>"));

        cachedStep3 = isCircuitClosed
            ? (usesPotentiometer
                ? "<color=#FDE047>[OK] 3. Aceso! Toque no Potenciômetro 3D para regular</color>"
                : "<color=#FDE047>[OK] 3. Circuito fechado e aceso!</color>")
            : (allFourOnTable
                ? (usesPotentiometer
                    ? "<color=#38BDF8>>> 3. Conecte as 4 cartas (+ e -) e toque no Potenciômetro 3D!</color>"
                    : "<color=#38BDF8>>> 3. Aperte o interruptor na parte inferior da tela!</color>")
                : "<color=#94A3B8>[ ] 3. Alinhe as 4 cartas na mesa</color>");
    }

    public void ToggleAudio()
    {
        audioEnabled = !audioEnabled;
        ApplyGlobalAudioState(audioEnabled);

        if (proceduralAudioSource != null)
        {
            proceduralAudioSource.mute = !audioEnabled;
        }
    }

    private void EnsureStylesInitialized(int screenH)
    {
        if (bannerTextStyle != null && lastStyledScreenHeight == screenH) return;
        lastStyledScreenHeight = screenH;

        bannerTextStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(screenH * 0.021f), 15, 25),
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        bannerTextStyle.normal.textColor = new Color(0.99f, 0.88f, 0.28f, 1f);

        headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(screenH * 0.018f), 14, 20),
            richText = true
        };
        headerStyle.normal.textColor = new Color(0.58f, 0.64f, 0.72f, 1f);

        itemStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Clamp(Mathf.RoundToInt(screenH * 0.016f), 13, 18),
            richText = true
        };

        muteBtnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(Mathf.RoundToInt(screenH * 0.017f), 14, 19),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
    }

    private void OnGUI()
    {
        if (PotentiometerUI.Instance != null && PotentiometerUI.Instance.IsOpen) return;

        int screenW = Screen.width;
        int screenH = Screen.height;
        EnsureStylesInitialized(screenH);

        if (showVisualChecklist)
        {
            float checkW = Mathf.Clamp(screenW - 180f, 240f, 380f);
            const float checkH = 140f;
            Rect checkRect = new Rect(20f, 24f, checkW, checkH);

            GUI.color = new Color(0.12f, 0.16f, 0.23f, 0.88f);
            GUI.Box(checkRect, GUIContent.none);

            GUI.color = Color.white;
            GUILayout.BeginArea(checkRect);
            GUILayout.Space(8);
            GUILayout.Label("<b>Passo a Passo do Desafio:</b>", headerStyle);
            GUILayout.Space(4);
            GUILayout.Label(cachedStep1, itemStyle);
            GUILayout.Label(cachedStep2, itemStyle);
            GUILayout.Label(cachedStep3, itemStyle);
            GUILayout.EndArea();
        }

        float muteY = showVisualChecklist ? 172f : 24f;
        Rect muteRect = new Rect(20f, muteY, 195f, 44f);

        bool soundOn = IsAudioEnabled;
        GUI.color = soundOn
            ? new Color(0.06f, 0.72f, 0.51f, 0.94f)
            : new Color(0.28f, 0.34f, 0.42f, 0.94f);
        muteBtnStyle.normal.textColor = Color.white;

        string audioLabel = soundOn ? "SOM: LIGADO" : "SOM: MUDO";
        if (GUI.Button(muteRect, audioLabel, muteBtnStyle))
        {
            ToggleAudio();
        }

        if (isBannerVisible)
        {
            float bannerW = Mathf.Min(screenW * 0.92f, 620f);
            const float bannerH = 68f;
            float bannerY = showVisualChecklist ? 226f : 80f;
            Rect bannerRect = new Rect((screenW - bannerW) * 0.5f, bannerY, bannerW, bannerH);

            GUI.color = new Color(0.06f, 0.09f, 0.16f, 0.94f);
            GUI.Box(bannerRect, GUIContent.none);

            GUI.color = new Color(0.06f, 0.72f, 0.51f, 1f);
            GUI.Label(bannerRect, currentFeedbackMessage, bannerTextStyle);
        }

        GUI.color = Color.white;
    }
}
