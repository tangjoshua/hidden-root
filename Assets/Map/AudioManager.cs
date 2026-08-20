using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("主音量设置")]
    [Range(0f, 1f)] public float masterBGMVolume = 0.8f;

    [Header("特殊情景专属 BGM 槽位")]
    [SerializeField] private AudioClip defaultLevelBGM; // 默认关卡常规 BGM
    [SerializeField] private AudioClip victoryBGM;      // 胜利结算 BGM
    [SerializeField] private AudioClip defeatBGM;       // 失败/死亡 BGM
    [SerializeField] private AudioClip endingBGM;       // 结局/剧情专属 BGM

    // 音乐区域栈 (用于 Boss 战等进出领地自动恢复)
    private Stack<AudioClip> bgmStack = new Stack<AudioClip>();

    private AudioSource audioSourceA;
    private AudioSource audioSourceB;
    private AudioSource activeSource;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitAudioSources();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (defaultLevelBGM != null)
        {
            bgmStack.Push(defaultLevelBGM);
            PlayBGM(defaultLevelBGM, 1.0f);
        }
    }

    private void InitAudioSources()
    {
        audioSourceA = gameObject.AddComponent<AudioSource>();
        audioSourceB = gameObject.AddComponent<AudioSource>();

        audioSourceA.loop = true;
        audioSourceB.loop = true;

        audioSourceA.playOnAwake = false;
        audioSourceB.playOnAwake = false;

        activeSource = audioSourceA;
    }

    #region 核心淡入淡出切歌逻辑
    public void PlayBGM(AudioClip newClip, float fadeDuration = 1.0f)
    {
        if (newClip == null) return;
        if (activeSource.isPlaying && activeSource.clip == newClip) return;

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);

        AudioSource newSource = (activeSource == audioSourceA) ? audioSourceB : audioSourceA;
        AudioSource oldSource = activeSource;

        activeSource = newSource;
        activeSource.clip = newClip;
        activeSource.volume = 0f;
        activeSource.Play();

        fadeCoroutine = StartCoroutine(CrossFadeRoutine(oldSource, newSource, fadeDuration));
    }

    private IEnumerator CrossFadeRoutine(AudioSource oldSource, AudioSource newSource, float duration)
    {
        float timer = 0f;
        float startOldVolume = oldSource.volume;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = timer / duration;

            if (oldSource.isPlaying)
            {
                oldSource.volume = Mathf.Lerp(startOldVolume, 0f, t);
            }

            newSource.volume = Mathf.Lerp(0f, masterBGMVolume, t);
            yield return null;
        }

        oldSource.Stop();
        oldSource.volume = 0f;
        newSource.volume = masterBGMVolume;
    }
    #endregion

    #region 区域领地音乐管理 (进入/离开 Boss 范围)
    public void EnterZoneBGM(AudioClip newZoneClip, float fadeDuration = 1.5f)
    {
        if (newZoneClip == null) return;
        bgmStack.Push(newZoneClip);
        PlayBGM(newZoneClip, fadeDuration);
    }

    public void ExitZoneBGM(AudioClip zoneClip, float fadeDuration = 1.5f)
    {
        if (bgmStack.Count > 0 && bgmStack.Peek() == zoneClip)
        {
            bgmStack.Pop();
            AudioClip previousClip = (bgmStack.Count > 0) ? bgmStack.Peek() : defaultLevelBGM;
            if (previousClip != null)
            {
                PlayBGM(previousClip, fadeDuration);
            }
        }
    }
    #endregion

    #region 特殊情景快捷调用接口 (供外部直接调用)
    /// <summary>播放结局/剧情专属 BGM</summary>
    public void PlayEndingBGM(float fadeDuration = 1.5f)
    {
        if (endingBGM != null) PlayBGM(endingBGM, fadeDuration);
    }

    /// <summary>播放胜利结算 BGM</summary>
    public void PlayVictoryBGM(float fadeDuration = 1.5f)
    {
        if (victoryBGM != null) PlayBGM(victoryBGM, fadeDuration);
    }

    /// <summary>播放失败/死亡 BGM</summary>
    public void PlayDefeatBGM(float fadeDuration = 1.0f)
    {
        if (defeatBGM != null) PlayBGM(defeatBGM, fadeDuration);
    }
    #endregion

    public void SetVolume(float volume)
    {
        masterBGMVolume = Mathf.Clamp01(volume);
        if (activeSource != null) activeSource.volume = masterBGMVolume;
    }
}