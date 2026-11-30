using System.Collections;
using UnityEngine;

/// <summary>
/// Controlador enxuto de áudio da tela principal (MainMenu).
/// Gerencia os dois canais AudioSource (música de fundo em loop e efeitos sonoros)
/// reproduzindo diretamente os AudioClips configurados no Inspector da Unity.
/// </summary>
public class MenuAudioController
{
    private readonly MonoBehaviour host;
    private AudioSource musicSource;
    private AudioSource sfxSource;

    private AudioClip backgroundMusicClip;
    private AudioClip welcomeSoundClip;
    private AudioClip buttonClickClip;
    private Coroutine musicFadeCoroutine;

    public MenuAudioController(MonoBehaviour hostComponent)
    {
        host = hostComponent;
    }

    public void Initialize(
        AudioClip configuredBackgroundMusic,
        AudioClip configuredWelcomeSound,
        AudioClip configuredButtonClickSound)
    {
        bool audioAllowed = PlayerPrefs.GetInt(TEAFeedbackManager.AudioPrefKey, 1) == 1;
        AudioListener.pause = false;
        AudioListener.volume = audioAllowed ? 1f : 0f;

        if (host == null) return;

        backgroundMusicClip = configuredBackgroundMusic;
        welcomeSoundClip = configuredWelcomeSound;
        buttonClickClip = configuredButtonClickSound;

        musicSource = host.gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0f;

        sfxSource = host.gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
    }

    public void StartMenuAudio(float welcomeSoundVolume, float musicVolume, float musicFadeInDuration)
    {
        if (sfxSource != null && welcomeSoundClip != null && welcomeSoundVolume > 0f)
        {
            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(welcomeSoundClip, welcomeSoundVolume);
        }

        if (musicSource != null && backgroundMusicClip != null && musicVolume > 0f)
        {
            musicSource.clip = backgroundMusicClip;
            musicSource.volume = 0f;
            musicSource.Play();
            FadeMusicTo(musicVolume, musicFadeInDuration);
        }
    }

    public void PlayButtonClickSound(float buttonClickVolume, float pitch = 1f)
    {
        if (sfxSource == null || buttonClickClip == null || buttonClickVolume <= 0f) return;

        sfxSource.pitch = Mathf.Clamp(pitch, 0.65f, 1.25f);
        sfxSource.PlayOneShot(buttonClickClip, buttonClickVolume);
    }

    public void PlayLockedPadlockSound()
    {
        // Reutiliza o clipe de clique do Inspector com tom mais grave (0.68) para indicar bloqueio
        PlayButtonClickSound(0.85f, 0.68f);
    }

    public void FadeMusicTo(float targetVolume, float duration)
    {
        if (host == null || musicSource == null) return;

        if (musicFadeCoroutine != null)
        {
            host.StopCoroutine(musicFadeCoroutine);
        }
        musicFadeCoroutine = host.StartCoroutine(FadeMusicVolumeRoutine(targetVolume, duration));
    }

    private IEnumerator FadeMusicVolumeRoutine(float targetVolume, float duration)
    {
        if (musicSource == null) yield break;

        if (duration <= 0.01f)
        {
            musicSource.volume = targetVolume;
            yield break;
        }

        float startVolume = musicSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (musicSource == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / duration);
            yield return null;
        }

        if (musicSource != null)
        {
            musicSource.volume = targetVolume;
        }
    }
}
