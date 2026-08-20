using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundEffectManager : MonoBehaviour
{
    public static SoundEffectManager Instance { get; private set; }

    [Header("音量设置")]
    [Range(0f, 1f)] public float sfxVolume = 1.0f; // 音效全局音量

    [Header("快捷常用音效预设 (可选)")]
    public AudioClip playerAttackSFX;  // 玩家攻击
    public AudioClip playerHurtSFX;    // 玩家受击
    public AudioClip enemyHurtSFX;     // 敌人受击
    public AudioClip buttonClickSFX;   // 按钮点击

    private AudioSource globalSource;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitAudioSource();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitAudioSource()
    {
        globalSource = gameObject.AddComponent<AudioSource>();
        globalSource.playOnAwake = false;
        globalSource.spatialBlend = 0f; // 全局 2D 音效
    }

    /// <summary>
    /// 1. 播放 2D 通用音效 (如 UI 点击、玩家攻击等)
    /// </summary>
    /// <param name="clip">音频文件</param>
    /// <param name="pitchRandomness">音调随机偏移 (例 0.1f 对应 0.9 ~ 1.1 音调，避免重复音效听感生硬)</param>
    public void PlaySFX(AudioClip clip, float pitchRandomness = 0.05f)
    {
        if (clip == null) return;

        globalSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
        globalSource.PlayOneShot(clip, sfxVolume);
    }

    /// <summary>
    /// 2. 在 3D/2D 指定世界位置播放音效 (带空间距离拉远衰减)
    /// </summary>
    public void PlaySFXAtPoint(AudioClip clip, Vector3 position, float pitchRandomness = 0.05f)
    {
        if (clip == null) return;

        GameObject tempAudio = new GameObject("TempSFX_" + clip.name);
        tempAudio.transform.position = position;

        AudioSource tempSource = tempAudio.AddComponent<AudioSource>();
        tempSource.clip = clip;
        tempSource.volume = sfxVolume;
        tempSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
        tempSource.spatialBlend = 1.0f; // 1.0 = 完全 3D 空间定位音效
        tempSource.Play();

        Destroy(tempAudio, clip.length + 0.1f);
    }

    /// <summary>
    /// 设置/调节全局音效音量
    /// </summary>
    public void SetVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
    }
}