using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Terra.Editor
{
    public static class YelovaSetup
    {
        private const string Art = "Assets/_Terra/Art/";

        [MenuItem("Terra/Yelova Sahnesini Kur")]
        private static void Install()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != "Assets/_Terra/Scenes/YelovaPrototip.unity" ||
                scene.isDirty || SceneManager.sceneCount != 1)
            {
                Debug.LogWarning("YelovaPrototip sahnesini tek başına açıp kaydet ve Play modundan çık.");
                return;
            }

            var controller = UnityEngine.Object.FindFirstObjectByType<TerraPrototype>();
            if (!controller || controller.GetComponent<YelovaStage>())
                return;

            var data = JsonUtility.FromJson<MeadowEvent>(AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/_Terra/Data/Yelova01.json").text);
            var background = Import("Yelova_Arka_Plan.jpg", 2752f / 18f, 0.5f, 0.5f);
            var platform = Import("Yelova_Zemin.png", 2172f / 18f, 0.5f, 0.5f);
            var rabbit = Import("Yelova_Tavsan.png", 926, 0.495f, 0.097f);
            var fox = Import("Yelova_Kizil_Tilki.png", 554, 0.482f, 0.186f);
            var tufts = new[] {
                Import("Yelova_Ot_Seyrek.png", 440, 0.5f, 0.053f),
                Import("Yelova_Ot_Orta.png", 440, 0.5f, 0.053f),
                Import("Yelova_Ot_Gur.png", 440, 0.5f, 0.053f)
            };
            var idle = Import("Gecici_Bekleme.png", 1174f / 3f, 0.5f, 0.127f);
            var walk = new Sprite[8];
            for (int i = 0; i < walk.Length; i++)
                walk[i] = Import($"Gecici_Yuruyus_{i + 1:00}.png", 130.5f, 0.5f, 0.07f);

            var shadow = Effect("Temas", p => Mathf.Clamp01((1 - p.sqrMagnitude) * 1.7f));
            var ring = Effect("Halka", p => Glow(Mathf.Abs(p.magnitude - 0.76f), 0.045f));
            var spiral = Effect("Gozlem", Spiral);
            var solid = Effect("Toprak", p => 1);
            var stage = controller.gameObject.AddComponent<YelovaStage>();
            stage.sceneCamera = Camera.main;
            stage.sceneCamera.orthographicSize = 5;
            Transform root = Group("Yelova Çayırı", controller.transform);
            Place(root, "Tepeler", background, 0, 0, -100);
            Place(root, "Toprak", solid, 0, -4.25f, -85, 18, 1.62f).color =
                new Color(0.107f, 0.079f, 0.069f);
            Place(root, "Çimenli patika", platform, 0, -2.08f, -80, 1, 1.48f);

            stage.grass = Group("Otlar", root);
            stage.grassStages = tufts;
            for (int i = 0; i < 34; ++i)
            {
                float x = -8.55f + ((i * 13) % 34) * 0.515f;
                float y = i % 3 == 1 ? -1.94f : -1.39f;
                float size = 0.56f + (i % 5) * 0.095f;
                var tuft = Place(stage.grass, $"Ot {i + 1}", tufts[0], x, y,
                    y < -1.8f ? 20 : -50, size, size);
                tuft.flipX = i % 2 == 1;
            }

            stage.rabbits = Group("Tavşanlar", root);
            // The third coordinate sets scale along the receding hillside.
            Vector3[] sites = {
                new(-6.15f,-1.7f,0.72f), new(3.1f,-1.56f,0.74f), new(6.96f,-1.89f,0.84f),
                new(-1.9f,-0.94f,0.48f), new(4.5f,-0.44f,0.4f), new(-6.9f,0.22f,0.36f),
                new(2.15f,-0.67f,0.42f), new(-5.56f,0.03f,0.37f), new(-5.98f,0.07f,0.32f),
                new(6.14f,0.22f,0.36f), new(6.57f,0.29f,0.31f), new(-2.64f,-1.07f,0.51f),
                new(2.69f,-0.74f,0.46f), new(3.88f,-0.24f,0.33f), new(-7.55f,-1.72f,0.67f),
                new(-0.4f,-1.57f,0.67f), new(-7.05f,-1.91f,0.69f), new(4.14f,-1.77f,0.75f),
                new(7.99f,-1.62f,0.68f), new(1.49f,-1.67f,0.65f), new(-1.16f,-1.92f,0.63f),
                new(-7.5f,0.41f,0.32f), new(5.47f,0.1f,0.33f), new(-3.14f,-0.77f,0.41f)
            };
            for (int i = 0; i < sites.Length; i++)
            {
                Vector3 site = sites[i];
                var animal = Place(stage.rabbits, $"Tavşan {i + 1}", rabbit, site.x, site.y,
                    site.y > -1.2f ? -90 : -25, site.z, site.z);
                animal.flipX = (i % 3 == 1) || (i % 4 == 2);
                Shade(animal, shadow, 0.84f);
            }
            stage.foxes = Group("Kızıl tilkiler", root);
            Vector3[] dens = {
                new(5.57f,-1.56f,1.04f), new(-2.26f,-1.76f,0.95f), new(-5.14f,-1.45f,0.86f),
                new(4.12f,-1.77f,0.94f), new(-0.52f,-0.95f,0.6f)
            };
            for (int i = 0; i < dens.Length; i++)
            {
                Vector3 site = dens[i];
                var animal = Place(stage.foxes, $"Tilki {i + 1}", fox, site.x, site.y,
                    site.y > -1.2f ? -90 : -20, site.z, site.z);
                animal.flipX = site.x > 0;
                Shade(animal, shadow, 1.32f);
            }

            stage.idle = idle;
            stage.walk = walk;
            stage.ada = Place(root, "Ada", idle, -4.05f, -1.76f, 10);
            Shade(stage.ada, shadow, 1.45f);
            stage.lookout = Group("Gözlem noktası", root);
            stage.lookout.position = new Vector3(0.66f, -1.73f, 0);
            Place(stage.lookout, "Işık halkası", ring, 0, 0, 1, 1.69f, 0.35f);
            stage.beacon = Place(stage.lookout, "İşaret", spiral, 0, 0.83f, 2, 1.41f, 1.41f).transform;
            stage.Show(data.initial);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Yelova sahnesi kaydedilemedi.");
            Selection.activeGameObject = stage.ada.gameObject;
        }

        private static Sprite Import(string file, float pixelsPerUnit, float pivotX, float pivotY)
        {
            string path = Art + file;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(pivotX, pivotY);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new IOException(path);
        }

        private static Transform Group(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static SpriteRenderer Place(Transform parent, string name, Sprite sprite, float x,
            float y, int order, float width = 1, float height = 1)
        {
            var item = Group(name, parent);
            item.localPosition = new Vector3(x, y, 0);
            item.localScale = new Vector3(width, height, 1);
            var renderer = item.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static void Shade(SpriteRenderer animal, Sprite shadow, float width)
        {
            var contact = Place(animal.transform, "Gölge", shadow, 0, 0.012f,
                animal.sortingOrder - 1, width, 0.16f);
            contact.color = new Color(0.15f, 0.18f, 0.04f, 0.33f);
        }

        private static float Glow(float distance, float thickness) =>
            Mathf.Clamp01(0.95f - (distance - thickness) * 65f) + 0.47f * Mathf.Exp(-distance * 9f);

        private static float Spiral(Vector2 point)
        {
            float radius = point.magnitude;
            float angle = Mathf.Atan2(point.y, point.x) + radius * 2.8f;
            float phase = Mathf.Repeat(angle / (Mathf.PI * 2) * 3, 1);
            float distance = Mathf.Abs(radius - 0.45f - phase * 0.36f);
            return Glow(distance, 0.07f * Mathf.Sin(phase * Mathf.PI)) *
                Mathf.Clamp01(phase * (1 - phase) * 22) + 0.21f * Mathf.Clamp01(1 - radius);
        }

        private static Sprite Effect(string name, Func<Vector2, float> alpha)
        {
            string path = Art + name + ".png";
            if (!File.Exists(path))
            {
                const int size = 256;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var point = new Vector2(x + 0.5f, y + 0.5f) * (2f / size) - Vector2.one;
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha(point))));
                }
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            return Import(name + ".png", 256, 0.5f, 0.5f);
        }
    }
}
