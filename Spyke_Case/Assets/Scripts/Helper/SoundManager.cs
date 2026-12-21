using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;
    private AudioSource holidayVoice;

    [Header("Ses Veritaban�")]
    [SerializeField] private SoundDatabaseSO soundDatabase;

    [Header("Audio Source'lar")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    // Sesleri h�zl�ca bulmak i�in bir s�zl�k (dictionary) kullan�yoruz.
    private Dictionary<SoundType, AudioClip> soundDictionary;

    private void Awake()
    {
        // Singleton Deseni
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Veritaban�ndaki sesleri s�zl��e y�kle
        InitializeSounds();
        var music = Resources.Load<AudioClip>("Yule/JingleBells");
        if (music) soundDictionary[SoundType.Bg] = music;
        var laugh = Resources.Load<AudioClip>("Yule/SantaLaugh");
        if (laugh)
        {
            soundDictionary[SoundType.Siren] = laugh;
            holidayVoice = gameObject.AddComponent<AudioSource>();
            holidayVoice.playOnAwake = false;
            holidayVoice.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
            holidayVoice.clip = laugh;
        }
    }
    public bool  CheckPlayingClip(SoundType soundType)
    {
        if (soundDictionary.TryGetValue(soundType, out AudioClip clip))
        {
            if (sfxSource.clip == clip && sfxSource.isPlaying)
            {
                return true;
            }
        }else
        {
            sfxSource.Stop();
            return false;
        }
        return false;
           
    }
    AudioClip bump;
    public void AntlerBump(){
        if(!bump)bump=Resources.Load<AudioClip>("AntlerBump");
        if(bump && sfxSource)sfxSource.PlayOneShot(bump,.7f);
    }
    private void Start()
    {

        bgmSource.volume = ResourceManager.Instance.musicVolume;
        sfxSource.volume = ResourceManager.Instance.soundFxVolume;
        PlayBgm(SoundType.Bg);
    }
    private void InitializeSounds()
    {
        soundDictionary = new Dictionary<SoundType, AudioClip>();
        foreach (var sound in soundDatabase.sounds)
        {
            if (!soundDictionary.ContainsKey(sound.soundType))
            {
                soundDictionary.Add(sound.soundType, sound.audioClip);
            }
            else
            {
//                 Debug.LogWarning("SoundManager: '" + sound.soundType + "' i�in zaten bir ses klibi mevcut!");
            }
        }
        foreach (var sound in soundDatabase.correctSounds)
        {
            if (!soundDictionary.ContainsKey(sound.soundType))
            {
                soundDictionary.Add(sound.soundType, sound.audioClip);
            }
            else
            {
//                 Debug.LogWarning("SoundManager: '" + sound.soundType + "' i�in zaten bir ses klibi mevcut!");
            }
        }


    }

    // Arka plan m�zi�ini �almak i�in
    public void PlayBgm(SoundType soundType)
    {
        if (soundDictionary.TryGetValue(soundType, out AudioClip clip))
        {
            bgmSource.clip = clip;
            bgmSource.loop = true;
            bgmSource.Play();
        }
        else
        {
//             Debug.LogWarning("SoundManager: '" + soundType + "' isimli BGM bulunamad�!");
        }
    }

    // Ses efektlerini �almak i�in
    public void PlaySfx(SoundType soundType, float startTime = 0f, bool PlayOneShot=false, float playbackSpeed = 1.0f)
    {
        if (soundDictionary.TryGetValue(soundType, out AudioClip clip))
        {
            if (soundType == SoundType.Siren && holidayVoice)
            {
                holidayVoice.volume = sfxSource.volume * .81f;
                holidayVoice.mute = sfxSource.mute;
                holidayVoice.Play();
                return;
            }
            sfxSource.pitch= Mathf.Max(0.1f, playbackSpeed);
            if (startTime <= 0f && PlayOneShot)
            {
                sfxSource.PlayOneShot(clip);
            }
            // E�er belirli bir saniyeden ba�lamas� isteniyorsa:
            else
            {
                // D�KKAT: Bu y�ntem sfxSource'da �alan mevcut sesi durdurur!
                sfxSource.clip = clip;      // 1. Klibi ata
                sfxSource.time = startTime; // 2. Ba�lang�� saniyesini ayarla
                sfxSource.Play();           // 3. Oynat
            }
        }
        else
        {
//             Debug.LogWarning("SoundManager: '" + soundType + "' isimli SFX bulunamad�!");
        }
    }
    public void PlayHarnessBell(AudioSource bell)
    {
        if (!bell || !sfxSource || sfxSource.mute || sfxSource.volume <= 0f) return;
        bell.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
        bell.volume = sfxSource.volume * .38f;
        bell.Play();
    }

    public void PlayBtnClick()
    {
        if (soundDictionary.TryGetValue(SoundType.btnClick, out AudioClip clip))
        {
            sfxSource.PlayOneShot(clip);
        }
        else
        {
//             Debug.LogWarning("SoundManager: btn isimli SFX bulunamad�!");
        }
    }
    public void StopBG()
    {
        bgmSource.Stop();
    }
    public void StopClip(SoundType soundType)
    {
        if (soundDictionary.TryGetValue(soundType, out AudioClip clip))
        {
            if (sfxSource.clip == clip)
                sfxSource.Stop();
        }
    }

    // Ses ayarlar� i�in fonksiyonlar (opsiyonel, �nceki �rnekteki gibi eklenebilir)
    public void SetBgmVolume(float volume)
    {
        bgmSource.volume = volume;
        ResourceManager.Instance.musicVolume = volume;
         ResourceManager.Instance.SaveData(GameDataManager.Instance.GetSaveData());
    }

    public void SetSfxVolume(float volume)
    {
        sfxSource.volume = volume;
        if (holidayVoice) holidayVoice.volume = volume * .81f;
        ResourceManager.Instance.soundFxVolume = volume;
          ResourceManager.Instance.SaveData(GameDataManager.Instance.GetSaveData());
        
    }
    // SoundManager.cs i�inde
    // ... Di�er metodlar�n alt�nda
    public void PlaySfxSequentially(SoundType firstSound, SoundType secondSound)
    {
        StartCoroutine(PlaySoundsInOrder(firstSound, secondSound));
    }

    private IEnumerator PlaySoundsInOrder(SoundType firstSound, SoundType secondSound)
    {
        // Birinci sesi �al
        if (soundDictionary.TryGetValue(firstSound, out AudioClip firstClip))
        {
            sfxSource.PlayOneShot(firstClip);
            // Birinci sesin bitmesini bekle
            yield return new WaitForSeconds(firstClip.length/2);
        }
        else
        {
//             Debug.LogWarning("SoundManager: '" + firstSound + "' isimli SFX bulunamad�!");
        }

        // �kinci sesi �al
        if (soundDictionary.TryGetValue(secondSound, out AudioClip secondClip))
        {
            sfxSource.PlayOneShot(secondClip);
        }
        else
        {
//             Debug.LogWarning("SoundManager: '" + secondSound + "' isimli SFX bulunamad�!");
        }
    }

}
public enum SoundType
{
    Bg,
    btnClick,
    Crush,
    Corna,
    EarnCoin,
    BuyCoin,
    Slurp,
    Siren,



}
