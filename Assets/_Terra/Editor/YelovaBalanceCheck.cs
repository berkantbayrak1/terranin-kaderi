using UnityEditor;
using UnityEngine;

namespace Terra.Editor
{
    // Exercise the live wildlife code on a temporary copy, leaving the player's run intact.
    internal static class YelovaBalanceCheck
    {
        private const string Menu = "Terra/Yelova Dengesini Test Et";

        [MenuItem(Menu, true)]
        private static bool Available() => Application.isPlaying &&
            Object.FindFirstObjectByType<YelovaStage>() != null;

        [MenuItem(Menu)]
        private static void Run()
        {
            var data = JsonUtility.FromJson<MeadowEvent>(AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/_Terra/Data/Yelova01.json").text);
            var previous = Random.state;
            var world = Object.Instantiate(Object.FindFirstObjectByType<YelovaStage>());
            try
            {
                var run = new RegionRun();
                CheckStarvation(run, data);
                CheckFoxStarvation(world, run, data);
                run.StartRegion(data, 3);
                Check(!run.FinishFoxMeal(5) && !run.FinishFoxMeal(5), "Tek tilki çoğaldı.");
                run.TryGraze(24);
                Check(run.Population.grass == 7 && run.Population.rabbits == 16, "İlk ot kümesi hatalı.");
                run.TryGraze(24);
                Check(run.Population.grass == 6 && run.Population.rabbits == 17, "Tavşan doğumu hatalı.");
                run.Observe();
                run.Select(1);
                Check(run.TryCatchRabbit() && !run.FinishFoxMeal(5), "Tilki erken çoğaldı.");
                Check(run.TryCatchRabbit() && run.FinishFoxMeal(5), "Tilki doğumu gerçekleşmedi.");
                Check(!run.FinishFoxMeal(5) && run.Population.foxes == 5, "Tilki sınırı aşıldı.");
                int births = 0, catches = 0, eaten = 0, regrown = 0, litters = 0, starved = 0;
                int foxLosses = 0;
                for (int choice = 0; choice < data.choices.Length; choice++)
                {
                    Random.InitState(250 + choice);
                    run.StartRegion(data, 3);
                    world.ResetPlayer();
                    world.Show(run.Population);
                    CheckCounts(world, run.Population);
                    for (int frame = 0; frame < 90 * 30; frame++)
                    {
                        Population old = run.Population;
                        int losses = run.StarvationDeaths;
                        world.TickWildlife(run, 1f / 30);
                        Population p = run.Population;
                        Check(p.foxes == 1 && p.rabbits >= data.rabbitFloor &&
                            p.rabbits <= data.rabbitLimit && p.grass <= data.initial.grass,
                            "Müdahale öncesi denge bozuldu.");
                        if (p.rabbits > old.rabbits) births++;
                        int hungerLoss = run.StarvationDeaths - losses;
                        if (hungerLoss > 0)
                        {
                            Check(old.grass == 0 && p.rabbits < old.rabbits, "Açlık kaybı hatalı.");
                            CheckCounts(world, p);
                            starved += hungerLoss;
                        }
                        if (old.rabbits - p.rabbits > hungerLoss) catches++;
                        if (p.grass < old.grass) eaten++;
                        if (p.grass > old.grass) regrown++;
                        if (frame % 30 == 0) CheckCounts(world, p);
                    }
                    run.Observe();
                    Population snapshot = run.Population;
                    for (int i = 0; i < 120; ++i) world.TickWildlife(run, 1f / 30);
                    Check(snapshot.Equals(run.Population), "Okuma sırasında sayılar değişti.");
                    run.Select(choice);
                    world.Show(run.Population);
                    for (int i = 0; i < run.TransitionSeconds * 30; i++)
                    {
                        world.TickWildlife(run, 1f / 30);
                        CheckCounts(world, run.Population);
                    }
                    int foxes = run.Population.foxes;
                    foxLosses += run.FoxStarvationDeaths;
                    litters += foxes + run.FoxStarvationDeaths - run.Choice.immediate.foxes;
                    run.Settle();
                    world.Show(run.Population);
                    CheckCounts(world, run.Population);
                    Check(run.Population.foxes == foxes, "Sonuç ekranı tilki sayısını değiştirdi.");
                    if (run.Choice.correct)
                    {
                        Check(foxes >= 4 && foxes <= 5 && run.Population.grass == 34 &&
                              run.Population.rabbits == 7 && run.Lives == 3, "Toparlanma başarısız.");
                        run.Continue();
                    }
                    else
                    {
                        Check(foxes == 1 && run.Lives == 2 && run.Population.grass <= 6,
                            "Hatalı müdahale sonucu geçersiz.");
                        run.Retry();
                        world.ResetPlayer();
                        world.Show(run.Population);
                        Check(run.Population.Equals(data.initial), "Tekrar deneme başarısız.");
                        CheckCounts(world, run.Population);
                    }
                }
                Check(births > 0 && catches > 0 && eaten > 0 && regrown > 0, "Besin zinciri işlemedi.");
                Check(starved > 0, "Çayırda açlık kaybı gözlenmedi.");
                Debug.Log($"Yelova testi geçti. Ot tüketimi {eaten}, yeniden büyüme {regrown}, " +
                          $"tavşan doğumu {births}, av {catches}, tavşan açlık kaybı {starved}, " +
                          $"tilki doğumu {litters}, tilki açlık kaybı {foxLosses}. Ayrı avsızlık testi geçti.");
            }
            finally
            {
                world.gameObject.SetActive(false);
                Object.Destroy(world.gameObject);
                Random.state = previous;
            }
        }

        private static void CheckStarvation(RegionRun run, MeadowEvent data)
        {
            run.StartRegion(data, 3);
            float delay = data.starvationSeconds;
            Check(delay > 0 && delay < data.grassRegrowthSeconds, "Açlık süresi geçersiz.");
            Check(!run.TryStarveRabbit(delay), "Ot varken açlık kaybı oldu.");
            for (int i = 0; i < data.initial.grass; i++)
                Check(run.TryGraze(24), "Ot tüketilemedi.");
            int before = run.Population.rabbits;
            Check(!run.TryStarveRabbit(delay / 2), "Açlık kaybı erken oldu.");
            Check(run.TryRegrow(data.grassRegrowthSeconds) && run.TryGraze(24), "Ot yenilenmedi.");
            Check(!run.TryStarveRabbit(delay / 2), "Yeni ot açlığı sıfırlamadı.");
            Check(run.TryStarveRabbit(delay / 2) && run.Population.rabbits == before - 1,
                "Açlık kaybı gerçekleşmedi.");
            for (int i = 0; i < before; i++)
                run.TryStarveRabbit(delay);
            Check(run.Population.rabbits == data.rabbitFloor && !run.TryCatchRabbit() &&
                  run.Population.foxes == 1 && run.Lives == 3, "Açlık dengeyi bozdu.");
            run.StartRegion(data, 3);
            Check(run.StarvationDeaths == 0, "Açlık sayacı sıfırlanmadı.");
            for (int i = 0; i < data.initial.grass; i++) run.TryGraze(24);
            run.Observe();
            Check(!run.TryStarveRabbit(delay), "Gözlem sırasında açlık ilerledi.");
            run.Select(0);
            Check(!run.TryStarveRabbit(delay), "Ot eklendikten sonra açlık kaybı oldu.");
        }

        private static void CheckFoxStarvation(YelovaStage world, RegionRun run, MeadowEvent data)
        {
            Random.InitState(402);
            run.StartRegion(data, 3);
            world.ResetPlayer();
            world.Show(run.Population);
            Check(!run.TryStarveFox(300) && run.FoxHungerDelta(300) == 0,
                "Tek tilki açlıktan etkilendi.");
            run.Observe();
            Check(run.FoxHungerDelta(300) == 0, "Gözlem sırasında tilki açlığı ilerledi.");
            run.Select(1);
            float delay = data.foxStarvationSeconds / data.foxHungerTimeScale;
            Check(delay > 0 && delay < run.TransitionSeconds, "Tilki açlığı olay süresine uymuyor.");
            Check(!run.TryStarveFox(300), "Geri dönen tilkilerin alt sınırı bozuldu.");
            // Start a controlled period with five foxes and no huntable rabbits.
            for (int i = 0; i < data.foxMealsPerBirth; i++)
            {
                Check(run.TryCatchRabbit(), "Deneme avı gerçekleşmedi.");
                run.FinishFoxMeal(5);
            }
            for (int i = 0; i < data.initial.grass; i++) run.TryGraze(24);
            while (run.CanHunt) run.TryCatchRabbit();
            world.Show(run.Population);
            Check(run.Population.foxes == 5, "Beşinci tilki oluşmadı.");
            for (int frame = 0; frame < run.TransitionSeconds * 30; frame++)
            {
                world.TickWildlife(run, 1f / 30);
                if (frame + 1 < delay * 30 - 1)
                    Check(run.Population.foxes == 5, "Tilki erken öldü.");
                CheckCounts(world, run.Population);
            }
            Check(run.FoxStarvationDeaths == 1 && run.Population.foxes == 4 &&
                  run.Population.rabbits == 7 && run.Lives == 3, "Tilki açlığı dengesi bozuldu.");
            Transform lost = null;
            foreach (Transform fox in world.foxes)
                if (!fox.gameObject.activeSelf) lost = fox;
            run.Settle();
            world.Show(run.Population);
            CheckCounts(world, run.Population);
            Check(lost != null && !lost.gameObject.activeSelf && run.FoxHungerDelta(300) == 0,
                "Sonuç ekranında ölen tilki geri geldi.");
            run.StartRegion(data, 3);
            world.ResetPlayer();
            world.Show(run.Population);
            Check(run.FoxStarvationDeaths == 0 && world.foxes.GetChild(0).gameObject.activeSelf,
                "Yeniden başlatınca tilki açlığı sıfırlanmadı.");
            CheckCounts(world, run.Population);
        }

        private static void CheckCounts(YelovaStage world, Population p)
        {
            Check(Active(world.grass) == p.grass && Active(world.rabbits) == p.rabbits &&
                  Active(world.foxes) == p.foxes, "Sahne ve sayaçlar eşleşmiyor.");
        }

        private static int Active(Transform group)
        {
            int count = 0;
            foreach (Transform child in group)
                if (child.gameObject.activeSelf) count++;
            return count;
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new System.InvalidOperationException(message);
        }
    }
}
