using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype : MonoBehaviour
    {
        [SerializeField, Min(1)] private int startingLives = 3;
        [SerializeField] private TextAsset[] eventFiles;
        public System.Collections.Generic.IReadOnlyList<StoryEvent> Events { get; private set; }

        private static readonly Color Ink = new(0.07f, 0.17f, 0.14f);
        private static readonly Color Panel = new(0.07f, 0.15f, 0.13f, 0.96f);
        private static readonly Color Cream = new(1, 0.98f, 0.89f);
        private static readonly Color Gold = new(1, 0.81f, 0.42f);
        private RegionRun run = new();
        private YelovaStage meadow;
        private MeadowEvent eventData;
        private StoryEvent Story => run.Current;
        private bool FreeSurvey => water != Water.None && run.Stage == Stage.Title;
        private float Progress => run.Stage == Stage.Transition
            ? Mathf.Clamp01(1 - (transitionEnds - Time.time) / transitionDuration)
            : run.Choice == null ? 0 : 1;
        private Vector2 scroll;
        private float transitionEnds, transitionDuration;
        private float? walkTarget;
        private float fadeUntil;
        private float hungerNoticeEnds;
        private readonly float[] highlightEnds = new float[3];
        private readonly bool[] increased = new bool[3];
        private Action pendingAction;
        private Font storyFont, strongFont;
        private GUIStyle body;
        private GUIStyle centered;
        private GUIStyle heading;
        private GUIStyle button;

        public StoryEvent[] ReadEvents()
        {
            if (eventFiles == null || eventFiles.Length == 0)
                throw new InvalidOperationException("Olay dosyaları sahneye bağlanmamış.");

            var events = new StoryEvent[eventFiles.Length];
            for (int i = 0; i < eventFiles.Length; i++)
            {
                var file = eventFiles[i];
                if (!file) throw new InvalidOperationException($"Olay dosyası eksik ({i + 1}).");
                events[i] = i == 0 ? JsonUtility.FromJson<MeadowEvent>(file.text)
                                   : JsonUtility.FromJson<StoryEvent>(file.text);
                if (events[i] == null || events[i].id != file.name || (i == 0 && file.name != "Yelova01"))
                    throw new InvalidOperationException($"Olay kimliği hatalı ({file.name}).");
            }
            if (events.Length != 9) throw new InvalidOperationException("Dokuz olay bekleniyor.");
            return events;
        }

        private void Start()
        {
            meadow = GetComponent<YelovaStage>();
            CacheMeadowIcons();
            discoveries=PlayerPrefs.GetInt(JournalKey,0);
            scenery = Resources.Load<Texture2D>("Habitat/Changes");
            Events = ReadEvents();
            eventData = (MeadowEvent)Events[0];
            fieldMask = meadow.sceneCamera.cullingMask;
            cover = Resources.Load<Texture2D>("TitleForest");
            ReadMix();
            OpenTitle();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            ReadInputDevice(keyboard);
            TickAudio();
            if (HandleOverlay(keyboard)) return;
            if (arriving) { TickArrival(keyboard); return; }
            if (run.ReadingOpening)
            {
                ReadOpeningInput(keyboard);
                return;
            }
            if (!VoicedOpening) TickHunts();
            // Ignore the entire frame in which speech ends, including queued clicks.
            if (Speaking)
            {
                pendingAction = null;
                if (water != Water.None)
                {
                    waterTime += Time.deltaTime;
                    waterMotion.Step(Time.deltaTime,0,MotionState.Idle,meadow.AnimationFPS);
                }
                else if (!VoicedOpening && run.Stage != Stage.Complete) meadow.TickWildlife(run,Time.deltaTime);
                TickSpeech();
                return;
            }
            Population before = run.Population;
            Action next = pendingAction;
            pendingAction = null;
            next?.Invoke();
            if (next != null) return;
            if (FreeSurvey) { UpdateWater(keyboard); return; }
            if (run.Stage == Stage.Title) { MenuInput(keyboard); return; }
            if (run.Stage == Stage.Transition)
            {
                TickRecoverySound();
                if (Time.time >= transitionEnds) run.Settle();
                else run.Project(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.87f,Progress)));
                var now = run.Population;
                if (water == Water.None && (run.Stage != Stage.Transition ||
                    (!run.DynamicMeadow && (now.grass!=before.grass || now.foxes!=before.foxes || now.rabbits!=before.rabbits))))
                    meadow.Show(now);
                if (run.Stage != Stage.Transition) { ReadOutcome(); return; }
            }
            if (water != Water.None)
            {
                if (run.Stage == Stage.Explore) UpdateWater(keyboard);
                else
                {
                    waterTime += Time.deltaTime;
                    waterMotion.Step(Time.deltaTime,0,MotionState.Idle,meadow.AnimationFPS);
                    if (keyboard != null) Shortcuts(keyboard);
                }
                return;
            }
            int losses = run.StarvationDeaths;
            float pace=run.Index==1 ? .3f+run.Population.flow*.007f : 1f;
            if (run.DynamicMeadow && run.Stage==Stage.Transition) pace*=run.TransitionSeconds/transitionDuration;
            meadow.TickWildlife(run,Time.deltaTime*pace);
            if (run.StarvationDeaths > losses)
                hungerNoticeEnds = Time.time + 2.8f;
            Highlight(0, run.Population.grass - before.grass);
            Highlight(1, run.Population.rabbits - before.rabbits);
            Highlight(2, run.Population.foxes - before.foxes);
            if (run.Stage != Stage.Explore)
            {
                if (keyboard != null) Shortcuts(keyboard);
                return;
            }
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { Restart(); return; }
            Vector2 dir=keyboard==null ? Vector2.zero : new Vector2(
                Axis(Held(keyboard.dKey) || Held(keyboard.rightArrowKey),Held(keyboard.aKey) || Held(keyboard.leftArrowKey)),
                Axis(Held(keyboard.wKey) || Held(keyboard.upArrowKey),Held(keyboard.sKey) || Held(keyboard.downArrowKey)));
            if (dir!=Vector2.zero)
            {
                walkTarget=null;
                walkToLight=false;
                meadow.Move(dir,keyboard.shiftKey.isPressed);
                return;
            }
            if (keyboard!=null && (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                walkToLight=true;
            if (walkToLight)
            {
                walkTarget=null;
                if (!meadow.WithinReach) meadow.WalkTo(meadow.lookout.position.x);
                if (meadow.WithinReach)
                {
                    walkToLight=false;
                    meadow.Move(Vector2.zero);
                    ObserveWithNarration();
                }
            }
            else if (walkTarget.HasValue)
            {
                if (meadow.WalkTo(walkTarget.Value)) walkTarget=null;
            }
            else meadow.Move(Vector2.zero);
        }

        private static bool Held(UnityEngine.InputSystem.Controls.KeyControl key) =>
            key.isPressed || key.wasPressedThisFrame;

        private static int Axis(bool positive, bool negative) =>
            (positive ? 1 : 0) - (negative ? 1 : 0);

        private void StartRegion() => BeginJourney(0);

        private void BeginJourney(int destination)
        {
            if (destination<0 || destination>4 || (destination!=0 && !completed)) return;
            if (water!=Water.None) ExitWater();
            CloseLesson();
            meadow.enabled=true;
            meadow.sceneCamera.cullingMask=fieldMask;
            walkToLight=false;
            newEntries=0;
            fadeUntil=hungerNoticeEnds=0;
            ResetReview();
            reviewStart=destination<3 ? destination*3 : 9;
            ResetTask();
            BeginArrival();
            if (destination==4)
            {
                run=new RegionRun();
                EnterWater(Water.Neriva);
            }
            else if (destination==3)
            {
                run.StartPond(Events,startingLives);
                meadow.ResetPlayer();
                meadow.Show(eventData.initial);
            }
            else
            {
                run.StartRoute(Events,reviewStart,startingLives);
                PrepareEvent();
            }
        }

        private void Home()
        {
            CancelSpeech();
            arriving=recalling=false;
            fadeUntil=0;
            if (water != Water.None) ExitWater();
            CloseLesson();
            run = new RegionRun();
            walkToLight = false;
            walkTarget=null;
            noteUntil=0;
            OpenTitle();
        }

        private void Restart()
        {
            run.RestartRegion();
            PrepareEvent();
        }

        private void Advance()
        {
            string previousRegion=Story.region;
            run.Continue();
            if (run.Stage == Stage.Complete)
            {
                ExitWater();
                meadow.ResetPlayer();
                meadow.Show(eventData.initial);
                ResetTask();
                BeginArrival();
                return;
            }
            if (Story.region!=previousRegion) BeginArrival();
            else fadeUntil=Time.time+.25f;
            PrepareEvent();
        }

        private void PrepareEvent()
        {
            walkToLight = false;
            walkTarget=null;
            noteUntil=0;
            CloseLesson();
            scroll = Vector2.zero;
            hungerNoticeEnds = 0;
            if (!arriving) BeginOpening();
            Array.Clear(highlightEnds, 0, highlightEnds.Length);
            if (run.Index >= 3)
            {
                EnterWater(run.Index < 6 ? Water.Neriva : Water.Morna);
                return;
            }
            if (water != Water.None) ExitWater();
            meadow.ResetPlayer(!run.DynamicMeadow);
            meadow.Show(run.Population);
        }

        private void Select(int choice)
        {
            CloseLesson();
            if (run.Stage != Stage.Observe) return;
            run.Select(choice);
            RecordChoice(choice);
            recoverySoundPending=Healing;
            Effect(run.Choice.correct ? "Dogru_Karar" : "Yanlis_Karar");
            if (water == Water.None) meadow.Show(run.Population);
            scroll = Vector2.zero;
            transitionDuration=Healing ? run.TransitionSeconds : PrepareConsequence();
            transitionEnds=Time.time+transitionDuration;
        }

        private void OnGUI()
        {
            if (eventData == null)
                return;

            if (SuppressTouchMouse()) return;
            // Speech cards and results accept scrolling. DrawButton keeps gameplay locked.
            if (overlay==Overlay.None && (Speaking || speechEndFrame==Time.frameCount) &&
                (Event.current.isKey || (!SpeechScroll && (Event.current.isMouse || Event.current.type==EventType.ScrollWheel))))
                Event.current.Use();

            if (body == null)
                InitializeStyles();

            float scale = Mathf.Min(3f,Mathf.Min(Screen.width / 1050f, Screen.height / 625f));
            if (scale<=0) return;
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (overlay!=Overlay.None || arriving)
            {
                if (overlay!=Overlay.None) DrawOverlay(width,height);
                else DrawArrival(width,height);
                GUI.matrix = previous;
                return;
            }
            bool won = run.Stage == Stage.Complete && finished;
            if (won || run.Stage == Stage.Lost || (FreeSurvey && survey == Survey.Lost))
            {
                DrawEnding(width,height,won);
                GUI.matrix = previous;
                return;
            }
            if (water != Water.None)
            {
                DrawWater(width, height);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
                if (FreeSurvey) { GUI.matrix = previous; return; }
            }
            if (OpeningVisible) DrawOpening(width,height);
            else if (run.Stage == Stage.Title) DrawTitle(width,height);
            else
            {
                if (run.Stage != Stage.Complete)
                {
                    if (Healing && water==Water.None) DrawMeadowRecovery(width,height);
                    if (run.Stage==Stage.Transition && !Healing) DrawClouds(width,height);
                    if (run.Stage==Stage.Explore && water==Water.None) DrawMeadowField(width,height);
                    DrawHud(width);
                }
                switch (run.Stage)
                {
                    case Stage.Complete:
                        DrawTask(width, height);
                        break;
                    case Stage.Observe:
                        DrawPanel(width, height);
                        break;
                    case Stage.Explore:
                        if (Speaking) IntroCaptions(width,height);
                        else if (water == Water.None) DrawControls(width, height);
                        break;
                    case Stage.Transition:
                        if (Healing) DrawRecoveryCaption(width,height);
                        else DrawConsequence(width,height);
                        break;
                    default:
                        DrawPanel(width, height);
                        break;
                }
            }
            if (run.Stage != Stage.Title && fadeUntil > Time.time)
                Box(new Rect(0,0,width,height),new Color(.01f,.08f,.07f,Mathf.Clamp01((fadeUntil-Time.time)*4)),0);
            GUI.matrix = previous;
        }

        private void InitializeStyles()
        {
            storyFont=Resources.Load<Font>("Fonts/Nunito-Regular");
            strongFont=Resources.Load<Font>("Fonts/Nunito-Bold");
            body = new GUIStyle(GUI.skin.label)
            {
                font=storyFont ? storyFont : GUI.skin.label.font, fontSize = 18, wordWrap = true, normal = { textColor = Cream },
                padding = new RectOffset(0, 0, 1, 1)
            };
            centered = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, font=strongFont ? strongFont : body.font, fontStyle=strongFont ? FontStyle.Normal : FontStyle.Bold };
            heading = new GUIStyle(body) { font=strongFont ? strongFont : body.font, fontStyle=strongFont ? FontStyle.Normal : FontStyle.Bold, fontSize = 26, normal = { textColor = Gold } };
            button = new GUIStyle(centered)
            {
                normal = { textColor = Ink }, hover = { textColor = Ink },
                active = { textColor = Ink }, focused = { textColor = Ink },
                onNormal = { textColor = Ink }, onHover = { textColor = Ink },
                onActive = { textColor = Ink }, onFocused = { textColor = Ink },
                padding = new RectOffset(13, 13, 6, 6)
            };
        }

        private void Highlight(int index, int delta)
        {
            if (delta == 0) return;
            increased[index] = delta > 0;
            highlightEnds[index] = Time.time + 1.1f;
        }

        private void DrawHud(float width)
        {
            Population p = run.Population;
            var location = new Rect(16,14,277,42);
            Box(location, Panel, 21);
            GUI.Label(location, $"{Story.region}    |    {Story.number} / 3", centered);
            var life = new Rect(width - 120,14,104,42);
            Box(life,Panel,21);
            GUI.Label(life,$"Can  {run.Lives}",centered);
            DrawCounters(width,p);
            if (run.Stage == Stage.Explore) EventBanner(width);
            if (!run.Simulating) return;
            bool lostRabbit = Time.time < hungerNoticeEnds;
            if (!lostRabbit && p.grass > 0) return;
            string message = lostRabbit ? "Bir tavşan açlıktan öldü." : "Otlar tükendi. Tavşanlar aç.";
            float w = Mathf.Min(width - 24, centered.CalcSize(new GUIContent(message)).x + 44);
            var notice = new Rect((width - w) / 2, run.Stage == Stage.Transition ? 66 : 139, w, 42);
            Box(notice, Panel, 21);
            GUI.Label(notice, message, centered);
        }

        private void DrawControls(float width, float height)
        {
            DrawButton(new Rect(20,height-67,205,48),"Duraklat  [Esc]",PauseGame,false);
            DrawButton(new Rect(235,height-67,125,48),"Günlük [G]",OpenJournal,false);
            string hint = meadow.WithinReach ? "Gözlemle  [E]" : "Işığa yürü  [E / tıkla]";
            DrawButton(new Rect(width / 2 - 157, height - 67, 314, 48), hint, () => walkToLight = true);
            if (width > 1000)
                DrawButton(new Rect(width - 283, height - 67, 265, 48), "Bölgeyi Yeniden Başlat  [R]", Restart, false);
            else
                DrawButton(new Rect(width - 180, 65, 164, 43), "Yeniden Başlat", Restart, false);
        }

        // LegacyRuntime lacks these glyphs in the Web player. Keep the original JSON intact.
        private string PanelText(string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (storyFont) return value;
            return value.Replace('“','"').Replace('”','"').Replace('—','-').Replace("…","...");
#else
            return value;
#endif
        }

        private GUIStyle reflectionLabel;

        private void DrawPanel(float width, float height)
        {
            bool asking = run.Stage == Stage.Observe;
            string text=PanelText(asking ? Story.situation : run.Choice.result);
            bool hasReflection=!asking && run.Choice.correct && !string.IsNullOrEmpty(run.Choice.reflection);
            bool showReflection=hasReflection && (!Speaking || adaSpeaking);
            float tw=asking ? 519 : 648;
            float resultHeight=body.CalcHeight(new GUIContent(text),tw)+6;
            string reflection=hasReflection ? PanelText(run.Choice.reflection) : "";
            float cardHeight=hasReflection ? body.CalcHeight(new GUIContent(reflection),tw-36)+54 : 0;
            float cardY=resultHeight+10;
            // Reserve space so the table stays put, but hide the card and its scroll range until Ada speaks.
            float fullHeight=hasReflection ? cardY+cardHeight : resultHeight;
            float length=showReflection ? fullHeight : resultHeight;
            float h = asking ? 447 : Mathf.Clamp(102+fullHeight+ComparisonHeight,
                Mathf.Max(460,ComparisonHeight+235),height-86);
            var panel = new Rect((width-1020)/2,asking ? height-h-14 : 71,1020,h);
            Box(panel,Panel,22);
            BeginControls(panel);
            GUI.Label(new Rect(26,11,661,47),asking ? Story.title :
                run.Choice.correct ? "Denge yeniden kuruluyor" : "Kararını gözden geçir",asking ? EventHeading : heading);
            if (!asking && run.Choice.correct && (!Speaking || adaSpeaking))
            {
                DrawSpeaker(new Rect(766,8,174,174));
                if (!Speaking) GUI.Label(new Rect(694,186,300,42),Story.speaker,centered);
            }
            if (Speaking)
            {
                SpeechStatus(new Rect(694,asking ? 8 : adaSpeaking ? 186 : 67,300,46));
            }
            float tableY=h-ComparisonHeight-20;
            var area = new Rect(26,67,tw+20,asking ? h-84 : tableY-79);
            if (showReflection && alignReflection)
            {
                scroll.y=Mathf.Clamp(cardY,0,Mathf.Max(0,length-area.height));
                alignReflection=false;
            }
            DragText(area,ref scroll,length);
            scroll = GUI.BeginScrollView(area,scroll,new Rect(0,0,tw,length));
            GUI.Label(new Rect(0,0,tw,resultHeight),text,body);
            if (showReflection)
            {
                Box(new Rect(0,cardY,tw,cardHeight),Jade,12);
                reflectionLabel ??= new GUIStyle(heading){fontSize=19};
                GUI.Label(new Rect(18,cardY+7,tw-36,29),"Ada’nın çıkarımı",reflectionLabel);
                GUI.Label(new Rect(18,cardY+40,tw-36,cardHeight-46),reflection,body);
            }
            GUI.EndScrollView();
            if (asking)
            {
                for(int i=0;i<3;i++)
                {
                    int n=i;
                    DrawButton(new Rect(574,61+i*99,421,89),PanelText(Story.choices[i].label),()=>Select(n),false);
                }
                GUI.Label(new Rect(574,365,421,58),"A, B veya C şıklarından birini seç.",centered);
            }
            else
            {
                DrawComparison(26,tableY,648);
                float top=run.Choice.correct ? 247 : (h-214)*.5f+14;
                DrawButton(new Rect(714,top,278,58),run.Choice.button+"  [Enter]", run.Choice.correct ? Advance : Retry);
                DrawButton(new Rect(714,top+71,278,60),"Bölgeyi yeniden başlat  [R]",Restart,false);
                DrawButton(new Rect(714,top+142,278,58),"Duraklat  [Esc]",PauseGame,false);
            }
            EndControls();
            if (asking && !Speaking)
                DrawButton(new Rect(width-245,76,229,44),newEntries>0 ? $"Günlük  +{newEntries} yeni  [G]" : "Doğa günlüğü  [G]",OpenJournal,false);
        }

        private void DrawButton(Rect rect, string label, Action action, bool primary = true)
        {
            label=Hint(label);
            button.fontSize=18;
            if (label.Length>0)
            {
                var content=new GUIContent(label);
                while (button.fontSize>13 && button.CalcHeight(content,rect.width)>rect.height)
                    button.fontSize--;
            }
            if (Speaking)
            {
                Box(rect,new Color(.72f,.79f,.69f),13);
                GUI.Label(rect,label,button);
                button.fontSize=18;
                return;
            }
            bool hover = rect.Contains(Event.current.mousePosition);
            Color tint = primary ? Gold : new Color(0.94f, 0.96f, 0.83f);
            Box(rect, hover ? Color.Lerp(tint, Color.white, 0.42f) : tint, 13);
            if (Tapped(rect) && pendingAction == null)
            {
                // Apply once in Update, outside Unity's repeated GUI passes.
                pendingAction = () =>
                {
                    scroll = Vector2.zero;
                    if (action!=OpenJournal) Effect("UI_Tiklama");
                    action();
                };
            }
            GUI.Label(rect, label, button);
            button.fontSize=18;
        }

        private static void Box(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, radius);
        }
    }
}
