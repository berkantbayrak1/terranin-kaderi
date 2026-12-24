using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private void DrawWater(float width, float height)
        {
            Box(new Rect(0,0,width,height),Surface,0);
            float zoom = Mathf.Min(width / FieldWidth, height / 625);
            GUI.matrix *= Matrix4x4.TRS(new Vector3((width-FieldWidth*zoom)/2, (height-625*zoom)/2,0),
                Quaternion.identity, new Vector3(zoom,zoom,1));
            GUI.DrawTexture(new Rect(0,0,FieldWidth,625),landscape,ScaleMode.StretchToFill);
            if (AtSea) DrawSea(); else DrawMarsh();
            if (!FreeSurvey)
            {
                if (run.Stage == Stage.Explore) DrawNavigation();
                return;
            }
            var place = new Rect(20,18,221,46);
            Box(place,Surface,23);
            GUI.Label(place,AtSea ? "Neriva Körfezi" : "Morna Bataklığı",centered);
            var progress = new Rect(769,18,195,46);
            Box(progress,Surface,23);
            GUI.Label(progress,$"Gözlem   {station+1} / {Route.Length}",centered);
            var lives = new Rect(975,18,115,46);
            Box(lives,Surface,23);
            GUI.Label(lives,$"Can   {chances}",centered);

            if (survey == Survey.Explore)
            {
                DrawNavigation();
                return;
            }

            if (survey == Survey.Match)
            {
                Box(new Rect(127,327,857,278),Surface,24);
                Animal(Focus.hunter,220,393,119);
                GUI.Label(new Rect(319,350,611,43),Species(Focus.hunter),heading);
                GUI.Label(new Rect(319,394,637,47),"Bu modelde hangi canlıyla beslenir?",body);
                DrawButton(new Rect(762,345,198,49),"Geri dön  [Esc]",()=>survey=Survey.Explore,false);
                for (int i = 0; i < 3; i++)
                {
                    int answer = i;
                    var choice = new Rect(151+i*273,456,263,125);
                    Life item = Focus.options[i];
                    DrawButton(choice,"",()=>MatchFood(answer),false);
                    Animal(item,choice.center.x,choice.y+44,item==Life.Kelp ? 48 : 84);
                    GUI.Label(new Rect(choice.x,choice.y+78,choice.width,42),
                        $"{(char)('A'+i)}    {Species(item)}",button);
                }
                return;
            }
            bool correct = survey == Survey.Correct;
            bool last = station+1 == Route.Length;
            string label = correct ? (last ? "Besin zinciri tamamlandı" : "Doğru eşleştirme") :
                survey == Survey.Lost ? "Canların bitti" : "Tekrar dene";
            Box(new Rect(102,387,907,219),Surface,24);
            GUI.Label(new Rect(134,411,829,45),label,heading);
            string text = correct ? Chain() : "Ok, besinden onu tüketen canlıya gider. Avcıyı ve avını yeniden incele.";
            GUI.Label(new Rect(134,463,843,42),text,centered);
            string next = !correct ? (survey==Survey.Lost ? "Bölgeyi yeniden başlat" : "Tekrar dene") :
                !last ? "Sonraki gözlem" : AtSea ? "Morna Bataklığı’na geç" :
                run.Stage==Stage.Title ? "Ana menüye dön" : "Gölet görevine geç";
            DrawButton(new Rect(351,531,409,51),next+"   [Enter]",TravelOn);
        }

        private void DrawNavigation()
        {
            Marker();
            if (FreeSurvey) Box(new Rect(375,18,361,46),Surface,23);
            if (FreeSurvey) GUI.Label(new Rect(375,18,361,46),"İzle   /   "+Species(Focus.hunter),centered);
            string move = AtSea ? "Işığa yüz" : "Işığa kürek çek";
            DrawButton(new Rect(382,553,347,52), AtPoint ? "Gözlemle   [E]" : move+"   [E / tıkla]",FindStation);
            DrawButton(new Rect(853,553,236,52),"Yeniden başlat  [R]",()=>{if (FreeSurvey) EnterWater(water); else Restart();},false);
            DrawButton(new Rect(22,553,194,52),"Ana menü  [Esc]",FreeSurvey ? ExitWater : Home,false);
            Vector2 click = Event.current.mousePosition;
            if (GUI.Button(new Rect(0,70,FieldWidth,475),GUIContent.none,GUIStyle.none))
            {
                destination = click;
                if (Vector2.Distance(destination,TargetPoint) < 59 || Vector2.Distance(destination,MarkerPoint) < 47) FindStation();
                else
                {
                    destination.x = Mathf.Clamp(destination.x,AtSea ? 218 : 343,1000);
                    destination.y = Mathf.Clamp(destination.y,AtSea ? 195 : 423,AtSea ? 429 : 517);
                    steering = true;
                    seekStation = false;
                }
            }
        }

        private string Chain()
        {
            string chain = Species(Route[0].food);
            for(int i=0;i<=station;i++) chain += "    ->    "+Species(Route[i].hunter);
            return chain;
        }
    }
}
