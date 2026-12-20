using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalDefense.Presentation
{
    public enum AudioCue
    {
        Archer, Cannon, Bomb, Frost, Tesla, Ballista, Inferno,
        Impact, Explosion, Select, Build, Upgrade, Sell, Invalid,
        Ui, Wave, Castle, Goblin, BossSpawn, BossEnraged, BossBerserk,
        Victory, Defeat, CampaignComplete, BossDeath, Navigate, Orc, Skeleton, Golem, Troll, Shaman
    }

    public sealed class GameAudio : MonoBehaviour
    {
        public const int MaximumVoices = 12;
        private const string MusicKey = "MedievalDefense.Audio.v1.Music";
        private const string SfxKey = "MedievalDefense.Audio.v1.Sfx";
        private static GameAudio instance;
        private readonly AudioSource[] voices = new AudioSource[MaximumVoices];
        private readonly AudioCue[] assigned = new AudioCue[MaximumVoices];
        private readonly System.Random variation = new System.Random();
        private float nextDeath;
        private readonly Dictionary<AudioCue, AudioClip> clips = new Dictionary<AudioCue, AudioClip>();
        private readonly Dictionary<AudioCue, float> lastCue = new Dictionary<AudioCue, float>();
        private AudioSource music;
        private AudioSource outgoing;
        private AudioListener fallbackListener;
        private float fade;
        private string musicId;
        private float musicVolume, sfxVolume;

        public static GameAudio Instance => instance;
        public static GameAudio Ensure()
        {
            if (instance != null) return instance;
            var root = new GameObject("Game Audio");
            DontDestroyOnLoad(root);
            return root.AddComponent<GameAudio>();
        }
        public float MusicVolume { get => musicVolume; set { musicVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, musicVolume); ApplyVolumes(); } }
        public float SfxVolume { get => sfxVolume; set { sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfxVolume); ApplyVolumes(); } }
        public int ActiveVoiceCount
        {
            get { int n = 0; for (int i = 0; i < MaximumVoices; i++) if (voices[i].isPlaying) n++; return n; }
        }
        public string MusicId => musicId;

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            musicVolume = PlayerPrefs.GetFloat(MusicKey, .55f);
            sfxVolume = PlayerPrefs.GetFloat(SfxKey, .7f);
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = false;
            outgoing = gameObject.AddComponent<AudioSource>(); outgoing.loop = true; outgoing.playOnAwake = false;
            fallbackListener = gameObject.AddComponent<AudioListener>();
            SyncListener();
            for (int i = 0; i < MaximumVoices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            foreach (AudioCue cue in Enum.GetValues(typeof(AudioCue)))
                clips[cue] = Resources.Load<AudioClip>("Audio/Sfx/" + cue);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
        private void Update()
        {
            if (AudioListener.pause) return;
            MixEffects();
            if (fade <= 0) return;
            fade = Mathf.Max(0, fade - Time.unscaledDeltaTime / .55f);
            outgoing.volume = musicVolume * .38f * fade;
            music.volume = musicVolume * .38f * (1 - fade);
            if (fade == 0) outgoing.Stop();
        }
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SyncListener();
            StopEffects();
            if (scene.name == "M7_CampaignSelection") SetMusic("menu");
            if (scene.name == "M7_CampaignSelection" || scene.name == "M7_CampaignBattle")
                Play(AudioCue.Navigate);
        }
        private void SyncListener()
        {
            if (fallbackListener == null) return;
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (listener != fallbackListener && listener.enabled)
                { fallbackListener.enabled = false; return; }
            fallbackListener.enabled = true;
        }
        private void ApplyVolumes()
        {
            if (music != null) music.volume = musicVolume * .38f * (1 - fade);
            if (outgoing != null) outgoing.volume = musicVolume * .38f * fade;
            MixEffects();
        }
        private void MixEffects()
        {
            // Leave headroom for both sides of a music crossfade.
            float sum = 0;
            for (int i = 0; i < MaximumVoices; i++)
                if (voices[i].isPlaying) sum += Gain(assigned[i]);
            float scale = sfxVolume / Mathf.Max(1, sum / 1.5f);
            for (int i = 0; i < MaximumVoices; i++)
                if (voices[i].isPlaying) voices[i].volume = scale * Gain(assigned[i]);
        }
        public void SetMusic(string id)
        {
            if (id == musicId && music.isPlaying) return;
            var clip = string.IsNullOrEmpty(id) ? null : Resources.Load<AudioClip>("Audio/Music/" + id);
            musicId = id;
            outgoing.Stop();
            if (music.isPlaying && music.clip != null)
            {
                outgoing.clip = music.clip;
                outgoing.time = music.time;
                outgoing.Play();
                fade = 1;
            }
            else fade = 0;
            music.Stop(); music.clip = clip;
            if (clip != null) { music.volume = fade > 0 ? 0 : musicVolume * .38f; music.Play(); }
        }
        // Explicit attempt reset only. Keep navigation, button feedback and the music crossfade.
        public void StopBattleEffects()
        {
            foreach (var cue in clips.Keys)
                if (cue != AudioCue.Ui && cue != AudioCue.Navigate) StopCue(cue);
            nextDeath = 0;
        }

        public void StopEffects()
        {
            for (int i = 0; i < MaximumVoices; i++) if (voices[i] != null) voices[i].Stop();
            lastCue.Clear(); nextDeath = 0;
        }
        public void StopCue(AudioCue cue)
        {
            if (!clips.TryGetValue(cue, out var clip)) return;
            for (int i = 0; i < MaximumVoices; i++)
                if (voices[i] != null && voices[i].clip == clip) { voices[i].Stop(); voices[i].loop = false; }
            lastCue.Remove(cue);
        }
        public static AudioCue DeathCue(string id) => id switch
        {
            "skeleton" => AudioCue.Skeleton, "armored_orc" => AudioCue.Orc,
            "stone_golem" => AudioCue.Golem, "troll" => AudioCue.Troll,
            "dark_shaman" => AudioCue.Shaman, "ogre_warlord" => AudioCue.BossDeath,
            _ => AudioCue.Goblin
        };

        private static bool Death(AudioCue c) => c == AudioCue.Goblin || c >= AudioCue.Orc;
        private static int Rank(AudioCue c) => c switch
        {
            AudioCue.Victory or AudioCue.Defeat or AudioCue.CampaignComplete => 4,
            AudioCue.BossSpawn or AudioCue.BossEnraged or AudioCue.BossBerserk or
                AudioCue.BossDeath or AudioCue.Castle => 3,
            AudioCue.Build or AudioCue.Sell or AudioCue.Upgrade or AudioCue.Inferno or AudioCue.Wave => 2,
            AudioCue.Impact => 0, _ => 1
        };
        private static float Gain(AudioCue c) => c switch
        {
            AudioCue.Ui or AudioCue.Select or AudioCue.Navigate or AudioCue.Invalid => .19f,
            AudioCue.Impact or AudioCue.Inferno => .16f,
            _ => Rank(c) >= 3 ? .36f : .24f
        };

        public bool Play(AudioCue cue)
        {
            if (sfxVolume <= 0 || !clips.TryGetValue(cue, out var clip) || clip == null) return false;
            float now = Time.unscaledTime;
            float gap = Death(cue) ? .35f : cue == AudioCue.Impact ? .12f :
                cue == AudioCue.Invalid ? .25f : cue == AudioCue.Cannon || cue == AudioCue.Explosion ? .19f : .07f;
            if (Death(cue) && now < nextDeath || lastCue.TryGetValue(cue, out float last) && now - last < gap)
                return false;

            int slot = -1, victim = -1, lowest = Rank(cue), count = 0;
            for (int i = 0; i < MaximumVoices; i++)
            {
                if (!voices[i].isPlaying) { slot = i; continue; }
                if (assigned[i] == cue) count++;
                int rank = Rank(assigned[i]);
                if (rank < lowest && assigned[i] != AudioCue.Inferno) { lowest = rank; victim = i; }
            }
            if (count >= (cue == AudioCue.Inferno || Rank(cue) >= 3 ? 1 : 2)) return false;
            if (slot < 0) slot = victim;
            if (slot < 0) return false;

            lastCue[cue] = now;
            if (Death(cue)) nextDeath = now + .16f;
            assigned[slot] = cue;
            var source = voices[slot];
            source.Stop();
            source.loop = cue == AudioCue.Inferno;
            source.clip = clip;
            source.pitch = Rank(cue) < 2 ? .97f + .06f * (float)variation.NextDouble() : 1f;
            source.volume = sfxVolume * Gain(cue);
            source.Play();
            MixEffects();
            return true;
        }

        public static string RegionMusic(string levelId)
        {
            if (levelId != null && levelId.StartsWith("frostlands_", StringComparison.Ordinal)) return "frostlands";
            if (levelId != null && levelId.StartsWith("ashlands_", StringComparison.Ordinal)) return "ashlands";
            return "greenlands";
        }
        public static AudioCue TowerCue(string id)
        {
            switch (id)
            {
                case "archer": return AudioCue.Archer;
                case "cannon": return AudioCue.Cannon;
                case "bomb": return AudioCue.Bomb;
                case "frost": return AudioCue.Frost;
                case "tesla": return AudioCue.Tesla;
                case "ballista": return AudioCue.Ballista;
                case "inferno": return AudioCue.Inferno;
                default: return AudioCue.Ui;
            }
        }
    }
}
