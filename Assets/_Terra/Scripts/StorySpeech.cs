using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        // One source for the entire story. An answer and Ada's reflection form one locked turn.
        private AudioSource speech;
        private string nextLine;
        private bool adaSpeaking;
        private bool started;
        private float loadingSince;
        private bool Speaking => run.Listening;
        private string VoiceId => Story.id.ToLowerInvariant();

        private void ObserveWithNarration()
        {
            if (Speaking || run.Stage != Stage.Explore) return;
            run.Observe();
            observed = run.Population;
            scroll = Vector2.zero;
            Speak(VoiceId + "_anlatici");
        }

        private void ReadOutcome()
        {
            int index = System.Array.IndexOf(Story.choices,run.Choice);
            Speak(VoiceId + "_sonuc_" + "abc"[index],run.Choice.correct ? VoiceId + "_ada_son" : null);
        }

        private void Speak(string line, string followUp = null)
        {
            if (Speaking) return;
            pendingAction = null;
            if (!speech)
            {
                speech = gameObject.AddComponent<AudioSource>();
                speech.playOnAwake = false;
                speech.spatialBlend = 0;
                speech.loop = false;
            }
            run.Listening = true;
            nextLine = followUp;
            BeginLine(line);
        }

        private void BeginLine(string line)
        {
            var clip = Resources.Load<AudioClip>("Ses/" + line);
            if (!clip || clip.loadState == AudioDataLoadState.Failed)
            {
                Debug.LogError("Ses kaydı okunamadı: " + line);
                FinishLine();
                return;
            }
            adaSpeaking = line == "ada_final" || line.EndsWith("_ada") || line.EndsWith("_ada_son");
            started = false;
            loadingSince = Time.realtimeSinceStartup;
            speech.clip = clip;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        private void TickSpeech()
        {
            if (!Application.isFocused || AudioListener.pause) return;
            var clip = speech.clip;
            if (!started)
            {
                if (clip.loadState == AudioDataLoadState.Loaded)
                {
                    speech.Play();
                    started = true;
                }
                else if (clip.loadState == AudioDataLoadState.Failed || Time.realtimeSinceStartup-loadingSince>15f)
                {
                    Debug.LogError("Ses yüklenemedi: " + clip.name);
                    FinishLine();
                }
                return;
            }
            if (!speech.isPlaying) FinishLine();
        }

        private void FinishLine()
        {
            var following = nextLine;
            nextLine = null;
            ReleaseClip();
            if (following != null) BeginLine(following);
            else run.Listening = false;
        }

        private void ReleaseClip()
        {
            if (!speech || !speech.clip) return;
            var old = speech.clip;
            speech.Stop();
            speech.clip = null;
            // Each recording belongs to this player. Do not keep a whole story of decoded PCM in RAM.
            Resources.UnloadAsset(old);
        }

        private void OnDisable()
        {
            ReleaseClip();
            nextLine = null;
            run.Listening = false;
            pendingAction = null;
        }

        private void SpeechStatus(Rect rect)
        {
            Box(rect, new Color(.035f,.19f,.17f,.98f),12);
            float progress = started && speech && speech.clip ? Mathf.Clamp01(speech.time / speech.clip.length) : 0;
            var line = new Rect(rect.x+14,rect.yMax-10,rect.width-28,4);
            Box(line,new Color(.19f,.37f,.32f),2);
            line.width *= progress;
            if (line.width > 0) Box(line,Gold,2);
            rect.height -= 8;
            GUI.Label(rect,adaSpeaking ? "Ada konuşuyor" : "Anlatıcı konuşuyor",centered);
        }

        private void IntroCaptions(float width, float height)
        {
            var text = new GUIContent(PanelText(Story.dialogue));
            const float captionWidth = 702;
            float h = Mathf.Max(55,body.CalcHeight(text,captionWidth)+6);
            var area = new Rect((width-976)/2,height-h-42,976,h+26);
            Box(area,Panel,18);
            SpeechStatus(new Rect(area.x+14,area.center.y-26,212,52));
            GUI.Label(new Rect(area.x+244,area.y+13,captionWidth,h),text,body);
        }
    }
}
