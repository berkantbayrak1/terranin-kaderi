using UnityEngine;

namespace Terra
{
    // The two landscape frames share the same platform edges at 66% and 83%
    // of an 18-unit field. All movement is bounded in world space.
    internal sealed class MeadowRiver : System.IDisposable
    {
        internal const float LeftBank = 2.9f, RightBank = 5.95f;
        internal const float PlayerLimit = LeftBank - .58f;
        private readonly Transform root;
        private readonly SpriteRenderer low, full;
        private readonly SpriteRenderer[] shrubs = new SpriteRenderer[3];
        private readonly Sprite shrub;
        private readonly Transform[] original;
        public bool Active => root.gameObject.activeSelf;

        public MeadowRiver(Transform field)
        {
            original = new[] { field.Find("Tepeler"), field.Find("Toprak"), field.Find("Çimenli patika") };
            root = new GameObject("Dere yatağı").transform;
            root.SetParent(field, false);
            low = Landscape("RiverLow", -100);
            full = Landscape("River", -99);
            Texture2D sheet = Resources.Load<Texture2D>("Habitat/Changes");
            var cell = new Rect(sheet.width * 2f/3, sheet.height * 2f/3, sheet.width/3f, sheet.height/3f);
            shrub = Sprite.Create(sheet, cell, new Vector2(.5f,.1f), cell.width/2.6f, 0, SpriteMeshType.FullRect);
            for (int i=0; i<shrubs.Length; ++i)
            {
                var bush = shrubs[i] = Layer("Çalı", -70);
                bush.sprite = shrub;
                bush.flipX = i==1;
                bush.transform.localPosition = new Vector3(i==0 ? -8 : i==1 ? -6.45f : 8.18f, -1.48f, 0);
                bush.transform.localScale = new Vector3(1,.75f,1) * (i==1 ? .68f : .91f);
            }
            root.gameObject.SetActive(false);
        }

        private SpriteRenderer Layer(string name, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(root, false);
            view.sortingOrder = order;
            return view;
        }

        private SpriteRenderer Landscape(string path, int order)
        {
            var view = Layer(path, order);
            Texture2D tex = Resources.Load<Texture2D>("Habitat/" + path);
            view.sprite = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(.5f,.5f),
                tex.width / 18f, 0, SpriteMeshType.FullRect);
            view.transform.localScale = new Vector3(1,10.6f/view.sprite.bounds.size.y,1);
            view.transform.localPosition = new Vector3(0,-.21f,0);
            return view;
        }

        public void SetActive(bool active)
        {
            if (Active == active) return;
            foreach (Transform layer in original) layer.gameObject.SetActive(!active);
            root.gameObject.SetActive(active);
        }

        internal SpriteRenderer Shrub(int i) => shrubs[i];
        internal float Offset => low.transform.localPosition.x;

        internal void Parallax(float center,float halfWidth)
        {
            // Both river frames include the banks. Keep them aligned and inside the bank clearance.
            float margin=Mathf.Max(0,9f-halfWidth-.015f);
            float shift=Mathf.Clamp(center*.24f,-.11f,.11f);
            var p=low.transform.localPosition;
            p.x=Mathf.Clamp(shift,center-margin,center+margin);
            low.transform.localPosition=full.transform.localPosition=p;
        }

        public void UpdateLevel(Population population)
        {
            if (!Active) return;
            float water = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(12,100,population.flow));
            low.enabled = water < 1;
            full.enabled = water > 0;
            full.color = new Color(1,1,1,water);
            foreach (var bush in shrubs) bush.color = new Color(1,1,1,population.bushes*.01f);
        }

        public void Dispose()
        {
            Object.Destroy(low.sprite);
            Object.Destroy(full.sprite);
            Object.Destroy(shrub);
            Object.Destroy(root.gameObject);
        }
    }
}
