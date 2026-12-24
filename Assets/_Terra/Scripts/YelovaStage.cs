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
        private float stride;
        private YelovaWildlife wildlife;
        private MeadowRiver river;
        private Vector3[] grassSites;

        public bool WithinReach => Mathf.Abs(ada.transform.position.x - lookout.position.x) < 1.05f;

        private void Awake()
        {
            spawn = ada.transform.position;
            beaconOrigin = beacon.localPosition;
            grassSites = new Vector3[grass.childCount];
            for (int i = 0; i < grassSites.Length; ++i) grassSites[i] = grass.GetChild(i).localPosition;
            wildlife = new YelovaWildlife(rabbits, foxes, grass);
        }

        private void OnDestroy()
        {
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
            Move(Vector2.zero);
        }

        public void Move(Vector2 input)
        {
            Vector3 previous = ada.transform.position;
            Vector2 delta = input.normalized * (3.65f * Time.deltaTime);
            Vector3 next = previous;
            float rightLimit = river != null && river.Active ? MeadowRiver.PlayerLimit : WalkLimit;
            next.x = Mathf.Clamp(next.x + delta.x, -WalkLimit, rightLimit);
            next.y = Mathf.Clamp(next.y + delta.y * 0.34f, spawn.y - 0.19f, spawn.y + 0.19f);
            ada.transform.position = next;

            if (input.x != 0f)
                ada.flipX = input.x < 0f;

            if (previous == next || walk.Length == 0)
            {
                stride = 0;
                ada.sprite = idle;
                return;
            }

            stride = (stride + Vector3.Distance(previous, next) * 3.3f) % walk.Length;
            ada.sprite = walk[(int)stride];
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
            wildlife.Tick(dt, run);
        }

        private void LateUpdate()
        {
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
