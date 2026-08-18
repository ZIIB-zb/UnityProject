using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    [Header("音频源")]
    [SerializeField] private AudioSource bgmSource;      // 背景音乐播放器
    [SerializeField] private AudioSource sfxSource;      // 音效播放器（单次播放用）

    [Header("备用音效池（可选，用于同时播放多个音效）")]
    [SerializeField] private int sfxPoolSize = 5;
    private List<AudioSource> sfxPool;
    private int currentSfxIndex = 0;

    [Header("音频剪辑")]
    [SerializeField] private AudioClip bgmClip;          // 背景音乐
    [SerializeField] private AudioClip coinSound;        // 金币音效
    [SerializeField] private AudioClip errorSound;       // 错误音效
    [SerializeField] private AudioClip successSound;     // 成功音效
    [SerializeField] private AudioClip repairSound;      // 修车音效
    [SerializeField] private AudioClip washSound;        // 洗车音效
    [SerializeField] private AudioClip refuelSound;      // 加油音效

    [Header("音量设置")]
    [Range(0f, 1f)][SerializeField] private float bgmVolume = 0.5f;
    [Range(0f, 1f)][SerializeField] private float sfxVolume = 0.7f;

    private static AudioManager instance;
    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AudioManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    instance = go.AddComponent<AudioManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        // 如果没有手动拖拽赋值，自动添加 AudioSource 组件
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }

        // 初始化音效池
        InitializeSfxPool();
    }

    private void Start()
    {
        // 自动开始播放背景音乐
        PlayBackgroundMusic();
    }

    private void InitializeSfxPool()
    {
        sfxPool = new List<AudioSource>();
        for (int i = 0; i < sfxPoolSize; i++)
        {
            AudioSource newSource = gameObject.AddComponent<AudioSource>();
            newSource.loop = false;
            newSource.playOnAwake = false;
            newSource.volume = sfxVolume;
            sfxPool.Add(newSource);
        }
    }

    /// <summary>
    /// 播放背景音乐
    /// </summary>
    public void PlayBackgroundMusic()
    {
        if (bgmClip != null)
        {
            bgmSource.clip = bgmClip;
            bgmSource.volume = bgmVolume;
            bgmSource.loop = true;
            bgmSource.Play();
        }
        else
        {
            Debug.LogWarning("背景音乐剪辑未设置！");
        }
    }

    /// <summary>
    /// 停止背景音乐
    /// </summary>
    public void StopBackgroundMusic()
    {
        bgmSource.Stop();
    }

    /// <summary>
    /// 设置背景音乐音量
    /// </summary>
    public void SetBGMVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        bgmSource.volume = bgmVolume;
    }

    /// <summary>
    /// 播放音效（单次，会打断当前音效）
    /// </summary>
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip, sfxVolume);
        }
    }

    /// <summary>
    /// 播放音效（使用池子，可同时播放多个）
    /// </summary>
    public void PlaySFXFromPool(AudioClip clip)
    {
        if (clip == null) return;

        // 轮询使用音效池中的 AudioSource
        AudioSource source = sfxPool[currentSfxIndex];
        currentSfxIndex = (currentSfxIndex + 1) % sfxPool.Count;

        source.volume = sfxVolume;
        source.PlayOneShot(clip);
    }

    /// <summary>
    /// 设置音效音量
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        sfxSource.volume = sfxVolume;

        foreach (var source in sfxPool)
        {
            source.volume = sfxVolume;
        }
    }

    // ========== 便捷调用方法 ==========
    public void PlayCoinSound() => PlaySFXFromPool(coinSound);
    public void PlayErrorSound() => PlaySFXFromPool(errorSound);
    public void PlaySuccessSound() => PlaySFXFromPool(successSound);
    public void PlayRepairSound() => PlaySFXFromPool(repairSound);
    public void PlayWashSound() => PlaySFXFromPool(washSound);
    public void PlayRefuelSound() => PlaySFXFromPool(refuelSound);
}