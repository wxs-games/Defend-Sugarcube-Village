using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private AudioSource musicSource;
        private AudioClip preparationLoop;
        private AudioClip battleLoop;
        private bool musicPaused;

        private void PrepareMusic()
        {
            preparationLoop = Resources.Load<AudioClip>("DefenseAudio/PreparationLoop");
            battleLoop = Resources.Load<AudioClip>("DefenseAudio/BattleLoop");
            if (preparationLoop == null && battleLoop == null)
                return;

            if (arenaCamera.GetComponent<AudioListener>() == null)
                arenaCamera.gameObject.AddComponent<AudioListener>();

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
        }

        private void UpdateMusic()
        {
            if (musicSource == null)
                return;

            AudioClip desired = state == RunState.Ready ? preparationLoop :
                state == RunState.Won || state == RunState.Lost ? null : battleLoop;
            bool pause = rewardAd != RewardAd.None || state == RunState.Paused;
            if (musicSource.clip != desired)
            {
                musicSource.Stop();
                lowIntegrityAudio.Stop();
                lowIntegrityMix=lowIntegrityAudio.volume=0;
                musicSource.clip=desired;
                musicSource.volume=desired==preparationLoop ? .218f : .235f;
                musicPaused=false;
            }
            if (!desired) return;
            if (pause)
            {
                if(!musicPaused && musicSource.isPlaying)
                {
                    musicSource.Pause();
                    lowIntegrityAudio.Pause();
                    musicPaused=true;
                }
                return;
            }
            if (musicPaused)
            {
                musicSource.UnPause();
                lowIntegrityAudio.UnPause();
                musicPaused=false;
            }
            if(!AudioReady(desired)) return;
            // Both 16-bar stems share the same first downbeat, including after a pause.
            bool layer=desired==battleLoop && AudioReady(lowIntegrityClip);
            if(!musicSource.isPlaying)
            {
                lowIntegrityAudio.Stop();
                musicSource.Play();
            }
            if(layer && !lowIntegrityAudio.isPlaying)
            {
                lowIntegrityAudio.clip=lowIntegrityClip;
                lowIntegrityAudio.time=musicSource.time % lowIntegrityClip.length;
                lowIntegrityAudio.Play();
            }
        }
    }
}
