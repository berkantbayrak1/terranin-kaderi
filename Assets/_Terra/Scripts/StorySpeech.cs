using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        // One source for the entire story. An answer and Ada's reflection form one locked turn.
        private AudioSource speech;
        private string nextLine, currentLine;
        private const string HeardKey="Terra.Heard.v1.";
        private bool canSkip, skipHeld, played;
        private Rect skipScreen;
        private int speechEndFrame=-1;
        private GUIStyle speechLabel,skipLabel;
        private bool adaSpeaking, alignReflection;
        private bool SpeechScroll => VoicedOpening || (Speaking && run.Stage==Stage.Result);
        private bool started;
        private float loadingSince;
        private bool Speaking => run.Listening;
        private string VoiceId => Story.id.ToLowerInvariant();

        private void ObserveWithNarration()
        {
            if (Speaking || run.Stage != Stage.Explore) return;
            run.Observe();
            observed = run.Population;
            Discover(observed);
            scroll = Vector2.zero;
            Speak(VoiceId + "_anlatici");
        }

        private void ReadOutcome()
        {
            scroll=Vector2.zero;
            alignReflection=false;
            if (run.Stage == Stage.Lost) Effect("Bolge_Yok_Oldu");
            else if (!run.Choice.correct) Effect("Can_Kaybi");
            else Effect(Story.number == 3 ? "Bolge_Kurtuldu" : "Yildiz");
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
            speech.volume=mix[3]*.01f;
            run.Listening = true;
            nextLine = followUp;
            BeginLine(line);
        }

        private void BeginLine(string line)
        {
            currentLine=line;
            alignReflection=line.EndsWith("_ada_son",System.StringComparison.Ordinal);
            canSkip=PlayerPrefs.GetInt(HeardKey+line,0)==1;
            skipScreen=default;
            skipHeld=played=started=false;
            var clip = Resources.Load<AudioClip>("Ses/" + line);
            if (!clip || clip.loadState == AudioDataLoadState.Failed)
            {
                Debug.LogError("Ses kaydı okunamadı: " + line);
                FinishLine();
                return;
            }
            adaSpeaking = line == "ada_final" || line.EndsWith("_ada") || line.EndsWith("_ada_son");
            if (adaSpeaking) SetMouthTrack(line);
            loadingSince = Time.realtimeSinceStartup;
            speech.clip = clip;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        private void TickSpeech()
        {
            if (!Application.isFocused || AudioListener.pause) return;
            if (canSkip && SkipRequested())
            {
                FinishLine();
                return;
            }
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
            if (speech.isPlaying) { played=true; return; }
            // Only a natural end of a running source counts. Skips, failed loads and exits bypass this.
            if (played && !canSkip && clip.loadState==AudioDataLoadState.Loaded)
            {
                PlayerPrefs.SetInt(HeardKey+currentLine,1);
                PlayerPrefs.Save();
            }
            FinishLine();
        }

        private bool SkipRequested()
        {
            if (Keyboard.current?.spaceKey.wasPressedThisFrame==true) return true;
            if (skipScreen.width<=0) return false;
            if (fingerUp && skipScreen.Contains(firstPoint) && skipScreen.Contains(lastPoint)) return true;
            var mouse=Mouse.current;
            if (mouse==null || Time.unscaledTime<=touchMouseUntil) return false;
            bool inside=skipScreen.Contains(ScreenPoint(mouse.position.ReadValue()));
            if (mouse.leftButton.wasPressedThisFrame) skipHeld=inside;
            if (!mouse.leftButton.wasReleasedThisFrame) return false;
            bool accepted=skipHeld && inside;
            skipHeld=false;
            return accepted;
        }

        private void FinishLine()
        {
            speechEndFrame=Time.frameCount;
            canSkip=skipHeld=trackingTouch=fingerUp=fingerHeld=false;
            skipScreen=default;
            pendingAction=null;
            var following = nextLine;
            nextLine = null;
            ReleaseClip();
            if (following != null) BeginLine(following);
            else
            {
                run.Listening = false;
                if (run.Stage==Stage.Complete && finished) OpenReport();
            }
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

        private void CancelSpeech()
        {
            ReleaseClip();
            currentLine=nextLine=null;
            run.Listening=canSkip=skipHeld=started=played=false;
            skipScreen=default;
            pendingAction=null;
        }

        private void OnDisable()
        {
            CloseOverlayOnDisable();
            StopSoundscape();
            CancelSpeech();
            run.ReadingOpening=recalling=false;
        }

        private void SpeechStatus(Rect rect)
        {
            // Only this target is read during the speech lock. Convert panel, ending and HUD
            // positions back to screen pixels so a tap cannot hit a choice underneath.
            if (canSkip)
            {
                var skip=new Rect(rect.xMax-126,rect.y,126,rect.height);
                rect.width-=133;
                if (Event.current.type==EventType.Repaint)
                {
                    var m=GUI.matrix;
                    skipScreen=new Rect(m.MultiplyPoint3x4(skip.position+groupOrigin),
                        m.MultiplyVector(skip.size));
                }
                Box(skip,skipHeld ? Cream : Gold,12);
                skipLabel ??=new GUIStyle(button){fontSize=15,padding=new RectOffset(2,2,0,0)};
                GUI.Label(skip,Hint("Geç  [Boşluk]"),skipLabel);
            }
            Box(rect, new Color(.035f,.19f,.17f,.98f),12);
            float progress = started && speech && speech.clip ? Mathf.Clamp01(speech.time / speech.clip.length) : 0;
            var line = new Rect(rect.x+14,rect.yMax-10,rect.width-28,4);
            Box(line,new Color(.19f,.37f,.32f),2);
            line.width *= progress;
            if (line.width > 0) Box(line,Gold,2);
            rect.height -= 8;
            speechLabel ??=new GUIStyle(centered);
            speechLabel.fontSize=rect.width<185 ? 15 : 18;
            GUI.Label(rect,adaSpeaking ? "Ada konuşuyor" : "Anlatıcı konuşuyor",speechLabel);
        }

        private void IntroCaptions(float width, float height)
        {
            var text = new GUIContent(PanelText(Story.dialogue));
            const float captionWidth = 742;
            float h = body.CalcHeight(text,captionWidth)+4;
            var area = new Rect((width-988)/2,height-h-92,988,h+75);
            Box(area,Panel,22);
            DrawSpeaker(new Rect(area.x+10,area.yMax-184,178,178));
            SpeechStatus(new Rect(area.x+201,area.y+8,canSkip ? 379 : 224,44));
            GUI.Label(new Rect(area.x+208,area.y+56,captionWidth,h),text,body);
        }
    }
}
