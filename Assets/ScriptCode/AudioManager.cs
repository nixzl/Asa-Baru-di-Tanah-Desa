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
    public AudioClip pickupRockSFX;
    public AudioClip workerAssignedSFX;
    public AudioClip questAcceptedSFX;

    [Tooltip("Assign 3 different NPC interaction sound clips here.")]
    public AudioClip[] npcInteractSFX = new AudioClip[3];

    [Header("Settings UI")]
    public Slider bgmVolumeSlider;
    public Slider sfxVolumeSlider;
    public Toggle bgmToggle;
    public Toggle sfxToggle;

    private const string BGM_VOLUME_KEY = "BGMVolume";
    private const string SFX_VOLUME_KEY = "SFXVolume";
    private const string BGM_ENABLED_KEY = "BGMEnabled";
    private const string SFX_ENABLED_KEY = "SFXEnabled";

    private int lastNPCClipIndex = -1;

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
        // 1. Load & apply Music (BGM) volume and toggle state
        float savedBGMVolume = PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 1f);
        bool isBGMEnabled = PlayerPrefs.GetInt(BGM_ENABLED_KEY, 1) == 1;

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.minValue = 0f;
            bgmVolumeSlider.maxValue = 1f;
            bgmVolumeSlider.wholeNumbers = false;
            bgmVolumeSlider.SetValueWithoutNotify(savedBGMVolume);

            bgmVolumeSlider.onValueChanged.RemoveListener(OnBGMSliderChanged);
            bgmVolumeSlider.onValueChanged.AddListener(OnBGMSliderChanged);
        }

        if (bgmToggle != null)
        {
            bgmToggle.SetIsOnWithoutNotify(isBGMEnabled);
            bgmToggle.onValueChanged.RemoveListener(OnBGMToggleChanged);
            bgmToggle.onValueChanged.AddListener(OnBGMToggleChanged);
        }

        ApplyBGMState(savedBGMVolume, isBGMEnabled);

        // 2. Load & apply SFX volume and toggle state
        float savedSFXVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        bool isSFXEnabled = PlayerPrefs.GetInt(SFX_ENABLED_KEY, 1) == 1;

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.minValue = 0f;
            sfxVolumeSlider.maxValue = 1f;
            sfxVolumeSlider.wholeNumbers = false;
            sfxVolumeSlider.SetValueWithoutNotify(savedSFXVolume);

            sfxVolumeSlider.onValueChanged.RemoveListener(OnSFXSliderChanged);
            sfxVolumeSlider.onValueChanged.AddListener(OnSFXSliderChanged);
        }

        if (sfxToggle != null)
        {
            sfxToggle.SetIsOnWithoutNotify(isSFXEnabled);
            sfxToggle.onValueChanged.RemoveListener(OnSFXToggleChanged);
            sfxToggle.onValueChanged.AddListener(OnSFXToggleChanged);
        }

        ApplySFXState(savedSFXVolume, isSFXEnabled);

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

    // --- SLIDER CALLBACKS ---
    public void OnBGMSliderChanged(float volume) => SetBGMVolume(volume);
    public void OnSFXSliderChanged(float volume) => SetSFXVolume(volume);

    public void SetBGMVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        bool shouldBeEnabled = clamped > 0.001f;

        PlayerPrefs.SetFloat(BGM_VOLUME_KEY, clamped);
        PlayerPrefs.SetInt(BGM_ENABLED_KEY, shouldBeEnabled ? 1 : 0);
        PlayerPrefs.Save();

        if (bgmToggle != null) bgmToggle.SetIsOnWithoutNotify(shouldBeEnabled);
        ApplyBGMState(clamped, shouldBeEnabled);
    }

    public void SetSFXVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        bool shouldBeEnabled = clamped > 0.001f;

        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, clamped);
        PlayerPrefs.SetInt(SFX_ENABLED_KEY, shouldBeEnabled ? 1 : 0);
        PlayerPrefs.Save();

        if (sfxToggle != null) sfxToggle.SetIsOnWithoutNotify(shouldBeEnabled);
        ApplySFXState(clamped, shouldBeEnabled);
    }

    // --- TOGGLE CALLBACKS ---
    public void OnBGMToggleChanged(bool isOn) => SetBGMEnabled(isOn);
    public void OnSFXToggleChanged(bool isOn) => SetSFXEnabled(isOn);

    public void SetBGMEnabled(bool isEnabled)
    {
        float currentVol = bgmVolumeSlider != null
            ? bgmVolumeSlider.value
            : PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 1f);

        if (isEnabled && currentVol <= 0.001f)
        {
            currentVol = 1f;
            if (bgmVolumeSlider != null) bgmVolumeSlider.SetValueWithoutNotify(currentVol);
            PlayerPrefs.SetFloat(BGM_VOLUME_KEY, currentVol);
        }

        PlayerPrefs.SetInt(BGM_ENABLED_KEY, isEnabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplyBGMState(currentVol, isEnabled);
    }

    public void SetSFXEnabled(bool isEnabled)
    {
        float currentVol = sfxVolumeSlider != null
            ? sfxVolumeSlider.value
            : PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);

        if (isEnabled && currentVol <= 0.001f)
        {
            currentVol = 1f;
            if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(currentVol);
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, currentVol);
        }

        PlayerPrefs.SetInt(SFX_ENABLED_KEY, isEnabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplySFXState(currentVol, isEnabled);

        if (isEnabled) PlayClickSFX();
    }

    private void ApplyBGMState(float volume, bool isEnabled)
    {
        if (bgmSource != null)
        {
            bgmSource.volume = volume;
            bgmSource.mute = !isEnabled;
        }
    }

    private void ApplySFXState(float volume, bool isEnabled)
    {
        if (sfxSource != null)
        {
            sfxSource.volume = volume;
            sfxSource.mute = !isEnabled;
        }
    }

    // --- PLAYBACK HELPERS ---
    public void PlayQuestAcceptedSFX() => PlaySFX(questAcceptedSFX);
    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null || sfxSource.mute) return;
        sfxSource.PlayOneShot(clip);
    }

    public void PlayReputationUpSFX() => PlaySFX(reputationUpSFX);
    public void PlayClickSFX() => PlaySFX(clickSFX);
    public void PlayBuildingSFX() => PlaySFX(buildingSFX);
    public void PlayPickupRockSFX() => PlaySFX(pickupRockSFX);
    public void PlayWorkerAssignedSFX() => PlaySFX(workerAssignedSFX);

    public void PlayNPCInteractSFX()
    {
        if (npcInteractSFX == null || npcInteractSFX.Length == 0) return;

        int validCount = 0;
        for (int i = 0; i < npcInteractSFX.Length; i++)
        {
            if (npcInteractSFX[i] != null) validCount++;
        }
        if (validCount == 0) return;

        int chosenIndex = Random.Range(0, npcInteractSFX.Length);
        if (validCount > 1)
        {
            int attempts = 0;
            while ((npcInteractSFX[chosenIndex] == null || chosenIndex == lastNPCClipIndex) && attempts < 12)
            {
                chosenIndex = Random.Range(0, npcInteractSFX.Length);
                attempts++;
            }
        }
        else
        {
            while (npcInteractSFX[chosenIndex] == null)
            {
                chosenIndex = (chosenIndex + 1) % npcInteractSFX.Length;
            }
        }

        lastNPCClipIndex = chosenIndex;
        PlaySFX(npcInteractSFX[chosenIndex]);
    }
}