using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private bool walkToLight, lessonOpen, movieFailed, finished;
        private Population observed;
        private VideoPlayer player;
        private int insects, plants, explanation = -1, attempts;
        private bool reviewed;
        private string feedback;

        private void Retry()
        {
            run.Retry();
            PrepareEvent();
        }

        private void Shortcuts(Keyboard keys)
        {
            bool enter = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
            if (run.Stage == Stage.Title)
            {
                if (enter) StartRegion();
                else if (keys.nKey.wasPressedThisFrame) StartAt(3);
                else if (keys.mKey.wasPressedThisFrame) StartAt(6);
                else if (keys.kKey.wasPressedThisFrame) EnterWater(Water.Neriva);
                else if (keys.lKey.wasPressedThisFrame) EnterWater(Water.Morna);
                return;
            }
            if (run.Stage == Stage.Transition) return;
            if (keys.rKey.wasPressedThisFrame) { if (run.Stage == Stage.Complete) StartRegion(); else Restart(); return; }
            if (!lessonOpen && keys.escapeKey.wasPressedThisFrame) { Home(); return; }
            if (run.Stage == Stage.Lost && enter) { Restart(); return; }
            if (lessonOpen)
            {
                if (keys.escapeKey.wasPressedThisFrame || keys.hKey.wasPressedThisFrame) CloseLesson();
                else if (keys.spaceKey.wasPressedThisFrame) ToggleVideo();
                return;
            }
            int index = keys.aKey.wasPressedThisFrame ? 0 : keys.bKey.wasPressedThisFrame ? 1 :
                keys.cKey.wasPressedThisFrame ? 2 : -1;
            if (run.Stage == Stage.Observe)
            {
                if (run.DynamicMeadow && keys.hKey.wasPressedThisFrame) OpenLesson();
                else if (index >= 0) Select(index);
            }
            else if (run.Stage == Stage.Result && enter)
            {
                if (run.Choice.correct) Advance();
                else Retry();
            }
            else if (run.Stage == Stage.Complete)
            {
                if (finished) { if (enter) StartRegion(); return; }
                if (reviewed) { if (enter) ClearPrediction(); return; }
                if (keys.digit1Key.wasPressedThisFrame) insects = 1;
                if (keys.digit2Key.wasPressedThisFrame) insects = -1;
                if (keys.digit3Key.wasPressedThisFrame) plants = 1;
                if (keys.digit4Key.wasPressedThisFrame) plants = -1;
                if (index >= 0) explanation = index;
                if (enter) Evaluate();
            }
        }

        private void OpenLesson()
        {
            lessonOpen = true;
            movieFailed = false;
            if (!player)
            {
                player = gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.url = Application.streamingAssetsPath + "/Zincir.mp4";
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.renderMode = VideoRenderMode.APIOnly;
                player.errorReceived += (_, _) => movieFailed = true;
            }
            player.Play();
        }

        private void CloseLesson()
        {
            lessonOpen = false;
            if (player) player.Stop();
        }

        private void ToggleVideo()
        {
            if (player.isPlaying) player.Pause();
            else player.Play();
        }

        private void DrawLesson(float width, float height)
        {
            var panel = new Rect((width - 880) / 2, (height - 540) / 2 + 24, 880, 540);
            Box(panel, Panel, 20);
            GUI.BeginGroup(panel);
            var screen = new Rect(40, 13, 800, 300);
            if (player.texture && !movieFailed)
                GUI.DrawTexture(screen, player.texture, ScaleMode.ScaleToFit);
            else GUI.Label(screen, movieFailed ? "Ot  ->  Tavşan  ->  Tilki" : "Video hazırlanıyor...", centered);
            GUI.Label(new Rect(40, 320, 802, 76), eventData.lesson, body);
            GUI.Label(new Rect(40, 395, 800, 60),
                "İpucu | Çayıra ot eklersen tavşanların sayısı da azalır mı? Ot tüketimini nasıl azaltabileceğini düşün.", centered);
            if (!movieFailed)
                DrawButton(new Rect(40, 471, 380, 48), player.isPlaying ? "Duraklat  [Boşluk]" :
                    "Oynat  [Boşluk]", ToggleVideo, false);
            DrawButton(new Rect(440, 471, 400, 48), "Kararına dön  [Esc]", CloseLesson);
            GUI.EndGroup();
        }

        private void ResetTask()
        {
            attempts = 0;
            ClearPrediction();
        }

        private void ClearPrediction()
        {
            insects = plants = 0;
            explanation = -1;
            finished = reviewed = false;
            feedback = "";
        }

        private void Evaluate()
        {
            if (reviewed) return;
            if (insects == 0 || plants == 0 || explanation < 0)
            {
                feedback = "İki değişimi de işaretle ve bir gerekçe seç.";
                return;
            }
            attempts++;
            reviewed = true;
            var task = eventData.challenge;
            finished = task.Solved(insects, plants, explanation);
            feedback = task.explanations[explanation];
            if (!finished && explanation == task.correctReason)
                feedback = insects != 1 ? "Gerekçenle çekirge tahminin uyuşmuyor. Avlanma azalınca kaç çekirge hayatta kalır?" :
                    "Çekirge tahminin doğru. Çekirgeler arttığında ot tüketimini yeniden düşün.";
        }

        private void DrawTask(float width, float height)
        {
            var task = eventData.challenge;
            float h = reviewed ? 364 : 568;
            var rect = new Rect((width - 900) / 2, (height - h) / 2, 900, h);
            Box(rect, Panel, 24);
            GUI.BeginGroup(rect);
            GUI.Label(new Rect(36, 19, 825, 39), finished ? eventData.completion :
                reviewed ? "Tahminini gözden geçir" : task.title, heading);
            if (reviewed)
            {
                string trend = "Tahminin    |    Çekirge " + (insects == 1 ? "artar" : "azalır") +
                    "    |    Ot " + (plants == 1 ? "artar" : "azalır");
                GUI.Label(new Rect(36, 68, 828, 35), trend, body);
                GUI.Label(new Rect(36, 108, 828, 55), task.reasons[explanation], body);
                GUI.Label(new Rect(36, 163, 828, 74), feedback, centered);
                GUI.Label(new Rect(36, 241, 828, 36), finished ?
                    $"Başardın   |   3 / 3   |   Deneme {attempts}   |   {(fullRoute ? "Üç bölge ve gölet tamamlandı." : "Gölet görevi tamamlandı.")}" :
                    "Son görevde iki tahminin ve gerekçen birbiriyle uyumlu olmalı.", centered);
                if (finished)
                    DrawButton(new Rect(254, 292, 392, 52), "Yeniden oyna  [Enter]", StartRegion);
                else DrawButton(new Rect(254, 292, 392, 52), "Tekrar dene  [Enter]", ClearPrediction);
            }
            else
            {
                GUI.Label(new Rect(36, 63, 828, 61), task.prompt, body);
                GUI.Label(new Rect(36, 125, 828, 37), task.criteria, centered);
                Trend(166, "Çekirge sayısı", insects);
                Trend(221, "Ot miktarı", plants);
                DrawButton(new Rect(242, 166, 304, 46), Mark("Artar  [1]", insects == 1), () => insects = 1, insects == 1);
                DrawButton(new Rect(560, 166, 304, 46), Mark("Azalır  [2]", insects == -1), () => insects = -1, insects == -1);
                DrawButton(new Rect(242, 221, 304, 46), Mark("Artar  [3]", plants == 1), () => plants = 1, plants == 1);
                DrawButton(new Rect(560, 221, 304, 46), Mark("Azalır  [4]", plants == -1), () => plants = -1, plants == -1);
                GUI.Label(new Rect(36, 272, 828, 34), "Bu değişimin nedeni ne?", body);
                for (int i = 0; i < task.reasons.Length; i++)
                {
                    int n = i;
                    string text = (char)('A' + n) + "   " + task.reasons[n];
                    DrawButton(new Rect(36, 308 + 52 * n, 828, 46), Mark(text, explanation == n),
                        () => explanation = n, explanation == n);
                }
                GUI.Label(new Rect(36, 460, 828, 35), feedback, centered);
                DrawButton(new Rect(36, 497, 295, 48), "Baştan başla  [R]", StartRegion, false);
                DrawButton(new Rect(502, 497, 362, 48), "Tahminimi sına  [Enter]", Evaluate);
            }
            GUI.EndGroup();
        }

        private void Trend(float y, string label, int prediction)
        {
            GUI.Label(new Rect(36, y, 200, 28), label, body);
            for (int i = 0; i < 9; i++)
                Box(new Rect(36 + i * 20, y + 32, 16, 8), i < 5 + 3 * prediction ? Gold :
                    new Color(0.29f, 0.43f, 0.38f), 3);
        }

        private static string Mark(string text, bool chosen) => chosen ? ">  " + text + "  <" : text;
    }
}