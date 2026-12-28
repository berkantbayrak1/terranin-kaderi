using System;
using UnityEngine;
using UnityEditor;

namespace Terra.Editor
{
    public static class StoryChecks
    {
        [MenuItem("Terra/Dokuz olayı doğrula")]
        public static void Run()
        {
            var events = new StoryEvent[9];
            string[] names = { "Yelova", "Neriva", "Morna" };
            for (int i=0;i<events.Length;i++)
            {
                string id = names[i/3] + "0" + (i%3+1);
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Terra/Data/"+id+".json");
                Require(asset != null,id);
                var e = events[i] = i == 0 ? JsonUtility.FromJson<MeadowEvent>(asset.text)
                                          : JsonUtility.FromJson<StoryEvent>(asset.text);
                Require(e.id==id && e.number==i%3+1 && e.choices.Length==3 && !string.IsNullOrEmpty(e.opening)
                    && !string.IsNullOrEmpty(e.dialogue) && !string.IsNullOrEmpty(e.situation),id);
                for (int a=0;a<3;a++)
                {
                    var c = e.choices[a];
                    Require(c.correct==("BCABBCBBC"[i]=="ABC"[a]) && c.label[0]=="ABC"[a] &&
                        !string.IsNullOrEmpty(c.sceneChange) && !string.IsNullOrEmpty(c.result) &&
                        c.button==(c.correct?"Devam Et":"Tekrar Dene") &&
                        c.correct==!string.IsNullOrEmpty(c.reflection),id);
                    if (i>0) Require(!c.immediate.Equals(e.initial) || !c.settled.Equals(e.initial),id);
                }
            }
            // Match the clip names used by TerraPrototype when entering each story state.
            void CheckVoice(string file)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Terra/Resources/Ses/"+file+".mp3");
                Require(clip && clip.samples>0,"Ses kaydı eksik veya okunamıyor: "+file);
            }
            foreach (var name in new[] { "Menu","Yelova","Neriva","Morna","Ortam_Yelova","Ortam_Neriva",
                "Ortam_Morna","Bolge_Kurtuldu","Bolge_Yok_Oldu","Can_Kaybi","Dogru_Karar","Yanlis_Karar",
                "UI_Secim","UI_Tiklama","Yildiz" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Terra/Resources/Audio/Terra_"+name+".wav");
                Require(clip && clip.samples>0,"Oyun sesi eksik: "+name);
            }
            CheckVoice("ada_final");
            int openings=0;
            foreach(var story in events)
            {
                string entry=story.id.ToLowerInvariant()+"_giris";
                if (System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath,"_Terra/Resources/Ses",entry+".mp3")))
                {
                    CheckVoice(entry);
                    openings++;
                }
                foreach(var part in new[]{"ada","anlatici","sonuc_a","sonuc_b","sonuc_c","ada_son"})
                    CheckVoice(story.id.ToLowerInvariant()+"_"+part);
            }
            var run = new RegionRun();
            run.StartRoute(events,0,9);
            for (int i=0;i<events.Length;i++)
            {
                var e = events[i];
                Require(run.Current==e && run.Lives==9-2*(i%3),e.id);
                int win = Array.FindIndex(e.choices,c=>c.correct);
                for (int a=0;a<3;a++)
                {
                    if(a==win) continue;
                    int lives=run.Lives;
                    run.Observe();
                    run.Select(a);
                    run.Select(win);
                    run.Project(.5f);
                    run.Settle();
                    run.Continue();
                    Require(run.Stage==Stage.Result && run.Lives==lives-1 && run.Choice==e.choices[a],e.id);
                    run.Retry();
                    Require(run.Population.Equals(e.initial) && run.Stage==Stage.Explore && run.Lives==lives-1,e.id);
                }
                run.Observe();
                run.Select(win);
                run.Project(1);
                run.Settle();
                Require(run.Stage==Stage.Result && (i==0 || run.Population.Equals(e.choices[win].settled)),e.id);
                run.Continue();
            }
            Require(run.Stage==Stage.Complete,"Gölet");
            for(int first=0;first<9;first+=3)
            {
                run.StartRoute(events,first,1);
                run.Observe();
                run.Select(Array.FindIndex(run.Current.choices,c=>c.correct));
                run.Settle();
                run.Continue();
                run.Observe();
                run.Select(Array.FindIndex(run.Current.choices,c=>!c.correct));
                run.Settle();
                Require(run.Stage==Stage.Lost && run.Lives==0,"Can");
                run.RestartRegion();
                Require(run.Index==first && run.Lives==1,"Yeniden başlat");
            }
            Debug.Log($"Terra: 9 olay, 27 seçim, 55 temel ses kaydı ve {openings}/{events.Length} giriş sesi hazır. Canlar, tekrar deneme ve bölge geçişleri doğrulandı.");
        }

        private static void Require(bool valid, string label)
        {
            if(!valid) throw new InvalidOperationException("Olay verisi veya geçiş hatası: "+label);
        }
    }
}
