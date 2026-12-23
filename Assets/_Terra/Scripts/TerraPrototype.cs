using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype : MonoBehaviour
    {
        [SerializeField, Min(1)] private int startingLives = 3;
        [SerializeField] private TextAsset firstEvent;

        private static readonly Color Ink = new(0.07f, 0.17f, 0.14f);
        private static readonly Color Panel = new(0.07f, 0.15f, 0.13f, 0.96f);
        private static readonly Color Cream = new(1, 0.98f, 0.89f);
        private static readonly Color Gold = new(1, 0.81f, 0.42f);
        private readonly RegionRun run = new();
        private YelovaStage meadow;
        private MeadowEvent eventData;
        private Vector2 scroll;
        private float transitionEnds;
        private float hungerNoticeEnds;
        private readonly float[] highlightEnds = new float[3];
        private readonly bool[] increased = new bool[3];
        private Action pendingAction;
        private GUIStyle body;
        private GUIStyle centered;
        private GUIStyle heading;
        private GUIStyle title;
        private GUIStyle button;

        private void Start()
        {
            meadow = GetComponent<YelovaStage>();
            eventData = JsonUtility.FromJson<MeadowEvent>(firstEvent.text);
            meadow.Show(eventData.initial);
        }

        private void Update()
        {
            Population before = run.Population;
            Action next = pendingAction;
            pendingAction = null;
            bool wasInWater = water != Water.None;
            next?.Invoke();
            if (wasInWater || water != Water.None)
            {
                if (next == null) TickWater(Keyboard.current);
                return;
            }

            if (run.Stage == Stage.Transition && Time.unscaledTime >= transitionEnds)
            {
                run.Settle();
                meadow.Show(run.Population);
            }
            int losses = run.StarvationDeaths;
            meadow.TickWildlife(run, Time.deltaTime);
            if (run.StarvationDeaths > losses)
                hungerNoticeEnds = Time.unscaledTime + 2.8f;
            if (next == null || run.Stage == Stage.Transition)
            {
                Highlight(0, run.Population.grass - before.grass);
                Highlight(1, run.Population.rabbits - before.rabbits);
                Highlight(2, run.Population.foxes - before.foxes);
            }
            Keyboard keyboard = Keyboard.current;
            if (run.Stage != Stage.Explore)
            {
                if (next == null && keyboard != null) Shortcuts(keyboard);
                return;
            }
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { StartRegion(); return; }
            if (meadow.WithinReach && (walkToLight || (keyboard != null && keyboard.eKey.wasPressedThisFrame)))
            {
                meadow.Move(Vector2.zero);
                walkToLight = false;
                run.Observe();
                observed = run.Population;
                scroll = Vector2.zero;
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
                     Held(keyboard.sKey) || Held(keyboard.downArrowKey))));
        }

        private static bool Held(UnityEngine.InputSystem.Controls.KeyControl key) =>
            key.isPressed || key.wasPressedThisFrame;

        private static int Axis(bool positive, bool negative) =>
            (positive ? 1 : 0) - (negative ? 1 : 0);

        private void StartRegion()
        {
            run.StartRegion(eventData, startingLives);
            ResetMeadow();
        }

        private void ResetMeadow()
        {
            walkToLight = false;
            ResetTask();
            CloseLesson();
            hungerNoticeEnds = 0;
            Array.Clear(highlightEnds, 0, highlightEnds.Length);
            meadow.ResetPlayer();
            meadow.Show(run.Population);
        }

        private void Select(int choice)
        {
            CloseLesson();
            run.Select(choice);
            meadow.Show(run.Population);
            transitionEnds = Time.unscaledTime + run.TransitionSeconds;
        }

        private void OnGUI()
        {
            if (eventData == null)
                return;

            if (body == null)
                InitializeStyles();

            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1050f, Screen.height / 625f), 0.1f, 3f);
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (water != Water.None)
            {
                DrawWater(width, height);
                GUI.matrix = previous;
                return;
            }
            if (run.Stage == Stage.Title)
            {
                title.fontSize = Mathf.RoundToInt(Mathf.Min(width * 0.092f, height * 0.115f, 78));
                var banner = new Rect(0, height * 0.105f, width, title.fontSize * 1.4f);
                title.normal.textColor = Cream;
                GUI.Label(banner, "Terra’nın Kaderi", title);
                banner.y -= 3;
                title.normal.textColor = Ink;
                GUI.Label(banner, "Terra’nın Kaderi", title);
                float span = Mathf.Min(860, width - 40);
                var card = new Rect((width - span) / 2, height - 155, span, 145);
                Box(card, Panel, 22);
                GUI.Label(new Rect(card.x + 20, card.y + 6, span - 40, 49), eventData.intro, centered);
                GUI.Label(new Rect(card.x + 8, card.y + 53, span - 16, 30),
                    "Tüm bölgeler için Oyuna Başla. Keşif için doğrudan körfezi veya bataklığı seç.", centered);
                DrawButton(new Rect(width / 2 - 137, height - 65, 274, 45), "Oyuna Başla  [Enter]", StartRegion);
                DrawButton(new Rect(width / 2 - 413, height - 65, 264, 45), "Neriva Körfezi  [N]",
                    () => EnterWater(Water.Neriva), false);
                DrawButton(new Rect(width / 2 + 149, height - 65, 264, 45), "Morna Bataklığı  [M]",
                    () => EnterWater(Water.Morna), false);
            }
            else
            {
                if (run.Stage != Stage.Complete) DrawHud(width);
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
                        DrawControls(width, height);
                        break;
                    case Stage.Transition:
                        Caption(width, height, TransitionCaption());
                        break;
                    default:
                        DrawPanel(width, height);
                        break;
                }
            }
            GUI.matrix = previous;
        }

        private string TransitionCaption()
        {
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
            title = new GUIStyle(centered) { wordWrap = false };
            button = new GUIStyle(centered)
            {
                normal = { textColor = Ink }, padding = new RectOffset(13, 13, 6, 6)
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
            if (width >= 745)
            {
                var location = new Rect(16, 14, 197, 42);
                Box(location, Panel, 21);
                GUI.Label(location, eventData.region, centered);
            }
            var life = new Rect(width - 120, 14, 104, 42);
            Box(life, Panel, 21);
            GUI.Label(life, $"Can  {run.Lives}", centered);
            Population p = run.Population;
            float step = Mathf.Min(143, (width - 136) / 3);
            DrawCount(new Rect(width - 120 - 3 * step, 14, step - 8, 42), 0, $"Ot  {p.grass}");
            DrawCount(new Rect(width - 120 - 2 * step, 14, step - 8, 42), 1, $"Tavşan  {p.rabbits}");
            DrawCount(new Rect(width - 120 - step, 14, step - 8, 42), 2, $"Tilki  {p.foxes}");
            if (!run.Simulating) return;
            bool lostRabbit = Time.unscaledTime < hungerNoticeEnds;
            if (!lostRabbit && p.grass > 0) return;
            string message = lostRabbit ? "Bir tavşan açlıktan öldü." : "Otlar tükendi. Tavşanlar aç.";
            float w = Mathf.Min(width - 24, centered.CalcSize(new GUIContent(message)).x + 44);
            var notice = new Rect((width - w) / 2, width > 1000 || run.Stage == Stage.Transition ? 66 : 116, w, 42);
            Box(notice, Panel, 21);
            GUI.Label(notice, message, centered);
        }

        private void DrawControls(float width, float height)
        {
            string hint = meadow.WithinReach ? "Gözlemle  [E]" : "Işığa yürü  [WASD / tıkla]";
            DrawButton(new Rect(width / 2 - 157, height - 67, 314, 48), hint, () => walkToLight = true);
            if (width > 1000)
                DrawButton(new Rect(width - 283, height - 67, 265, 48), "Bölgeyi Yeniden Başlat  [R]", StartRegion, false);
            else
                DrawButton(new Rect(width - 180, 65, 164, 43), "Yeniden Başlat", StartRegion, false);
        }

        private void Caption(float width, float height, string text)
        {
            float size = Mathf.Min(width - 24, centered.CalcSize(new GUIContent(text)).x + 54);
            var rect = new Rect((width - size) / 2, height - 67, size, 48);
            Box(rect, Panel, 22);
            GUI.Label(rect, text, centered);
        }

        private void DrawPanel(float width, float height)
        {
            float panelWidth = Mathf.Min(1060, width - 26);
            float panelHeight = Mathf.Min(height - 86, panelWidth < 760 ? height * 0.72f : 326);
            bool showMeadow = run.Stage != Stage.Observe && panelWidth >= 760;
            if (showMeadow)
                panelHeight = Mathf.Min(panelHeight, height * 0.5f);
            var rect = new Rect((width - panelWidth) / 2, showMeadow ? 65 : height - panelHeight - 13,
                                panelWidth, panelHeight);
            Box(rect, Panel, 18);
            bool wide = panelWidth >= 760;
            float contentWidth = panelWidth - 62;
            float textWidth = wide ? contentWidth * 0.56f : contentWidth;
            float choiceWidth = wide ? contentWidth - textWidth - 26 : contentWidth;
            string label = PanelTitle();
            string description = Description();
            float titleHeight = heading.CalcHeight(new GUIContent(label), textWidth);
            float textHeight = body.CalcHeight(new GUIContent(description), textWidth);
            float textBottom = titleHeight + 10 + textHeight;
            float choiceY = wide ? 0 : textBottom + 15;
            float buttonsHeight = ButtonsHeight(choiceWidth);
            float viewHeight = Mathf.Max(textBottom, choiceY + buttonsHeight);
            var viewport = new Rect(rect.x + 20, rect.y + 15, panelWidth - 40, panelHeight - 30);
            scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, contentWidth, viewHeight));
            GUI.Label(new Rect(0, 0, textWidth, titleHeight), label, heading);
            GUI.Label(new Rect(0, titleHeight + 10, textWidth, textHeight), description, body);
            float x = wide ? textWidth + 26 : 0;
            if (wide)
                choiceY = Mathf.Max(0, (viewport.height - buttonsHeight) / 2);
            DrawActions(x, choiceY, choiceWidth);
            GUI.EndScrollView();
        }

        private string PanelTitle() => run.Stage switch
        {
            Stage.Observe => eventData.title,
            Stage.Lost => "Canların bitti",
            _ => run.Choice.correct ? "Çayır toparlanıyor" : "Çayırın dengesi bozuldu"
        };

        private string Description()
        {
            if (run.Stage == Stage.Observe)
                return eventData.dialogue + "\n\n" + eventData.situation +
                    "\n\nOt  ->  Tavşan  ->  Tilki\nOklar besinden onu tüketen canlıya gider.\nSeçmek için A, B, C tuşlarını ya da fareyi kullan.";

            Population count = run.Population;
            string stats = $"Önce / sonra    Ot {observed.grass} / {count.grass}     Tavşan {observed.rabbits} / {count.rabbits}     Tilki {observed.foxes} / {count.foxes}";
            string result = run.Choice.result;
            if (run.FoxStarvationDeaths > 0)
                result += run.FoxStarvationDeaths == 1
                    ? " Uzun süre tavşan yakalayamayan bir tilki açlıktan öldü."
                    : $" Uzun süre av bulamayan {run.FoxStarvationDeaths} tilki açlıktan öldü.";
            if (!string.IsNullOrEmpty(run.Choice.hint)) result += "\n\n" + run.Choice.hint;
            if (!string.IsNullOrEmpty(run.Choice.reflection))
                result += "\n\n" + run.Choice.reflection;
            return result + "\n\n" + stats;
        }

        private float ChoiceHeight(string text, float width) =>
            Mathf.Max(48, button.CalcHeight(new GUIContent(text), width) + 6);

        private float ButtonsHeight(float width)
        {
            if (run.Stage != Stage.Observe)
                return run.Stage == Stage.Result ? 110 : 50;

            float total = 0;
            foreach (Intervention choice in eventData.choices)
                total += ChoiceHeight(choice.label, width) + 9;
            return total + 48;
        }

        private void DrawActions(float x, float y, float width)
        {
            if (run.Stage == Stage.Observe)
            {
                for (int i = 0; i < eventData.choices.Length; i++)
                {
                    int choice = i;
                    string label = eventData.choices[i].label;
                    float height = ChoiceHeight(label, width);
                    DrawButton(new Rect(x, y, width, height), label, () => Select(choice), false);
                    y += height + 9;
                }
                DrawButton(new Rect(x, y, width, 48), "İpucu ve kısa video  [H]", OpenLesson);
                return;
            }
            if (run.Stage == Stage.Result)
            {
                var primary = new Rect(x, y, width, 50);
                if (run.Choice.correct)
                    DrawButton(primary, "Neriva Körfezi’ne geç  [Enter]", () => EnterWater(Water.Neriva));
                else
                    DrawButton(primary, "Tekrar Dene  [Enter]", Retry);
                y += 60;
            }
            DrawButton(new Rect(x, y, width, 50), "Bölgeyi Yeniden Başlat  [R]", StartRegion, run.Stage != Stage.Result);
        }

        private void DrawButton(Rect rect, string label, Action action, bool primary = true)
        {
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