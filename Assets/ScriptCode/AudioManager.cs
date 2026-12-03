using UnityEngine;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    [Header("Music Clips")]
    public AudioClip mainBGM;

    [Header("SFX Clips")]
    public AudioClip reputationUpSFX;
    public AudioClip clickSFX;
    public AudioClip buildingSFX;

    [Header("Settings UI")]
    public Slider bgmVolumeSlider;
    public Slider sfxVolumeSlider;

    private const string BGM_VOLUME_KEY = "BGMVolume";
    private const string SFX_VOLUME_KEY = "SFXVolume";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
        }

        if (sfxSource == null || sfxSource == bgmSource)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
    }

    void Start()
    {
        float savedBGMVolume = PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 1f);
        SetBGMVolume(savedBGMVolume);

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.minValue = 0f;
            bgmVolumeSlider.maxValue = 1f;
            bgmVolumeSlider.wholeNumbers = false;
            bgmVolumeSlider.value = savedBGMVolume;

            bgmVolumeSlider.onValueChanged.RemoveListener(SetBGMVolume);
            bgmVolumeSlider.onValueChanged.AddListener(SetBGMVolume);
        }

        float savedSFXVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        SetSFXVolume(savedSFXVolume);

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.minValue = 0f;
            sfxVolumeSlider.maxValue = 1f;
            sfxVolumeSlider.wholeNumbers = false;
            sfxVolumeSlider.value = savedSFXVolume;

            sfxVolumeSlider.onValueChanged.RemoveListener(SetSFXVolume);
            sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
        }

        PlayBGM(mainBGM);
    }

    public void PlayBGM(AudioClip clip)
    {
        if (clip == null || bgmSource == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.Play();
    }

    public void SetBGMVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);

        if (bgmSource != null)
        {
            bgmSource.volume = clamped;
        }

        PlayerPrefs.SetFloat(BGM_VOLUME_KEY, clamped);
    }

    public void SetSFXVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);

        if (sfxSource != null)
        {
            sfxSource.volume = clamped;
        }

        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, clamped);
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip);
    }

    public void PlayReputationUpSFX()
    {
        PlaySFX(reputationUpSFX);
    }

    public void PlayClickSFX()
    {
        PlaySFX(clickSFX);
    }

    public void PlayBuildingSFX()
    {
        PlaySFX(buildingSFX);
    }
}