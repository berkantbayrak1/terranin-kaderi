using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private const string Farewell =
            "Başardık! Terra’yı kurtardık!" + "\n\n" +
            "Yelova’da ilk gün, otlar neden azalıyor diye yere bakıp duruyordum. Meğer başımı kaldırıp tilkileri de saymam gerekiyormuş." + "\n\n" +
            "Şimdi Neriva’da su altı ormanları yeniden dalgalanıyor. Morna’da sazların arasından kurbağaların sesi geliyor. Bir dinlesene…" + "\n\n" +
            "İşte bu, Terra’nın sesi. Artık onu nerede duysam tanırım. İyi ki yanımdaydın.";

        private GUIStyle endingTitle, endingCopy, endingNote, endingLabel;
        private Texture2D endingShade;

        private void OnDestroy()
        {
            foreach (var clip in detailClips) if (clip) Destroy(clip);
            if (hopper) Destroy(hopper);
            if (endingShade) Destroy(endingShade);
            if (moss) Destroy(moss);
            if (sunbeam) Destroy(sunbeam);
            if (waterRing) Destroy(waterRing);
        }

        private void DrawEnding(float width, float height, bool won)
        {
            var saved = GUI.matrix;
            Color night = won ? new Color(.012f,.105f,.10f) : new Color(.045f,.075f,.14f);
            Color accent = won ? Gold : new Color(1,.58f,.45f);
            Box(new Rect(0,0,width,height),night,0);
            float zoom = Mathf.Min(width/1111f,height/625f);
            GUI.matrix *= Matrix4x4.TRS(new Vector3((width-1111*zoom)/2,(height-625*zoom)/2,0),
                Quaternion.identity,new Vector3(zoom,zoom,1));
            endingTitle ??= new GUIStyle(heading) { fontSize=60, wordWrap=false };
            endingLabel ??= new GUIStyle(heading) { fontSize=18, alignment=TextAnchor.MiddleLeft };
            endingCopy ??= new GUIStyle(body) { fontSize=21 };
            endingNote ??= new GUIStyle(body) { fontSize=18, alignment=TextAnchor.MiddleLeft };
            endingLabel.normal.textColor = endingTitle.normal.textColor = accent;
            DrawVista(won,night,accent);
            if (won) DrawVictory();
            else DrawDefeat();
            GUI.matrix = saved;
        }

        // The title lettering is entirely outside this crop of the cover illustration.
        private void DrawVista(bool won, Color night, Color accent)
        {
            var vista = new Rect(510,0,601,625);
            if (cover) GUI.DrawTextureWithTexCoords(vista,cover,new Rect(510f/1111,0,601f/1111,1));
            if (!won) Box(vista,new Color(.04f,.10f,.24f,.58f),0);
            if (!endingShade)
            {
                endingShade = new Texture2D(128,128,TextureFormat.RGBA32,false)
                    { wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave };
                for(int y=0;y<128;y++)
                for(int x=0;x<128;x++)
                {
                    float a = Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,52,x));
                    float b = Mathf.SmoothStep(0,1,Mathf.InverseLerp(27,52,y));
                    endingShade.SetPixel(x,y,new Color(1,1,1,1-a*b));
                }
                endingShade.Apply(false,true);
            }
            GUI.DrawTexture(vista,endingShade,ScaleMode.StretchToFill,true,0,night,0,0);
            float t = Time.unscaledTime;
            for(int i=0;i<34;i++)
            {
                float progress = Mathf.Repeat(t*(won ? .09f : .64f)+i*.618f,1);
                float x = 639 + (i*139)%454;
                Color light = won ? Gold : new Color(.67f,.84f,1f);
                light.a = Mathf.Sin(progress*Mathf.PI)*(won ? .84f : .4f);
                if(won) Gem(x+9*Mathf.Sin(t+i),472-progress*440,3+i%4,light);
                else Box(new Rect(x,progress*465,1.5f,13+i%9),light,1);
            }
            Box(new Rect(52,47,63,2),accent,0);
            Gem(127,48,8,accent);
            GUI.Label(new Rect(146,29,428,38),won ? "ÜÇ BÖLGE VE GÖLET TAMAMLANDI" :
                (FreeSurvey ? (AtSea ? "Neriva Körfezi" : "Morna Bataklığı") : Story.region),endingLabel);
            GUI.Label(new Rect(49,67,520,86),won ? "Başardın!" : "Kaybettin!",endingTitle);
        }

        private void FitCopy(Rect area, string text)
        {
            var content = new GUIContent(text);
            endingCopy.fontSize = 21;
            while (endingCopy.fontSize>16 && endingCopy.CalcHeight(content,area.width)>area.height-2)
                endingCopy.fontSize--;
            GUI.Label(area,content,endingCopy);
        }

        private void DrawVictory()
        {
            GUI.Label(new Rect(54,161,456,30),"ADA",endingLabel);
            FitCopy(new Rect(54,202,510,305),PanelText(Farewell));
            GUI.Label(new Rect(641,472,451,40),eventData.completion,heading);
            GUI.Label(new Rect(641,510,437,37),$"Gölet   3 / 3      |      Deneme   {attempts}",endingLabel);
            if (Speaking)
            {
                DrawSpeaker(new Rect(563,280,186,186));
                SpeechStatus(new Rect(54,526,507,58));
                return;
            }
            DrawButton(new Rect(54,526,247,58),"Yeniden oyna  [Enter]",StartRegion);
            DrawButton(new Rect(313,526,248,58),"Besin eşleştirme  [B]",Bonus,false);
            DrawButton(new Rect(641,553,312,48),"Değerlendirme  [D]",OpenReport);
            DrawButton(new Rect(885,22,202,47),"Ana menü",Home,false);
        }

        private void DrawDefeat()
        {
            GUI.Label(new Rect(54,164,490,34),"Canların bitti.",heading);
            string detail = FreeSurvey ? "Ok, besinden onu tüketen canlıya gider. Avcıyı ve avını yeniden incele." :
                PanelText(run.Choice.result);
            FitCopy(new Rect(54,213,505,228),detail);
            GUI.Label(new Rect(54,449,516,58),$"Bu bölgenin ilk gözleminden {startingLives} canla yeniden başlayabilirsin.",endingNote);
            if (Speaking) SpeechStatus(new Rect(54,526,484,58));
            else
            {
                DrawButton(new Rect(54,526,247,58),"Tekrar dene  [Enter]",FreeSurvey ? TravelOn : Restart);
                DrawButton(new Rect(313,526,225,58),"Ana menü",Home,false);
            }
            if (FreeSurvey)
            {
                GUI.Label(new Rect(641,477,439,35),"BESİN EŞLEŞTİRME",endingLabel);
                GUI.Label(new Rect(641,524,449,75),"Bir sonraki denemende avcıya ve avına dikkat et.",endingNote);
            }
            else
            {
                if (!Speaking) DrawButton(new Rect(811,22,276,48),"Değerlendirme  [D]",OpenReport,false);
                // Keep the title above the table and clear of the left-hand retry controls.
                float top=625-20-ComparisonHeight;
                GUI.Label(new Rect(605,top-48,478,44),Story.title,endingLabel);
                DrawComparison(603,top,478);
            }
        }
    }
}
