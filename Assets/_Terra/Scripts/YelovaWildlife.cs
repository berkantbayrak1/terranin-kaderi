using UnityEngine;

namespace Terra
{
    // All animals of one species share the same animation frames.
    internal sealed class YelovaWildlife : System.IDisposable
    {
        private readonly Sprite[] hops;
        private readonly Sprite[] steps;
        private readonly Sprite[] bites;
        private readonly Sprite[] feeding;
        private readonly Rabbit[] rabbits;
        private readonly Patch[] patches;
        private readonly Fox[] foxes;
        private int nextRegrowth;

        public YelovaWildlife(Transform rabbitGroup, Transform foxGroup, Transform grass)
        {
            hops = Frames("Yelova/TavsanSicrama", 1902, 827, 400,
                new[] { 340, 962, 1574, 342, 965, 1578 },
                new[] { 389, 388, 393, 740, 786, 781 });
            steps = Frames("Yelova/TilkiYuruyus", 2098, 749, 313,
                new[] { 249, 774, 1298, 1822, 249, 774, 1298, 1822 },
                new[] { 326, 327, 331, 331, 703, 703, 708, 704 });
            bites = Frames("Yelova/TavsanOtlanma", 1511, 1041, 514,
                new[] { 343, 1041, 339, 1040 }, new[] { 462, 462, 960, 960 });
            feeding = Frames("Yelova/TilkiBeslenme", 1635, 962, 413,
                new[] { 384, 1168, 384, 1168 }, new[] { 404, 404, 879, 879 });
            patches = new Patch[grass.childCount];
            for (int i = 0; i < patches.Length; ++i)
                patches[i] = new Patch(grass.GetChild(i));
            rabbits = new Rabbit[rabbitGroup.childCount];
            for (int i = 0; i < rabbits.Length; ++i)
                rabbits[i] = new Rabbit(rabbitGroup.GetChild(i));
            foxes = new Fox[foxGroup.childCount];
            for (int i = 0; i < foxes.Length; ++i)
                foxes[i] = new Fox(foxGroup.GetChild(i));
        }

        // Foot anchors are measured from the top left of the original two-row sheets.
        // Relative coordinates also work when Unity downsamples the texture.
        private static Sprite[] Frames(string path, float width, float height, float ppu,
            int[] footX, int[] footY)
        {
            Texture2D sheet = Resources.Load<Texture2D>(path);
            if (!sheet)
            {
                Debug.LogError($"Hayvan animasyonu bulunamadı: {path}");
                return System.Array.Empty<Sprite>();
            }
            var frames = new Sprite[footX.Length];
            int columns = frames.Length / 2;
            float w = (float)sheet.width / columns;
            float h = sheet.height / 2f;
            for (int i = 0; i < frames.Length; ++i)
            {
                int col = i % columns, row = i / columns;
                var cell = new Rect(col * w, (1 - row) * h, w, h);
                var pivot = new Vector2(footX[i] * columns / width - col,
                    1 + row - footY[i] * 2 / height);
                frames[i] = Sprite.Create(sheet, cell, pivot, ppu * sheet.width / width,
                    0, SpriteMeshType.FullRect);
                frames[i].name = sheet.name + "_" + (i + 1);
            }
            return frames;
        }


        public void Dispose()
        {
            foreach (Sprite frame in hops) Object.Destroy(frame);
            foreach (Sprite frame in steps) Object.Destroy(frame);
            foreach (Sprite frame in bites) Object.Destroy(frame);
            foreach (Sprite frame in feeding) Object.Destroy(frame);
        }

        public void Reset(bool riverside)
        {
            nextRegrowth = 0;
            foreach (Rabbit rabbit in rabbits) rabbit.SetRange(riverside, .51f);
            foreach (Fox fox in foxes) fox.SetRange(riverside, .89f);
            foreach (Rabbit rabbit in rabbits) rabbit.SetPresent(false);
            foreach (Fox fox in foxes) fox.SetPresent(false);
            foreach (Patch patch in patches) patch.Reset();
        }

        public void ShowAnimals(Population population)
        {
            ShowCount(rabbits, population.rabbits);
            ShowCount(foxes, population.foxes);
        }

        // Keep survivors in their own slots, including their individual meal timers.
        private static void ShowCount(Animal[] animals, int count)
        {
            int active = 0;
            foreach (Animal animal in animals)
                if (animal.Visible) active++;
            for (int i = animals.Length - 1; active > count && i >= 0; --i)
            {
                if (!animals[i].Visible) continue;
                animals[i].SetPresent(false);
                --active;
            }
            foreach (Animal animal in animals)
            {
                if (active >= count) break;
                if (animal.Visible) continue;
                animal.SetPresent(true);
                ++active;
            }
        }

        public void SyncVisibility()
        {
            foreach (Rabbit rabbit in rabbits)
                if (rabbit.Visible) rabbit.StopEating();
            foreach (Fox fox in foxes)
                if (!fox.Visible) fox.Reset();
                else if (fox.Target != null && !fox.Target.Visible) fox.Rest();
            foreach (Patch patch in patches) patch.Reset();
        }

        public void Tick(float dt, RegionRun run, float fps, float intensity)
        {
            if (dt <= 0) return;
            if (run.TryRegrow(dt))
            {
                // One patch at a time, rotating through the depleted parts of the meadow.
                for (int i = 0; i < patches.Length; ++i)
                {
                    Patch patch = patches[nextRegrowth];
                    nextRegrowth = (nextRegrowth + 1) % patches.Length;
                    if (!patch.Depleted) continue;
                    patch.Regrow();
                    break;
                }
            }
            if (run.TryStarveRabbit(dt))
                ShowCount(rabbits, run.Population.rabbits);
            foreach (Patch patch in patches)
                if (!patch.Depleted) patch.Grow(dt);
            foreach (Fox fox in foxes)
                if (fox.Visible) { fox.Sample(dt,fps,intensity); fox.Tick(this, dt, run); }
            foreach (Rabbit rabbit in rabbits)
                if (rabbit.Visible) { rabbit.Sample(dt,fps,intensity); rabbit.Tick(this, dt, run); }
        }

        private void Consume(Patch food, RegionRun run)
        {
            int before = run.Population.rabbits;
            if (food.Depleted || !run.TryGraze(rabbits.Length)) return;
            food.Deplete();
            if (run.Population.rabbits > before)
                ShowCount(rabbits, run.Population.rabbits);
        }

        private sealed class Patch
        {
            private readonly Transform tuft;
            private readonly Vector3 fullSize;
            private float growth;
            public Rabbit Visitor;
            public bool Depleted { get; private set; }
            public Vector3 Ground => tuft.localPosition;
            public bool Available => Visitor == null && growth >= 0.95f && tuft.gameObject.activeInHierarchy;

            public Patch(Transform tuft)
            {
                this.tuft = tuft;
                fullSize = tuft.localScale;
                growth = 1;
            }

            public void Reset()
            {
                Depleted = false;
                Visitor = null;
                growth = 1;
                tuft.localScale = fullSize;
            }

            public void Bite() => growth = Mathf.Max(0.24f, growth - 0.34f);

            public void Deplete()
            {
                Depleted = true;
                Visitor = null;
                tuft.gameObject.SetActive(false);
            }

            public void Regrow()
            {
                Depleted = false;
                growth = 1;
                tuft.localScale = fullSize;
                tuft.gameObject.SetActive(true);
            }

            public void Grow(float dt)
            {
                if (growth >= 1 && tuft.localScale.y == fullSize.y) return;
                if (Visitor == null) growth = Mathf.MoveTowards(growth, 1, dt / 9f);
                Vector3 scale = fullSize;
                scale.y = Mathf.MoveTowards(tuft.localScale.y, fullSize.y * growth, dt * 2.5f);
                tuft.localScale = scale;
            }
        }

        private const float Limit = 8.15f;

        private abstract class Animal
        {
            protected readonly Transform body;
            protected readonly SpriteRenderer view;
            protected readonly Sprite idle;
            private readonly Vector3 origin;
            private readonly Vector3 restScale;
            private double phase;
            private float strength;
            protected int pose;
            private bool sample;

            public void Sample(float dt,float fps,float intensity)
            {
                phase += (double)dt * fps;
                sample = phase >= 1;
                if (!sample) return;
                pose = (pose + (int)phase) % 240;
                phase %= 1;
                strength = intensity;
                Spring(.026f * Mathf.Sin(pose * Mathf.PI / 4));
            }

            private void Spring(float amount)
            {
                float k = amount * strength;
                body.localScale = Vector3.Scale(restScale,new Vector3(1-k*.46f,1+k,1));
            }
            protected Vector3 home;
            protected float minX = -Limit, maxX = Limit;
            private readonly bool facingLeft;
            protected float wait;
            public float X => body.localPosition.x;
            public float Size { get; }
            public bool Distant => home.y > -1.2f;
            public bool Visible => body.gameObject.activeInHierarchy;

            protected Animal(Transform body)
            {
                this.body = body;
                view = body.GetComponent<SpriteRenderer>();
                idle = view.sprite;
                facingLeft = view.flipX;
                origin = home = body.localPosition;
                restScale = body.localScale;
                Size = restScale.x;
            }

            public void SetRange(bool riverside, float margin)
            {
                home = origin;
                minX = -Limit;
                maxX = Limit;
                if (!riverside) return;
                // Leave room for the narrower winding stretch on the far hillside.
                bool hill = Distant && home.y < -.15f;
                if (home.x < (hill ? 2 : 4.35f))
                    maxX = (hill ? -.06f : MeadowRiver.LeftBank) - margin*Size;
                else
                    minX = (hill ? 4.22f : MeadowRiver.RightBank) + margin*Size;
                home.x = Mathf.Clamp(home.x, minX, maxX);
            }

            protected float Room(float direction) => direction < 0 ? X - minX : maxX - X;

            public virtual void Reset()
            {
                body.localPosition = home;
                body.localScale = restScale;
                phase = Mathf.Repeat(Mathf.Abs(home.x)*7,1);
                view.flipX = facingLeft;
                view.sprite = idle;
            }

            public void SetPresent(bool present)
            {
                Reset();
                body.gameObject.SetActive(present);
            }

            protected void Frame(Sprite[] sequence, int index, float bounce = 0)
            {
                if (!sample && view.sprite != idle) return;
                Spring(bounce);
                Sprite sprite = sequence.Length > 0 ? sequence[index] : idle;
                if (view.sprite != sprite) view.sprite = sprite;
            }
        }

        private sealed class Fox : Animal
        {
            public Rabbit Target { get; private set; }
            private float huntTimer, goal, mealTime, timeWithoutFood;
            private bool mealAfterRestoration;
            private const float MealDuration = 1.5f;
            private static readonly int[] MealFrames = { 0, 1, 2, 1, 2, 1, 2, 0, 3, 3 };

            public Fox(Transform body) : base(body) => Reset();

            public override void Reset()
            {
                base.Reset();
                Target = null;
                wait = Random.Range(0.15f, 0.65f);
                huntTimer = wait;
                goal = home.x;
                mealTime = timeWithoutFood = 0;
                mealAfterRestoration = false;
            }

            public void Rest()
            {
                Target = null;
                goal = X;
                wait = Random.Range(0.65f, 1.4f);
                huntTimer = Random.Range(3.5f, 5.5f);
                view.sprite = idle;
            }

            private void Hunt(YelovaWildlife meadow)
            {
                float nearest = float.PositiveInfinity;
                foreach (Rabbit rabbit in meadow.rabbits)
                {
                    if (!rabbit.Visible || rabbit.Distant != Distant) continue;
                    float gap = Mathf.Abs(rabbit.X - X);
                    if (gap >= 5.4f * Size) continue;
                    // Prefer a chase with room to run over one ending immediately at the edge.
                    float room = Limit - Mathf.Sign(rabbit.X - X) * rabbit.X;
                    float score = gap + Mathf.Max(0, 2.8f * rabbit.Size - room) * 1.6f;
                    if (score >= nearest) continue;
                    bool claimed = false;
                    foreach (Fox other in meadow.foxes)
                        if (other != this && other.Target == rabbit) claimed = true;
                    if (claimed) continue;
                    Target = rabbit;
                    nearest = score;
                }
                huntTimer = Target == null ? 0.45f : Random.Range(1.9f, 3f);
            }

            public void Tick(YelovaWildlife meadow, float dt, RegionRun run)
            {
                if (mealTime > 0)
                {
                    mealTime = Mathf.Max(0, mealTime - dt);
                    if (mealTime == 0)
                    {
                        timeWithoutFood = 0;
                        view.sprite = idle;
                        if (mealAfterRestoration && run.FinishFoxMeal(meadow.foxes.Length))
                            ShowCount(meadow.foxes, run.Population.foxes);
                        mealAfterRestoration = false;
                    }
                    else
                    {
                        int index = (int)((1 - mealTime / MealDuration) * MealFrames.Length);
                        Frame(meadow.feeding, MealFrames[Mathf.Min(index, MealFrames.Length - 1)]);
                    }
                    return;
                }
                timeWithoutFood += run.FoxHungerDelta(dt);
                if (run.TryStarveFox(timeWithoutFood))
                {
                    SetPresent(false);
                    return;
                }
                huntTimer -= dt;
                wait -= dt;
                if (Target == null && run.CanHunt && huntTimer <= 0) Hunt(meadow);
                if (Target != null)
                {
                    goal = Target.X;
                    float distance = Mathf.Abs(goal - X);
                    if (!run.CanHunt || !Target.Visible || huntTimer <= 0 || distance > 6 * Size)
                    {
                        Rest();
                        return;
                    }
                }
                else
                {
                    if (wait > 0) return;
                    if (Mathf.Abs(goal - X) < 0.01f)
                    {
                        float direction = X > home.x ? -1 : 1;
                        if (Mathf.Abs(X - home.x) < 1.5f && Random.value < 0.5f) direction *= -1;
                        goal = Mathf.Clamp(X + direction * Size * Random.Range(1.6f, 3.5f), minX, maxX);
                    }
                }
                view.flipX = goal < X;
                float speed = (Target == null ? 1.12f : 3.8f) * Size;
                float next = Mathf.MoveTowards(X, goal, dt * speed);
                body.localPosition = new Vector3(next, home.y, home.z);
                if (Target != null && Mathf.Abs(goal - next) <= 0.62f * Size &&
                    Target.InReach(home.y, Size) && Target.TryConsume(run))
                {
                    Rest();
                    mealTime = MealDuration;
                    mealAfterRestoration = run.RestoringFoxes;
                    huntTimer = Random.Range(6f, 9f);
                    Frame(meadow.feeding, 0);
                    return;
                }
                Frame(meadow.steps, Target == null ? pose%8 : pose%4*2,
                    ((pose&1)==0 ? 1 : -1) * (Target == null ? .04f : .095f));
                if (Target == null && next == goal)
                {
                    wait = Random.Range(0.6f, 1.6f);
                    view.sprite = idle;
                }
            }
        }

        private sealed class Rabbit : Animal
        {
            public bool Caught { get; private set; }
            private readonly Transform shadow;
            private readonly Vector3 shadowOrigin, shadowSize;
            private Vector3 start, landing;
            private float airTime, elapsed, height, pushOff;
            private Patch food;
            private float appetite, chewTime;
            private int bitesTaken;
            private const float ChewCycle = 0.75f;

            public Rabbit(Transform body) : base(body)
            {
                shadow = body.Find("Gölge");
                if (shadow)
                {
                    shadowOrigin = shadow.localPosition;
                    shadowSize = shadow.localScale;
                }
                Reset();
            }

            public override void Reset()
            {
                Caught = false;
                StopEating();
                base.Reset();
                landing = home;
                airTime = 0;
                wait = Random.Range(0.1f, 1.6f);
                appetite = Distant ? Random.Range(1f, 6f) : Random.Range(0.1f, 1.25f);
                Move(home, 0);
            }

            public bool InReach(float foxY, float foxSize)
            {
                float offset = body.localPosition.y - foxY;
                return offset >= -0.55f * foxSize && offset <= 0.7f * foxSize;
            }

            public bool TryConsume(RegionRun run)
            {
                if (Caught || !Visible || !run.TryCatchRabbit()) return false;
                StopEating();
                Caught = true;
                body.gameObject.SetActive(false);
                return true;
            }

            public void StopEating()
            {
                if (food != null) food.Visitor = null;
                food = null;
                if (chewTime > 0) view.sprite = idle;
                chewTime = 0;
                bitesTaken = 0;
            }

            private Fox Threat(Fox[] foxes)
            {
                Fox closest = null;
                float best = float.PositiveInfinity;
                foreach (Fox fox in foxes)
                {
                    if (!fox.Visible || fox.Distant != Distant || fox.X < minX || fox.X > maxX) continue;
                    float distance = Mathf.Abs(fox.X - X);
                    float alert = fox.Target == this ? 3.25f : 1.45f;
                    if (distance > alert * fox.Size || distance >= best) continue;
                    closest = fox;
                    best = distance;
                }
                return closest;
            }

            private bool Clear(Vector3 spot, Rabbit[] rabbits)
            {
                foreach (Rabbit other in rabbits)
                {
                    if (other == this || !other.Visible || Distant != other.Distant ||
                        Mathf.Abs(spot.y - other.landing.y) > 0.36f) continue;
                    if (Mathf.Abs(spot.x - other.landing.x) < 0.46f * (Size + other.Size))
                        return false;
                }
                return true;
            }

            private void Flee(Fox fox, Rabbit[] rabbits)
            {
                StopEating();
                appetite = Mathf.Max(appetite, 1.25f);
                float direction = X >= fox.X ? 1 : -1;
                float room = Room(direction);
                // At a boundary leap back over a close pursuer instead of
                // repeatedly trying to jump out of the meadow.
                bool dodge = room < Size * 0.85f;
                if (dodge && Mathf.Abs(fox.X - X) > 1.4f * Size)
                {
                    view.flipX = fox.X < X;
                    return;
                }
                if (dodge) direction *= -1;
                float distance = Size * (dodge ? 3.15f : Random.Range(1.95f, 2.6f));
                Vector3 spot = home;
                spot.x = Mathf.Clamp(X + direction * distance, minX, maxX);
                if (!Clear(spot, rabbits) && !dodge)
                    spot.x = Mathf.Clamp(X + direction * distance * 0.73f, minX, maxX);
                Jump(spot, true, dodge);
            }

            private void SeekGrass(YelovaWildlife meadow)
            {
                // The distant hillside is painted grass. Only the footpath has
                // individual tufts, each with space for one grazing rabbit.
                if (Distant)
                {
                    chewTime = 0.001f;
                    return;
                }

                float nearest = float.PositiveInfinity;
                Vector3 spot = landing;
                foreach (Patch patch in meadow.patches)
                {
                    // A tuft at the meadow boundary can be within a mouth's reach even
                    // though the rabbit's centre has to stay inside the walking range.
                    float mouthReach=Mathf.Max(.401f,.52f*Size);
                    if (!patch.Available || patch.Ground.x < minX-mouthReach || patch.Ground.x > maxX+mouthReach) continue;
                    Vector3 goal = patch.Ground;
                    float side = X < goal.x ? -1 : 1;
                    goal.x = Mathf.Clamp(goal.x + side * 0.52f * Size, minX, maxX);
                    goal.y = Mathf.Clamp(goal.y, -1.93f, -1.4f);
                    float distance = Vector3.Distance(goal, landing);
                    if (distance >= nearest || !Clear(goal, meadow.rabbits))
                        continue;
                    nearest = distance;
                    food = patch;
                    spot = goal;
                }
                if (food == null) return;
                // Approach distant food in short hops, without reserving it across the meadow.
                float reach = 2.5f * Size;
                if (nearest > reach)
                {
                    food = null;
                    Vector3 step = Vector3.MoveTowards(landing, spot, reach);
                    if (Clear(step, meadow.rabbits))
                    {
                        Jump(step, false, false);
                        wait = 0.2f;
                    }
                    return;
                }
                food.Visitor = this;
                if (nearest > 0.12f) Jump(spot, false, false);
            }

            private void Graze(YelovaWildlife meadow, float dt, RegionRun run)
            {
                if (food != null) view.flipX = food.Ground.x < X;
                chewTime += dt;
                if (chewTime >= (bitesTaken + 0.48f) * ChewCycle && bitesTaken < 3)
                {
                    if (run.Simulating) food?.Bite();
                    ++bitesTaken;
                }
                if (chewTime >= ChewCycle * 3)
                {
                    // Only a completed meal on an actual tuft consumes a resource.
                    if (food != null && bitesTaken == 3)
                        meadow.Consume(food, run);
                    StopEating();
                    appetite = Random.Range(3f, 6f);
                    wait = Random.Range(0.2f, 0.65f);
                    return;
                }
                Frame(meadow.bites, (int)(chewTime * 4 / ChewCycle) % 4);
            }

            private void Wander(Rabbit[] rabbits)
            {
                float direction = Random.value < 0.5f ? 1 : -1;
                if (Mathf.Abs(X - home.x) > 1.8f * Size)
                    direction = Mathf.Sign(home.x - X);
                for (int i = 0; i < 4; ++i, direction *= -1)
                {
                    Vector3 spot = home;
                    spot.x = X + direction * Size * Random.Range(0.8f, 1.85f);
                    if (spot.x < minX || spot.x > maxX || !Clear(spot, rabbits)) continue;
                    Jump(spot, false, false);
                    return;
                }
                wait = Random.Range(0.25f, 0.6f);
            }

            public void Tick(YelovaWildlife meadow, float dt, RegionRun run)
            {
                appetite -= dt;
                bool hasGrass = !run.Simulating || run.Population.grass > 0;
                if (!hasGrass && chewTime > 0) StopEating();
                if (airTime > 0)
                {
                    AdvanceJump(meadow.hops, dt);
                    return;
                }

                Fox danger = Threat(meadow.foxes);
                if (danger != null)
                {
                    Flee(danger, meadow.rabbits);
                    return;
                }

                if (food == null && chewTime == 0)
                {
                    wait -= dt;
                    if (wait > 0) return;
                    if (hasGrass && appetite <= 0) SeekGrass(meadow);
                    if (airTime > 0) return;
                    if (food == null && chewTime == 0)
                    {
                        Wander(meadow.rabbits);
                        return;
                    }
                }
                Graze(meadow, dt, run);
            }

            private void Jump(Vector3 spot, bool fleeing, bool dodge)
            {
                start = body.localPosition;
                landing = spot;
                elapsed = 0;
                view.flipX = landing.x < start.x;
                pushOff = fleeing ? 0.035f : 0.1f;
                height = Size * (dodge ? 1.7f : Random.Range(0.42f, 0.7f));
                airTime = Mathf.Sqrt(8f * height / ((fleeing ? 27f : 18f) * Size));
                wait = fleeing ? 0.12f : Random.Range(0.9f, 2.4f);
            }

            private void AdvanceJump(Sprite[] hops, float dt)
            {
                elapsed += dt;
                if (elapsed >= airTime + pushOff * 2)
                {
                    Move(landing, 0);
                    airTime = 0;
                    view.sprite = idle;
                    return;
                }
                float t = Mathf.Clamp01((elapsed - pushOff) / airTime);
                Move(Vector3.Lerp(start, landing, t), 4 * height * t * (1 - t));
                int frame = t <= 0 ? 0 : t < 0.16f ? 1 : t < 0.4f ? 2 :
                    t < 0.74f ? 3 : t < 1 ? 4 : 5;
                Frame(hops, frame, frame == 0 || frame == 5 ? -.17f : frame == 3 ? -.06f : .13f);
            }

            private void Move(Vector3 ground, float lift)
            {
                body.localPosition = ground + Vector3.up * lift;
                if (!shadow) return;
                shadow.localPosition = shadowOrigin - Vector3.up * (lift / body.localScale.y);
                shadow.localScale = shadowSize * (1 - Mathf.Min(0.6f, lift / Size * 0.45f));
            }
        }
    }
}
