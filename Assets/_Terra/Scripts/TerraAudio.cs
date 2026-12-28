using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private AudioSource music, ambience, effects;
        private AudioSource pauseMusic, interfaceSounds;
        private AudioSource detailAudio, pageAudio;
        private enum Detail { Paper, Discovery, Breeze, Wave }
        private readonly AudioClip[] detailClips=new AudioClip[4];
        private float DetailVolume => mix[2]*.01f*(Speaking ? .45f : 1);
        private string playingRegion;
        private static readonly string[] MixNames = { "Müzik", "Ortam", "Efektler", "Konuşma" };
        private static readonly int[] MixDefaults = { 70, 65, 80, 100 };
        private readonly int[] mix = new int[4];

        private void ReadMix()
        {
            for (int i=0; i<mix.Length; i++)
                mix[i]=Mathf.Clamp(PlayerPrefs.GetInt("Terra.Mix."+i,MixDefaults[i]),0,100);
        }

        private void SaveMix()
        {
            for (int i=0; i<mix.Length; i++) PlayerPrefs.SetInt("Terra.Mix."+i,mix[i]);
            PlayerPrefs.Save();
        }

        private void PauseAudio()
        {
            if (speech && started) speech.Pause();
            if (music) music.Pause();
            if (ambience) ambience.Pause();
            if (effects) effects.Pause();
            if (detailAudio) detailAudio.Pause();
            if (pageAudio) pageAudio.Stop();
            if (!pauseMusic) pauseMusic=Channel(true);
            ChangeLoop(pauseMusic,"Menu");
        }

        private void ResumeAudio(bool resume)
        {
            if (pauseMusic) { pauseMusic.Stop(); pauseMusic.clip=null; }
            if (resume && speech && started) speech.UnPause();
            if (detailAudio)
            {
                detailAudio.volume=DetailVolume;
                if (resume) detailAudio.UnPause();
                else detailAudio.Stop();
            }
            if (music && ambience)
            {
                // Apply muted channels before restarting them, including changes made while paused.
                music.volume=Mathf.Min(music.volume,.33f*mix[0]*.01f);
                ambience.volume=Mathf.Min(ambience.volume,.48f*mix[1]*.01f);
                music.UnPause();
                ambience.UnPause();
            }
            if (effects)
            {
                if (resume) effects.UnPause();
                else effects.Stop();
            }
        }

        private AudioSource Channel(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = loop;
            return source;
        }

        private void Effect(string id)
        {
            var clip = Resources.Load<AudioClip>("Audio/Terra_" + id);
            if (!clip) return;
            if (id.StartsWith("UI_"))
            {
                if (!interfaceSounds) interfaceSounds = Channel(false);
                interfaceSounds.volume = mix[2]*.01f;
                interfaceSounds.PlayOneShot(clip,.35f);
                return;
            }
            if (!effects) effects = Channel(false);
            effects.volume=mix[2]*.01f*(Speaking ? .45f : 1);
            effects.PlayOneShot(clip,Speaking ? .21f : .45f);
        }

        private static void ChangeLoop(AudioSource channel, string id)
        {
            if (channel.clip)
            {
                var old = channel.clip;
                channel.Stop();
                channel.clip = null;
                Resources.UnloadAsset(old);
            }
            if (id == null) return;
            channel.clip = Resources.Load<AudioClip>("Audio/Terra_" + id);
            channel.volume = 0;
            if (channel.clip) channel.Play();
        }

        private void TickAudio()
        {
            if (speech) speech.volume=mix[3]*.01f;
            if (interfaceSounds) interfaceSounds.volume=mix[2]*.01f;
            if (pageAudio) pageAudio.volume=DetailVolume;
            if (detailAudio) detailAudio.volume=DetailVolume;
            if (paused)
            {
                pauseMusic.volume=Mathf.MoveTowards(pauseMusic.volume,.33f*mix[0]*.01f,Time.unscaledDeltaTime*1.5f);
                return;
            }
            string region = water == Water.Neriva ? "Neriva" : water == Water.Morna ? "Morna" :
                run.Stage == Stage.Title ? "Menu" : "Yelova";
            if (playingRegion != region)
            {
                if (!music) music = Channel(true);
                if (!ambience) ambience = Channel(true);
                ChangeLoop(music, region);
                ChangeLoop(ambience, region == "Menu" ? null : "Ortam_" + region);
                playingRegion = region;
            }
            bool end = run.Stage == Stage.Lost || (FreeSurvey && survey == Survey.Lost) ||
                (run.Stage == Stage.Complete && finished);
            float level = Speaking ? .22f : end ? .35f : 1;
            float step = Time.unscaledDeltaTime * (Speaking ? 1.8f : .37f);
            music.volume = Mathf.MoveTowards(music.volume, .33f*level*mix[0]*.01f, step);
            ambience.volume = Mathf.MoveTowards(ambience.volume, .48f*level*mix[1]*.01f, step);
            if (effects) effects.volume = mix[2]*.01f*(Speaking ? .45f : 1);
        }

        private void PlayDetail(Detail detail)
        {
            // The journal uses its own UI channel while the field is paused.
            bool paper=detail==Detail.Paper;
            if (!paper && paused) return;
            if (paper && !pageAudio) pageAudio=Channel(false);
            if (!paper && !detailAudio) detailAudio=Channel(false);
            var source=paper ? pageAudio : detailAudio;
            int index=(int)detail;
            if (!detailClips[index]) detailClips[index]=CreateDetail(detail);
            source.Stop();
            source.clip=detailClips[index];
            source.volume=DetailVolume;
            source.Play();
        }

        private static AudioClip CreateDetail(Detail detail)
        {
            const int rate=24000;
            float duration=detail==Detail.Paper ? .32f : detail==Detail.Discovery ? .73f : 2.12f;
            int samples=Mathf.RoundToInt(rate*duration);
            var data=new float[samples];
            var noise=new System.Random(817+(int)detail);
            float low=0,mid=0,soft=0;
            for(int i=0;i<samples;i++)
            {
                float t=(float)i/rate, u=t/duration;
                float envelope=Mathf.Sin(Mathf.PI*u);
                float white=(float)noise.NextDouble()*2-1;
                low+=.019f*(white-low);
                mid+=.22f*(white-mid);
                soft+=.065f*(white-soft);
                switch(detail)
                {
                    case Detail.Paper:
                        float folds=.65f+.22f*Mathf.Cos(43*t)+.13f*Mathf.Sin(117*t);
                        data[i]=.22f*envelope*folds*(white-mid)*(.35f+Mathf.Abs(mid));
                        break;
                    case Detail.Discovery:
                        data[i]=.115f*(Chime(t,587.33f)+.86f*Chime(t-.16f,880f))*
                            Mathf.Clamp01((duration-t)*12);
                        break;
                    case Detail.Breeze:
                        data[i]=.59f*envelope*(soft-low)*(.72f+.28f*Mathf.Cos(6*t));
                        break;
                    case Detail.Wave:
                        float crest=.6f-.4f*Mathf.Cos(10*t);
                        data[i]=envelope*(.52f*low+.25f*crest*(mid-soft));
                        break;
                }
            }
            var clip=AudioClip.Create("Terra "+detail,samples,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        private static float Chime(float t,float frequency)
        {
            if (t<=0) return 0;
            float phase=2*Mathf.PI*frequency*t;
            return Mathf.Clamp01(t*65)*Mathf.Exp(-8*t)*(Mathf.Sin(phase)+.12f*Mathf.Sin(2*phase));
        }

        private void StopSoundscape()
        {
            playingRegion = null;
            if (interfaceSounds) interfaceSounds.Stop();
            if (detailAudio) detailAudio.Stop();
            if (pageAudio) pageAudio.Stop();
            if (pauseMusic) ChangeLoop(pauseMusic,null);
            if (music) ChangeLoop(music,null);
            if (ambience) ChangeLoop(ambience,null);
            if (effects) effects.Stop();
        }
    }
}
