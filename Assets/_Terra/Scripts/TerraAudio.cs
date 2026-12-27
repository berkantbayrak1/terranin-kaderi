using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private AudioSource music, ambience, effects;
        private AudioSource pauseMusic, interfaceSounds;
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
            if (!pauseMusic) pauseMusic=Channel(true);
            ChangeLoop(pauseMusic,"Menu");
        }

        private void ResumeAudio(bool resume)
        {
            if (pauseMusic) { pauseMusic.Stop(); pauseMusic.clip=null; }
            if (resume && speech && started) speech.UnPause();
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

        private void StopSoundscape()
        {
            playingRegion = null;
            if (interfaceSounds) interfaceSounds.Stop();
            if (pauseMusic) ChangeLoop(pauseMusic,null);
            if (music) ChangeLoop(music,null);
            if (ambience) ChangeLoop(ambience,null);
            if (effects) effects.Stop();
        }
    }
}
