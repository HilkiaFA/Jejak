using UnityEngine;

namespace Jejak.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public AudioClip chopWoodClip;
        public AudioClip deathClip;
        public AudioClip jumpLandClip;
        public AudioClip sprintClip;
        public AudioClip enemyBoarClip;

        private AudioSource sfxSource2D;

        public static AudioManager GetOrCreate()
        {
            if (Instance == null)
            {
                GameObject go = new GameObject("AudioManager");
                Instance = go.AddComponent<AudioManager>();
            }
            return Instance;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitAudioSources();
                LoadAudioClips();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void InitAudioSources()
        {
            sfxSource2D = gameObject.AddComponent<AudioSource>();
            sfxSource2D.playOnAwake = false;
            sfxSource2D.spatialBlend = 0f;
        }

        private void LoadAudioClips()
        {
            if (chopWoodClip == null)
                chopWoodClip = Resources.Load<AudioClip>("Audio/kapak_nebang_pohon");
            if (deathClip == null)
                deathClip = Resources.Load<AudioClip>("Audio/MC_atau_NPC_mati");
            if (jumpLandClip == null)
                jumpLandClip = Resources.Load<AudioClip>("Audio/MC_melompat");
            if (sprintClip == null)
                sprintClip = Resources.Load<AudioClip>("Audio/MC_sprint");
            if (enemyBoarClip == null)
                enemyBoarClip = Resources.Load<AudioClip>("Audio/suara_enemy");

#if UNITY_EDITOR
            if (chopWoodClip == null)
                chopWoodClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musik/kapak nebang pohon.mp3");
            if (deathClip == null)
                deathClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musik/MC atau NPC mati.wav");
            if (jumpLandClip == null)
                jumpLandClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musik/MC melompat.wav");
            if (sprintClip == null)
                sprintClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musik/MC sprint.wav");
            if (enemyBoarClip == null)
                enemyBoarClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Musik/suara enemy.wav");
#endif
        }

        public void PlayChopWood(Vector3? position = null)
        {
            if (chopWoodClip == null) LoadAudioClips();
            PlaySFX(chopWoodClip, position, 0.9f);
        }

        public void PlayDeath(Vector3? position = null)
        {
            if (deathClip == null) LoadAudioClips();
            PlaySFX(deathClip, position, 1.0f);
        }

        public void PlayJumpLand(Vector3? position = null)
        {
            if (jumpLandClip == null) LoadAudioClips();
            PlaySFX(jumpLandClip, position, 0.85f);
        }

        private void PlaySFX(AudioClip clip, Vector3? position, float volume)
        {
            if (clip == null) return;

            if (position.HasValue)
            {
                AudioSource.PlayClipAtPoint(clip, position.Value, volume);
            }
            else
            {
                if (sfxSource2D == null) InitAudioSources();
                sfxSource2D.PlayOneShot(clip, volume);
            }
        }

        public AudioSource SetupBoarAudioSource(GameObject boarGo)
        {
            if (boarGo == null) return null;

            AudioSource source = boarGo.GetComponent<AudioSource>();
            if (source == null)
            {
                source = boarGo.AddComponent<AudioSource>();
            }

            if (enemyBoarClip == null) LoadAudioClips();

            source.clip = enemyBoarClip;
            source.loop = true;
            source.spatialBlend = 1.0f;
            source.minDistance = 6.0f;
            source.maxDistance = 55.0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            source.volume = 0.9f;
            source.playOnAwake = false;

            if (enemyBoarClip != null && !source.isPlaying)
            {
                source.Play();
            }

            return source;
        }
    }
}