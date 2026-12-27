using UnityEngine;

namespace Terra
{
    public sealed class YelovaStage : MonoBehaviour
    {
        public Camera sceneCamera;
        public SpriteRenderer ada;
        public Sprite idle;
        public Sprite[] walk;
        public Transform lookout;
        public Transform beacon;
        public Transform grass;
        public Transform rabbits;
        public Transform foxes;
        public Sprite[] grassStages;

        private const float WalkLimit = 8.15f;
        private Vector3 spawn;
        private Vector3 beaconOrigin;
        [Header("Retro animasyon")]
        [InspectorName("Animation FPS"), SerializeField, Range(1,24)] private float animationFPS = 6;
        [SerializeField, Range(0,2)] private float exaggeration = 1;
        [SerializeField, Range(4.5f,9f)] private float runSpeed = 6.2f;
        public float AnimationFPS => Mathf.Clamp(animationFPS,1,24);
        public float Exaggeration => Mathf.Clamp(exaggeration,0,2);
        public MotionState CurrentMotion => motion.State;

        private readonly RetroMotion motion = new();
        private Sprite[] sprint;
        private float moved;
        private Vector3 neutralScale, transitionScale;
        private Quaternion transitionTilt;
        private static readonly int[] WalkCycle = { 0, 2, 4, 6 };
        private YelovaWildlife wildlife;
        private MeadowRiver river;
        private Vector3[] grassSites;

        public bool WithinReach => Mathf.Abs(ada.transform.position.x - lookout.position.x) < 1.05f;

        private void Awake()
        {
            spawn = ada.transform.position;
            neutralScale = ada.transform.localScale;
            sprint = RetroMotion.SprintFrames();
            beaconOrigin = beacon.localPosition;
            grassSites = new Vector3[grass.childCount];
            for (int i = 0; i < grassSites.Length; ++i) grassSites[i] = grass.GetChild(i).localPosition;
            wildlife = new YelovaWildlife(rabbits, foxes, grass);
        }

        private void OnDestroy()
        {
            if (sprint != null) foreach (Sprite frame in sprint) Destroy(frame);
            river?.Dispose();
            wildlife?.Dispose();
        }

        public void ResetPlayer(bool riverside = false)
        {
            if (riverside && river == null) river = new MeadowRiver(grass.parent);
            river?.SetActive(riverside);
            for (int i=0; i<grassSites.Length; ++i)
            {
                Vector3 site = grassSites[i];
                if (riverside)
                {
                    // Distribute the original number of grazeable tufts over the two banks.
                    const float edge = MeadowRiver.LeftBank - .36f;
                    const float gap = MeadowRiver.RightBank + .36f - edge;
                    site.x = Mathf.Lerp(-8.55f,8.55f-gap,Mathf.InverseLerp(-8.55f,8.55f,site.x));
                    if (site.x > edge) site.x += gap;
                    site.y = site.y < -1.8f ? -1.92f : -1.48f;
                }
                grass.GetChild(i).localPosition = site;
            }
            wildlife.Reset(riverside);
            ada.transform.position = spawn;
            ada.flipX = false;
            motion.Reset();
            moved = 0;
            Pose(0);
        }

        public void Move(Vector2 input, bool running = false)
        {
            Vector3 previous = ada.transform.position;
            Vector2 delta = input.normalized * ((running ? runSpeed : 3.65f) * Time.deltaTime);
            Vector3 next = previous;
            float rightLimit = river != null && river.Active ? MeadowRiver.PlayerLimit : WalkLimit;
            next.x = Mathf.Clamp(next.x + delta.x, -WalkLimit, rightLimit);
            next.y = Mathf.Clamp(next.y + delta.y * 0.34f, spawn.y - 0.19f, spawn.y + 0.19f);
            ada.transform.position = next;

            if (input.x != 0f)
                ada.flipX = input.x < 0f;

            moved = Vector3.Distance(previous,next);
        }

        private void Pose(float dt)
        {
            MotionState before = motion.State;
            motion.Step(dt,dt > 0 ? moved/dt : 0,MotionState.Walk,AnimationFPS);
            moved = 0;
            if (before != motion.State)
            {
                transitionScale = ada.transform.localScale;
                transitionTilt = ada.transform.localRotation;
            }
            int f = motion.Frame % 4;
            bool contact = (f & 1) != 0;
            float spring, angle;
            if (motion.State == MotionState.Run && sprint.Length == 4)
            {
                ada.sprite = sprint[f];
                spring = contact ? -.055f : .048f;
                angle = contact ? -4f : 1.5f;
            }
            else if (motion.State != MotionState.Idle && walk.Length > 0)
            {
                ada.sprite = walk[WalkCycle[f] % walk.Length];
                spring = contact ? .038f : -.03f;
                angle = contact ? -2.3f : 1.5f;
            }
            else
            {
                ada.sprite = idle;
                float breath = Mathf.Sin(motion.Frame * Mathf.PI / 6);
                spring = .018f * breath;
                angle = breath * .85f;
            }
            // Ease the first 100 ms of a state change, then hold every sampled pose.
            float weight = Exaggeration;
            var scale = Vector3.Scale(neutralScale,new Vector3(1-spring*weight*.52f,1+spring*weight,1));
            var tilt = Quaternion.Euler(0,0,angle*weight*(ada.flipX ? -1 : 1));
            float blend = Mathf.SmoothStep(0,1,motion.Blend);
            ada.transform.localScale = blend>=1 ? scale : Vector3.Lerp(transitionScale,scale,blend);
            ada.transform.localRotation = blend>=1 ? tilt : Quaternion.Slerp(transitionTilt,tilt,blend);
        }

        public void Show(Population population)
        {
            river?.UpdateLevel(population);
            int density = population.grass > 16 ? 2 : population.grass > 4 ? 1 : 0;
            for (int i = 0; i < grass.childCount; i++)
            {
                var tuft = grass.GetChild(i).GetComponent<SpriteRenderer>();
                if (Mathf.Abs(tuft.transform.position.x - lookout.position.x) < 0.95f)
                    tuft.sortingOrder = -50;
                tuft.sprite = grassStages[Mathf.Max(0, density - (i % 3 == 0 ? 1 : 0))];
                tuft.color = river != null && river.Active
                    ? Color.Lerp(new Color(1,.76f,.39f), Color.white, population.flow*.01f) : Color.white;
                tuft.gameObject.SetActive(i < population.grass);
            }
            if (wildlife == null)
            {
                SetCount(rabbits, population.rabbits);
                SetCount(foxes, population.foxes);
            }
            else
                wildlife.ShowAnimals(population);
            // The scene setup tool also calls Show outside Play mode.
            wildlife?.SyncVisibility();
        }

        private static void SetCount(Transform group, int count)
        {
            for (int i = 0; i < group.childCount; i++)
                group.GetChild(i).gameObject.SetActive(i < count);
        }

        public void TickWildlife(RegionRun run, float dt)
        {
            river?.UpdateLevel(run.Population);
            wildlife.Tick(dt, run, AnimationFPS, Exaggeration);
        }

        private void LateUpdate()
        {
            Pose(Time.deltaTime);
            float time = Time.time;
            beacon.localPosition = beaconOrigin + Vector3.up * (0.055f * Mathf.Sin(time * 2.4f));
            beacon.localRotation = Quaternion.Euler(0, 0, -time * 27f);

            // Keep the footpath in the lower third. Narrow views follow Ada along the meadow.
            float halfHeight = Mathf.Min(5f, 8.96f / sceneCamera.aspect);
            float travel = Mathf.Max(0f, 8.96f - halfHeight * sceneCamera.aspect);
            float center = Mathf.Clamp(ada.transform.position.x, -travel, travel);
            sceneCamera.orthographicSize = halfHeight;
            sceneCamera.transform.position = new Vector3(center, (halfHeight - 5f) * 0.35f, -10f);
        }
    }
}
