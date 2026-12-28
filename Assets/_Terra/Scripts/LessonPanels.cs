using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private bool walkToLight, lessonOpen, movieFailed, finished;
        private Population observed;
        private VideoPlayer player;
        private int insects, plants, explanation = -1, attempts;
        private bool reviewed;
        private string feedback;

        private void Retry()
        {
            if (Speaking || run.Stage != Stage.Result || run.Choice.correct) return;
            run.Retry();
            run.Observe();
            observed = run.Population;
            scroll = Vector2.zero;
            if (water == Water.None) meadow.Show(observed);
        }

        private void Shortcuts(Keyboard keys)
        {
            bool enter = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
            if (run.Stage == Stage.Transition) return;
            if (keys.rKey.wasPressedThisFrame) { if (run.Stage == Stage.Complete) StartRegion(); else Restart(); return; }
            if (run.Stage == Stage.Lost && enter) { Restart(); return; }
            int index = keys.aKey.wasPressedThisFrame ? 0 : keys.bKey.wasPressedThisFrame ? 1 :
                keys.cKey.wasPressedThisFrame ? 2 : -1;
            if (run.Stage == Stage.Observe)
            {
                if (index >= 0) Select(index);
            }
            else if (run.Stage == Stage.Result && enter)
            {
                if (run.Choice.correct) Advance();
                else Retry();
            }
            else if (run.Stage == Stage.Complete)
            {
                if (finished) { if (enter) StartRegion(); else if (keys.bKey.wasPressedThisFrame) Bonus(); return; }
                if (reviewed) { if (enter) RetryPrediction(); return; }
                if (keys.digit1Key.wasPressedThisFrame) insects = 1;
                if (keys.digit2Key.wasPressedThisFrame) insects = -1;
                if (keys.digit3Key.wasPressedThisFrame) plants = 1;
                if (keys.digit4Key.wasPressedThisFrame) plants = -1;
                if (index >= 0) explanation = index;
                if (enter) Evaluate();
            }
        }

        private void OpenLesson()
        {
            lessonOpen = true;
            movieFailed = false;
            if (!player)
            {
                player = gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.url = Application.streamingAssetsPath + "/Zincir.mp4";
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.renderMode = VideoRenderMode.APIOnly;
                player.errorReceived += (_, _) => movieFailed = true;
            }
            player.Play();
        }

        private void CloseLesson()
        {
            lessonOpen = false;
            if (player) player.Stop();
        }

        private void ToggleVideo()
        {
            if (player.isPlaying) player.Pause();
            else player.Play();
        }

        private void DrawLesson(float width, float height)
        {
            var panel = new Rect((width - 880) / 2, (height - 578) / 2, 880, 578);
            Box(panel, Panel, 20);
            BeginControls(panel);
            var screen = new Rect(40, 13, 800, 300);
            if (player.texture && !movieFailed)
                GUI.DrawTexture(screen, player.texture, ScaleMode.ScaleToFit);
            else GUI.Label(screen, movieFailed ? "Ot  ->  Tavşan  ->  Tilki" : "Video hazırlanıyor...", centered);
            GUI.Label(new Rect(40, 320, 802, 76), eventData.lesson, body);
            GUI.Label(new Rect(40, 404, 800, 84),
                "İpucu  |  Besin zinciri her zaman üreticiyle başlar; ok ( -> ) besinden onu tüketen canlıya doğru enerji aktarımını gösterir. Bir basamaktaki değişim tüm zinciri etkiler.", centered);
            if (!movieFailed)
                DrawButton(new Rect(40, 508, 380, 48), player.isPlaying ? "Duraklat  [Boşluk]" :
                    "Oynat  [Boşluk]", ToggleVideo, false);
            DrawButton(new Rect(440, 508, 400, 48), "Geri dön  [Esc]", CloseLesson);
            EndControls();
        }

        private void ResetTask()
        {
            attempts = 0;
            ClearPrediction();
        }

        private void ClearPrediction()
        {
            insects = plants = 0;
            explanation = -1;
            finished = reviewed = false;
            feedback = "";
        }

        private void RetryPrediction()
        {
            // Keep only parts already confirmed by the feedback.
            if (explanation==eventData.challenge.correctReason)
            {
                if (insects!=1) insects=0;
                if (plants!=-1) plants=0;
            }
            else
            {
                explanation=-1;
                if (insects!=1 || plants!=-1) insects=plants=0;
            }
            reviewed=false;
            feedback="";
        }

        private void Evaluate()
        {
            if (reviewed) return;
            if (insects == 0 || plants == 0 || explanation < 0)
            {
                feedback = "İki değişimi de işaretle ve bir gerekçe seç.";
                return;
            }
            attempts++;
            reviewed = true;
            var task = eventData.challenge;
            finished = task.Solved(insects, plants, explanation);
            RecordPond(task.correctReason);
            Effect(finished ? "Bolge_Kurtuldu" : "Yanlis_Karar");
            if (finished)
            {
                if (!completed)
                {
                    completed=true;
                    PlayerPrefs.SetInt(CompletedKey,1);
                    PlayerPrefs.Save();
                }
                Speak("ada_final");
            }
            if (finished) return;
            if (explanation==task.correctReason)
            {
                if (insects==1)
                    feedback="Gerekçen ve çekirge tahminin doğru. Çekirge sayısı arttığında ne kadar ot yenir? Geriye ne kadar ot kalır?";
                else if (plants==-1)
                    feedback="Gerekçen ve ot tahminin doğru. Kurbağalar daha az çekirge avlarsa hayatta kalan çekirge sayısı nasıl değişir?";
                else
                    feedback="Gerekçen doğru. Daha az çekirge avlanırsa hayatta kalan çekirge sayısı nasıl değişir? Ardından ot tüketimini düşün.";
            }
            else if (insects==1 && plants==-1)
                feedback="İki tahminin de doğru. Yalnızca gerekçeni yeniden düşün.\n"+task.explanations[explanation];
            else
                feedback=task.explanations[explanation]+"\nKurbağalar azalınca önce çekirge sayısı nasıl değişir? Bu değişim otları nasıl etkiler?";
        }

        private GUIStyle chainLabel, chainNote;
        private Texture2D hopper;

        private void DrawTask(float width, float height)
        {
            var task=eventData.challenge;
            float h=reviewed ? 554 : 604;
            var rect=new Rect((width-988)/2,(height-h)/2,988,h);
            Box(rect,Panel,24);
            BeginControls(rect);
            GUI.Label(new Rect(26,9,935,39),reviewed ? "Tahminini gözden geçir" : task.title,heading);
            GUI.Label(new Rect(27,49,935,54),task.prompt,body);
            DrawChain();
            if (reviewed)
            {
                GUI.Label(new Rect(32,246,924,34),"Seçtiğin gerekçe",chainLabel);
                GUI.Label(new Rect(32,279,924,56),task.reasons[explanation],centered);
                Box(new Rect(32,343,924,122),Jade,15);
                GUI.Label(new Rect(49,352,890,104),feedback,centered);
                DrawButton(new Rect(298,482,392,50),"Tekrar dene  [Enter]",RetryPrediction);
            }
            else
            {
                Prediction(26,"Ot",plants,3,v=>plants=v);
                Prediction(501,"Çekirge",insects,1,v=>insects=v);
                GUI.Label(new Rect(26,303,936,38),"Bu değişimin nedeni ne?",centered);
                for (int i=0;i<task.reasons.Length;i++)
                {
                    int n=i;
                    string text=(char)('A'+n)+"   "+task.reasons[n];
                    DrawButton(new Rect(26,345+52*n,936,46),Mark(text,explanation==n),()=>explanation=n,explanation==n);
                }
                GUI.Label(new Rect(26,496,936,36),string.IsNullOrEmpty(feedback) ? task.criteria : feedback,centered);
                DrawButton(new Rect(26,538,295,49),"Baştan başla  [R]",StartRegion,false);
                DrawButton(new Rect(600,538,362,49),"Tahminimi sına  [Enter]",Evaluate);
            }
            EndControls();
        }

        private void Prediction(float x,string name,int value,int digit,System.Action<int> choose)
        {
            GUI.Label(new Rect(x,249,116,49),name,centered);
            DrawButton(new Rect(x+117,249,161,49),Mark($"Artar  [{digit}]",value==1),()=>choose(1),value==1);
            DrawButton(new Rect(x+287,249,173,49),Mark($"Azalır  [{digit+1}]",value==-1),()=>choose(-1),value==-1);
        }

        private void DrawChain()
        {
            if (!atlas) atlas=Resources.Load<Texture2D>("Habitat/wild");
            if (!hopper) hopper=DrawGrasshopper();
            chainLabel ??= new GUIStyle(centered){fontSize=17,normal={textColor=Gold}};
            chainNote ??= new GUIStyle(centered){fontSize=16,normal={textColor=Ink}};
            Box(new Rect(26,105,936,130),Paper,16);
            float t=Time.time;
            void Group(float x,int prediction,bool grass)
            {
                int count=3+prediction*2;
                float gap=count==5 ? 36 : 49;
                for(int i=0;i<count;i++)
                {
                    float cx=x+(i-(count-1)*.5f)*gap;
                    if (grass) Specimen(0,cx,154,43);
                    else
                    {
                        float lift=7*Mathf.Max(0,Mathf.Sin(3.5f*t+i*2));
                        GUI.DrawTexture(new Rect(cx-24,138-lift,48,36),hopper);
                    }
                }
                string trend=prediction==0 ? "?" : prediction>0 ? "artar" : "azalır";
                GUI.Label(new Rect(x-116,184,232,38),(grass ? "Ot" : "Çekirge")+"   •   "+trend,chainNote);
            }
            Group(157,plants,true);
            ChainArrow(283,149,69);
            Group(478,insects,false);
            ChainArrow(603,149,69);
            float phase=Mathf.Repeat(t*.23f,1);
            float leave=reviewed ? 1 : phase>.93f ? 0 : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.58f,phase));
            float fade=reviewed ? .23f : 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,.93f,phase))+
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.93f,1,phase));
            for(int i=0;i<4;i++)
            {
                bool away=i>=2;
                var color=GUI.color;
                if (away) GUI.color=new Color(1,1,1,fade);
                Specimen(9,716+44*i+(away ? leave*44 : 0),153-(away ? 14*Mathf.Sin(leave*Mathf.PI) : 0),44);
                GUI.color=color;
            }
            GUI.Label(new Rect(679,184,275,38),"Kurbağa   •   4’ten 2’ye",chainNote);
        }

        private static void ChainArrow(float x,float y,float length)
        {
            Box(new Rect(x,y-2,length-8,4),Jade,2);
            for(int i=0;i<12;i++) Box(new Rect(x+length-i,y-i*.78f,2,1+i*1.56f),Jade,1);
        }

        private static string Mark(string text, bool chosen) => chosen ? ">  " + text + "  <" : text;
    }
}
