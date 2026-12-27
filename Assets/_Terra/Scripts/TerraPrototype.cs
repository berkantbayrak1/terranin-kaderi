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
            ? Mathf.Clamp01(1 - (transitionEnds - Time.unscaledTime) / run.TransitionSeconds)
            : run.Choice == null ? 0 : 1;
        private Vector2 scroll;
        private float transitionEnds;
        private float fadeUntil;
        private float hungerNoticeEnds;
        private readonly float[] highlightEnds = new float[3];
        private readonly bool[] increased = new bool[3];
        private Action pendingAction;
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
            scenery = Resources.Load<Texture2D>("Habitat/Changes");
            Events = ReadEvents();
            eventData = (MeadowEvent)Events[0];
            fieldMask = meadow.sceneCamera.cullingMask;
            cover = Resources.Load<Texture2D>("TitleForest");
            OpenTitle();
        }

        private void Update()
        {
            // Ignore the entire frame in which speech ends, including queued clicks.
            if (Speaking)
            {
                pendingAction = null;
                if (water != Water.None)
                {
                    waterTime += Time.deltaTime;
                    waterMotion.Step(Time.deltaTime,0,MotionState.Idle,meadow.AnimationFPS);
                }
                else if (run.Stage != Stage.Complete) meadow.TickWildlife(run,Time.deltaTime);
                TickSpeech();
                return;
            }
            Population before = run.Population;
            Action next = pendingAction;
            pendingAction = null;
            next?.Invoke();
            var keyboard = Keyboard.current;
            if (next != null) return;
            if (FreeSurvey) { UpdateWater(keyboard); return; }
            if (run.Stage == Stage.Title) { MenuInput(keyboard); return; }
            if (run.Stage == Stage.Transition)
            {
                if (Time.unscaledTime >= transitionEnds) run.Settle();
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
            meadow.TickWildlife(run, Time.deltaTime * (run.Index == 1 ? .3f + run.Population.flow * .007f : 1f));
            if (run.StarvationDeaths > losses)
                hungerNoticeEnds = Time.unscaledTime + 2.8f;
            Highlight(0, run.Population.grass - before.grass);
            Highlight(1, run.Population.rabbits - before.rabbits);
            Highlight(2, run.Population.foxes - before.foxes);
            if (run.Stage != Stage.Explore)
            {
                if (keyboard != null) Shortcuts(keyboard);
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Home(); return; }
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { Restart(); return; }
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                walkToLight = true;
            if (meadow.WithinReach && (walkToLight || (keyboard != null && keyboard.eKey.wasPressedThisFrame)))
            {
                meadow.Move(Vector2.zero);
                walkToLight = false;
                ObserveWithNarration();
                return;
            }
            if (walkToLight)
            {
                float direction = Mathf.Sign(meadow.lookout.position.x - meadow.ada.transform.position.x);
                meadow.Move(Vector2.right * direction);
                return;
            }
            if (keyboard == null) { meadow.Move(Vector2.zero); return; }
            meadow.Move(new Vector2(
                Axis(Held(keyboard.dKey) || Held(keyboard.rightArrowKey),
                     Held(keyboard.aKey) || Held(keyboard.leftArrowKey)),
                Axis(Held(keyboard.wKey) || Held(keyboard.upArrowKey),
                     Held(keyboard.sKey) || Held(keyboard.downArrowKey))), keyboard.shiftKey.isPressed);
        }

        private static bool Held(UnityEngine.InputSystem.Controls.KeyControl key) =>
            key.isPressed || key.wasPressedThisFrame;

        private static int Axis(bool positive, bool negative) =>
            (positive ? 1 : 0) - (negative ? 1 : 0);

        private void StartRegion()
        {
            fadeUntil = Time.unscaledTime+.32f;
            meadow.enabled = true;
            meadow.sceneCamera.cullingMask = fieldMask;
            run.StartRoute(Events, 0, startingLives);
            PrepareEvent();
        }

        private void Home()
        {
            if (water != Water.None) ExitWater();
            CloseLesson();
            run = new RegionRun();
            walkToLight = false;
            OpenTitle();
        }

        private void Restart()
        {
            run.RestartRegion();
            PrepareEvent();
        }

        private void Advance()
        {
            run.Continue();
            if (run.Stage == Stage.Complete)
            {
                ExitWater();
                meadow.ResetPlayer();
                meadow.Show(eventData.initial);
                ResetTask();
                return;
            }
            PrepareEvent();
        }

        private void PrepareEvent()
        {
            walkToLight = false;
            CloseLesson();
            scroll = Vector2.zero;
            hungerNoticeEnds = 0;
            Speak(VoiceId + "_ada");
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
            if (water == Water.None) meadow.Show(run.Population);
            scroll = Vector2.zero;
            transitionEnds = Time.unscaledTime + run.TransitionSeconds;
        }

        private void OnGUI()
        {
            if (eventData == null)
                return;

            if (Speaking && (Event.current.isMouse || Event.current.isKey || Event.current.type == EventType.ScrollWheel))
                Event.current.Use();

            if (body == null)
                InitializeStyles();

            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1050f, Screen.height / 625f), 0.1f, 3f);
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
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
            if (run.Stage == Stage.Title) DrawTitle(width,height);
            else
            {
                if (run.Stage != Stage.Complete)
                {
                    DrawHud(width);
                }
                switch (run.Stage)
                {
                    case Stage.Complete:
                        DrawTask(width, height);
                        break;
                    case Stage.Observe:
                        if (lessonOpen) DrawLesson(width, height);
                        else DrawPanel(width, height);
                        break;
                    case Stage.Explore:
                        if (Speaking) IntroCaptions(width,height);
                        else if (water == Water.None) DrawControls(width, height);
                        break;
                    case Stage.Transition:
                        Caption(width, height, TransitionCaption());
                        break;
                    default:
                        DrawPanel(width, height);
                        break;
                }
            }
            if (run.Stage != Stage.Title && fadeUntil > Time.unscaledTime)
                Box(new Rect(0,0,width,height),new Color(.01f,.08f,.07f,Mathf.Clamp01((fadeUntil-Time.unscaledTime)*4)),0);
            GUI.matrix = previous;
        }

        private string TransitionCaption()
        {
            if (!run.DynamicMeadow) return Story.title + "   /   " + run.Choice.label[0];
            if (!run.RestoringFoxes) return "Çayır değişiyor...";
            if (run.FoxStarvationDeaths > 0) return "Av bulamayan bir tilki açlıktan öldü.";
            return run.Population.foxes > run.Choice.immediate.foxes
                ? "Yeterli besin bulan tilkilerin bir yavrusu oldu."
                : "Tilkiler çayıra döndü. Zaman geçiyor...";
        }

        private void InitializeStyles()
        {
            body = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18, wordWrap = true, normal = { textColor = Cream },
                padding = new RectOffset(0, 0, 1, 1)
            };
            centered = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            heading = new GUIStyle(body) { fontStyle = FontStyle.Bold, fontSize = 26, normal = { textColor = Gold } };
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
            highlightEnds[index] = Time.unscaledTime + 1.1f;
        }

        private void DrawCount(Rect rect, int index, string text)
        {
            Color tint = Panel;
            if (Time.unscaledTime < highlightEnds[index])
                tint = increased[index] ? new Color(0.1f, 0.4f, 0.22f) : new Color(0.56f, 0.22f, 0.08f);
            Box(rect, tint, 21);
            GUI.Label(rect, text, centered);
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
            if (water == Water.None)
            {
                DrawCount(new Rect(width-542,14,128,42),0,$"Ot  {p.grass}");
                DrawCount(new Rect(width-407,14,139,42),1,$"Tavşan  {p.rabbits}");
                DrawCount(new Rect(width-261,14,133,42),2,$"Tilki  {p.foxes}");
            }
            else
            {
                var info = new Rect(width-727,14,597,42);
                Box(info,Surface,21);
                GUI.Label(info,AtSea ?
                    $"Kelp  {p.kelp}     Kestane  {p.urchins}     Samur  {p.otters}     Orka  {p.orcas}" :
                    $"Sivrisinek  {p.mosquitoes}     Yusufçuk  {p.dragonflies}     Kurbağa  {p.frogs}",centered);
            }
            if (run.Stage == Stage.Explore)
            {
                var name = new Rect((width-560)/2,70,560,42);
                Box(name,Panel,19);
                GUI.Label(name, Story.title, centered);
            }
            if (!run.Simulating) return;
            bool lostRabbit = Time.unscaledTime < hungerNoticeEnds;
            if (!lostRabbit && p.grass > 0) return;
            string message = lostRabbit ? "Bir tavşan açlıktan öldü." : "Otlar tükendi. Tavşanlar aç.";
            float w = Mathf.Min(width - 24, centered.CalcSize(new GUIContent(message)).x + 44);
            var notice = new Rect((width - w) / 2, run.Stage == Stage.Transition ? 66 : 116, w, 42);
            Box(notice, Panel, 21);
            GUI.Label(notice, message, centered);
        }

        private void DrawControls(float width, float height)
        {
            DrawButton(new Rect(20,height-67,205,48),"Ana menü  [Esc]",Home,false);
            string hint = meadow.WithinReach ? "Gözlemle  [E]" : "Işığa yürü  [E / tıkla]";
            DrawButton(new Rect(width / 2 - 157, height - 67, 314, 48), hint, () => walkToLight = true);
            if (width > 1000)
                DrawButton(new Rect(width - 283, height - 67, 265, 48), "Bölgeyi Yeniden Başlat  [R]", Restart, false);
            else
                DrawButton(new Rect(width - 180, 65, 164, 43), "Yeniden Başlat", Restart, false);
        }

        private void Caption(float width, float height, string text)
        {
            float size = Mathf.Min(width - 24, centered.CalcSize(new GUIContent(text)).x + 54);
            var rect = new Rect((width - size) / 2, height - 67, size, 48);
            Box(rect, Panel, 22);
            GUI.Label(rect, text, centered);
        }

        // LegacyRuntime lacks these glyphs in the Web player. Keep the original JSON intact.
        private static string PanelText(string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return value.Replace('“','"').Replace('”','"').Replace('—','-').Replace("…","...");
#else
            return value;
#endif
        }

        private void DrawPanel(float width, float height)
        {
            bool asking = run.Stage == Stage.Observe;
            float h = asking ? 447 : 338;
            var panel = new Rect((width-1020)/2,asking ? height-h-14 : 71,1020,h);
            Box(panel,Panel,22);
            GUI.BeginGroup(panel);
            GUI.Label(new Rect(26,16,972,40),asking ? Story.title :
                run.Choice.correct ? "Denge yeniden kuruluyor" : "Kararını gözden geçir",heading);
            if (Speaking) SpeechStatus(new Rect(694,8,300,46));
            string text = asking ? Story.speaker+"   "+Story.dialogue+"\n\n"+Story.situation :
                run.Choice.result + (string.IsNullOrEmpty(run.Choice.reflection) ? "" : "\n\n"+Story.speaker+"   "+run.Choice.reflection);
            if (!asking && water==Water.None)
            {
                var p = run.Population;
                text += $"\n\nÖnce / sonra    Ot {observed.grass} / {p.grass}     Tavşan {observed.rabbits} / {p.rabbits}     Tilki {observed.foxes} / {p.foxes}";
            }
            text = PanelText(text);
            float tw = asking ? 519 : 648;
            var area = new Rect(26,67,tw+20,h-84);
            float length = body.CalcHeight(new GUIContent(text),tw)+6;
            scroll = GUI.BeginScrollView(area,scroll,new Rect(0,0,tw,length));
            GUI.Label(new Rect(0,0,tw,length),text,body);
            GUI.EndScrollView();
            if (asking)
            {
                for(int i=0;i<3;i++)
                {
                    int n=i;
                    DrawButton(new Rect(574,61+i*99,421,89),PanelText(Story.choices[i].label),()=>Select(n),false);
                }
                if(run.DynamicMeadow)
                    DrawButton(new Rect(574,365,421,58),"İpucu ve kısa video  [H]",OpenLesson);
                else GUI.Label(new Rect(574,365,421,58),"A, B veya C şıklarından birini seç.",centered);
            }
            else
            {
                DrawButton(new Rect(714,98,278,58),run.Choice.button+"  [Enter]", run.Choice.correct ? Advance : Retry);
                DrawButton(new Rect(714,174,278,60),"Bölgeyi yeniden başlat  [R]",Restart,false);
                DrawButton(new Rect(714,249,278,58),"Ana menü  [Esc]",Home,false);
            }
            GUI.EndGroup();
        }

        private void DrawButton(Rect rect, string label, Action action, bool primary = true)
        {
            if (Speaking)
            {
                Box(rect,new Color(.72f,.79f,.69f),13);
                GUI.Label(rect,label,button);
                return;
            }
            bool hover = rect.Contains(Event.current.mousePosition);
            Color tint = primary ? Gold : new Color(0.94f, 0.96f, 0.83f);
            Box(rect, hover ? Color.Lerp(tint, Color.white, 0.42f) : tint, 13);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && pendingAction == null)
            {
                // Apply once in Update, outside Unity's repeated GUI passes.
                pendingAction = () =>
                {
                    scroll = Vector2.zero;
                    action();
                };
            }
            GUI.Label(rect, label, button);
        }

        private static void Box(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, radius);
        }
    }
}