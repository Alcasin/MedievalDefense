using System.Collections;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MedievalDefense.Tests.PlayMode
{
    public class AudioPlayModeTests
    {
        [Test]
        public void BankHasDistinctPlayableMonoClips()
        {
            var ids = new System.Collections.Generic.HashSet<AudioClip>();
            foreach (AudioCue cue in System.Enum.GetValues(typeof(AudioCue)))
            {
                var clip = Resources.Load<AudioClip>("Audio/Sfx/" + cue);
                Assert.IsNotNull(clip, cue.ToString());
                Assert.IsTrue(ids.Add(clip));
                Assert.AreEqual(1, clip.channels);
                var samples = new float[clip.samples];
                Assert.IsTrue(clip.GetData(samples, 0));
                float peak = 0;
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                Assert.That(peak, Is.InRange(.01f, .47f), cue.ToString());
            }
            var deaths = new System.Collections.Generic.HashSet<AudioCue>();
            foreach (var id in new[] {"goblin","skeleton","armored_orc","stone_golem","troll","dark_shaman","ogre_warlord"})
                Assert.IsTrue(deaths.Add(GameAudio.DeathCue(id)), id);
        }

        [UnityTest]
        public IEnumerator CatalogPoolAndPreferencesAreBounded()
        {
            const string musicKey = "MedievalDefense.Audio.v1.Music";
            const string sfxKey = "MedievalDefense.Audio.v1.Sfx";
            bool hadMusic = PlayerPrefs.HasKey(musicKey), hadSfx = PlayerPrefs.HasKey(sfxKey);
            float oldMusic = PlayerPrefs.GetFloat(musicKey), oldSfx = PlayerPrefs.GetFloat(sfxKey);
            try
            {
                Assert.AreEqual("greenlands", GameAudio.RegionMusic("greenlands_01"));
                Assert.AreEqual("frostlands", GameAudio.RegionMusic("frostlands_04"));
                Assert.AreEqual("ashlands", GameAudio.RegionMusic("ashlands_04"));
                foreach (var id in new[] { "menu", "greenlands", "frostlands", "ashlands", "boss" })
                    Assert.IsNotNull(Resources.Load<AudioClip>("Audio/Music/" + id), id);
                foreach (var id in new[] { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" })
                    Assert.AreNotEqual(AudioCue.Ui, GameAudio.TowerCue(id), id);
                var system = GameAudio.Ensure();
                Assert.AreSame(system, GameAudio.Ensure());
                system.StopEffects();
                system.MusicVolume = .25f; system.SfxVolume = .5f;
                Assert.AreEqual(.25f, PlayerPrefs.GetFloat(musicKey));
                Assert.AreEqual(.5f, PlayerPrefs.GetFloat(sfxKey));
                system.SetMusic("missing-track"); // Missing assets remain non-fatal.
                Assert.IsTrue(system.Play(AudioCue.Archer));
                Assert.IsFalse(system.Play(AudioCue.Archer));
                system.StopCue(AudioCue.Archer);
                Assert.IsTrue(system.Play(AudioCue.Archer));
                Assert.IsTrue(system.Play(AudioCue.Inferno));
                var pool = system.GetComponents<AudioSource>();
                Assert.AreEqual(14, pool.Length);
                var flame = System.Array.Find(pool, s => s.clip == Resources.Load<AudioClip>("Audio/Sfx/Inferno"));
                Assert.IsTrue(flame.loop);
                system.StopCue(AudioCue.Inferno);
                Assert.IsFalse(flame.loop);
                Assert.IsFalse(flame.isPlaying);
                for (int i = 0; i < 80; i++) system.Play((AudioCue)(i % 31));
                Assert.AreEqual(pool.Length, system.GetComponents<AudioSource>().Length);
                Assert.LessOrEqual(system.ActiveVoiceCount, GameAudio.MaximumVoices);
                system.StopEffects();
                system.SetMusic(null);
                Object.Destroy(system.gameObject);
                yield return null;
            }
            finally
            {
                if (hadMusic) PlayerPrefs.SetFloat(musicKey, oldMusic); else PlayerPrefs.DeleteKey(musicKey);
                if (hadSfx) PlayerPrefs.SetFloat(sfxKey, oldSfx); else PlayerPrefs.DeleteKey(sfxKey);
            }
        }
    }
}
