using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    // Free exploration and food matching are separate from the scripted story events.
    public sealed partial class TerraPrototype
    {
        private enum Water { None, Neriva, Morna }
        private enum Survey { Explore, Match, Correct, Retry, Lost }
        private enum Life { Orca, Otter, Urchin, Kelp, Frog, Dragonfly, Mosquito, Diver }

        private readonly struct Station
        {
            public readonly Vector2 point;
            public readonly Life hunter, food;
            public readonly Life[] options;
            public Station(float x, float y, Life consumer, Life prey, params Life[] choices)
            {
                point = new Vector2(x, y);
                hunter = consumer;
                food = prey;
                options = choices;
            }
        }

        private static readonly Station[] Bay =
        {
            new(490, 389, Life.Urchin, Life.Kelp, Life.Otter, Life.Kelp, Life.Orca),
            new(815, 300, Life.Otter, Life.Urchin, Life.Urchin, Life.Orca, Life.Kelp),
            new(602, 221, Life.Orca, Life.Otter, Life.Kelp, Life.Urchin, Life.Otter)
        };
        private static readonly Station[] Marsh =
        {
            new(602, 437, Life.Dragonfly, Life.Mosquito, Life.Frog, Life.Mosquito, Life.Urchin),
            new(892, 454, Life.Frog, Life.Dragonfly, Life.Dragonfly, Life.Otter, Life.Kelp)
        };
        private static readonly string[] Names =
        {
            "Orka", "Deniz samuru", "Deniz kestanesi", "Kelp", "Büyük kurbağa", "Yusufçuk", "Sivrisinek"
        };
        private Water water;
        private Survey survey;
        private Vector2 explorer, destination;
        private bool facingLeft, steering, seekStation;
        private float waterTime;
        private int station, chances, previousMask;
        private Texture2D atlas, landscape, waterSheet;
        private readonly RetroMotion waterMotion = new();

        private void Bonus()
        {
            if (!finished || run.Stage != Stage.Complete) return;
            BeginJourney(4);
        }

        private void UpdateWater(Keyboard keyboard)
        {
            Vector2 before = explorer;
            TickWater(keyboard);
            if (water == Water.None) return;
            float dt = Time.deltaTime;
            float speed = dt > 0 ? Vector2.Distance(explorer, before)/dt : 0;
            waterMotion.Step(dt,speed,AtSea ? MotionState.Swim : MotionState.Row,meadow.AnimationFPS);
        }
        private bool AtSea => water == Water.Neriva;
        private Station[] Route => AtSea ? Bay : Marsh;
        private Station Focus => Route[station];
        private Vector2 TargetPoint => FreeSurvey ? Focus.point : AtSea ? Bay[Story.number-1].point :
            Story.number==3 ? new Vector2(480,451) : Marsh[Story.number-1].point;
        private bool AtPoint => Vector2.Distance(explorer, TargetPoint) < 64;
        private static string Species(Life id) => Names[(int)id];

        private void EnterWater(Water region)
        {
            if (water == Water.None)
            {
                previousMask = meadow.sceneCamera.cullingMask;
                meadow.sceneCamera.cullingMask = 0;
            }
            water = region;
            atlas = Resources.Load<Texture2D>("Habitat/wild");
            landscape = Resources.Load<Texture2D>(AtSea ? "Habitat/neriva" : "Habitat/morna");
            wildMotion = Resources.Load<Texture2D>("WildMotion");
            waterSheet = Resources.Load<Texture2D>("AdaWater");
            waterMotion.Reset();
            chances = Mathf.Max(1, startingLives);
            station = 0;
            waterTime = 0;
            ResetHunts();
            BeginSurvey();
            if (!FreeSurvey && Story.number>1)
                explorer = AtSea ? Bay[Story.number-2].point : Marsh[Story.number-2].point;
        }

        private void BeginSurvey()
        {
            survey = Survey.Explore;
            facingLeft = steering = seekStation = false;
            explorer = station == 0 ? (AtSea ? new Vector2(310, 309) : new Vector2(353, 458))
                : Route[station - 1].point;
        }

        private void ExitWater()
        {
            water = Water.None;
            meadow.sceneCamera.cullingMask = previousMask;
            steering = seekStation = false;
        }

        private void TravelOn()
        {
            if (survey == Survey.Lost) { EnterWater(water); return; }
            if (survey == Survey.Retry) { BeginSurvey(); return; }
            if (survey != Survey.Correct) return;
            if (station + 1 < Route.Length) { station++; BeginSurvey(); return; }
            if (AtSea) { EnterWater(Water.Morna); BeginArrival(); }
            else Home();
        }

        private void MatchFood(int option)
        {
            if (survey != Survey.Match) return;
            if (Focus.options[option] == Focus.food) survey = Survey.Correct;
            else survey = --chances > 0 ? Survey.Retry : Survey.Lost;
            Effect(survey == Survey.Correct ? "Dogru_Karar" :
                survey == Survey.Lost ? "Bolge_Yok_Oldu" : "Can_Kaybi");
        }

        private void FindStation()
        {
            if (AtPoint) { InspectWater(); return; }
            destination = TargetPoint;
            seekStation = steering = true;
        }

        private void InspectWater()
        {
            steering = seekStation = false;
            scroll = Vector2.zero;
            if (FreeSurvey)
            {
                survey = Survey.Match;
                DiscoverPair(Focus.hunter,Focus.food);
            }
            else ObserveWithNarration();
        }

        private void TickWater(Keyboard k)
        {
            waterTime += Time.deltaTime;
            bool enter = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
            if (k != null && k.rKey.wasPressedThisFrame) { if (FreeSurvey) EnterWater(water); else Restart(); return; }
            if (survey == Survey.Match)
            {
                if (k == null) return;
                if (k.aKey.wasPressedThisFrame) MatchFood(0);
                else if (k.bKey.wasPressedThisFrame) MatchFood(1);
                else if (k.cKey.wasPressedThisFrame) MatchFood(2);
                return;
            }
            if (survey != Survey.Explore) { if (enter) TravelOn(); return; }
            if (enter || (k != null && k.eKey.wasPressedThisFrame)) { FindStation(); return; }
            Vector2 dir = k == null ? Vector2.zero : new Vector2(
                Axis(Held(k.dKey) || Held(k.rightArrowKey), Held(k.aKey) || Held(k.leftArrowKey)),
                Axis(Held(k.sKey) || Held(k.downArrowKey), Held(k.wKey) || Held(k.upArrowKey)));
            if (dir != Vector2.zero) steering = false;
            if (steering) dir = destination - explorer;
            if (Mathf.Abs(dir.x) > 0.01f) facingLeft = dir.x < 0;
            float step = (AtSea ? 226 : 185) * Time.deltaTime;
            explorer = steering ? Vector2.MoveTowards(explorer, destination, step) : explorer + dir.normalized * step;
            explorer.x = Mathf.Clamp(explorer.x, AtSea ? 218 : 343, 1000);
            explorer.y = Mathf.Clamp(explorer.y, AtSea ? 195 : 423, AtSea ? 429 : 517);
            if (steering && Vector2.Distance(explorer, destination) < 2)
            {
                steering = false;
                if (seekStation) InspectWater();
            }
        }
    }
}
