using UnityEngine;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource bgmSource;

    [Header("Music Clips")]
    public AudioClip mainBGM;

    [Header("Settings UI")]
    public Slider bgmVolumeSlider;

    private const string BGM_VOLUME_KEY = "BGMVolume";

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
    }

    void Start()
    {
        float savedVolume = PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 1f);
        SetBGMVolume(savedVolume);

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.minValue = 0f;
            bgmVolumeSlider.maxValue = 1f;
            bgmVolumeSlider.wholeNumbers = false;
            bgmVolumeSlider.value = savedVolume;

            bgmVolumeSlider.onValueChanged.RemoveListener(SetBGMVolume);
            bgmVolumeSlider.onValueChanged.AddListener(SetBGMVolume);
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
}