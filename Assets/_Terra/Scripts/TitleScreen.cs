using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private Texture2D cover;
        private bool guide;
        private int menuIndex, fieldMask;
        private GUIStyle menuLabel, guideText;
        private const string CompletedKey="Terra.Completed.v1";
        private bool completed;
        private readonly float[] emphasis = new float[3];

        private void OpenTitle()
        {
            completed=PlayerPrefs.GetInt(CompletedKey,0)==1;
            guide = false;
            menuIndex = 0;
            meadow.ResetPlayer();
            meadow.Show(eventData.initial);
            meadow.sceneCamera.cullingMask = 0;
            meadow.enabled = false;
        }

        private void MenuInput(Keyboard keys)
        {
            if (keys == null) return;
            bool confirm = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame ||
                           keys.spaceKey.wasPressedThisFrame;
            if (lessonOpen)
            {
                if (keys.escapeKey.wasPressedThisFrame) CloseLesson();
                else if (keys.spaceKey.wasPressedThisFrame) ToggleVideo();
                return;
            }
            if (guide)
            {
                if (keys.vKey.wasPressedThisFrame) OpenLesson();
                else if (keys.escapeKey.wasPressedThisFrame || confirm) { guide = false; menuIndex = 0; }
                return;
            }
            int count=completed ? 5 : 4;
            menuIndex=Navigate(keys,menuIndex,count);
            if (keys.rightArrowKey.wasPressedThisFrame) menuIndex=(menuIndex+1)%count;
            if (keys.leftArrowKey.wasPressedThisFrame) menuIndex=(menuIndex+count-1)%count;
            if (!confirm) return;
            Effect("UI_Secim");
            if (menuIndex == 0) StartRegion();
            else if (menuIndex==1) guide = true;
            else if (menuIndex==2) OpenSettings();
            else if (menuIndex==3) OpenJournal();
            else OpenRegions();
        }

        // Rotate in the same virtual canvas coordinates at every display resolution.
        private static void Tilt(float angle,Vector2 center)
        {
            Vector3 point = center;
            GUI.matrix *= Matrix4x4.TRS(point,Quaternion.Euler(0,0,angle),Vector3.one)
                          * Matrix4x4.Translate(-point);
        }

        private static void Gem(float x, float y, float size, Color tint)
        {
            Matrix4x4 saved = GUI.matrix;
            Tilt(45,new Vector2(x,y));
            Box(new Rect(x-size*.5f,y-size*.5f,size,size),tint,1);
            GUI.matrix = saved;
        }

        private void DrawTitle(float width, float height)
        {
            var saved = GUI.matrix;
            Box(new Rect(0,0,width,height),new Color(.005f,.083f,.09f),0);
            float zoom = Mathf.Min(width/1111, height/625);
            GUI.matrix *= Matrix4x4.TRS(new Vector3((width-1111*zoom)*.5f,(height-625*zoom)*.5f,0),
                Quaternion.identity,new Vector3(zoom,zoom,1));
            GUI.DrawTexture(new Rect(0,0,1111,625),cover);
            float t = Time.unscaledTime;
            for(int i=0;i<32;i++)
            {
                float age = Mathf.Repeat(.058f*t+i*.382f,1);
                float x = 42+(i*131)%1007+14*Mathf.Sin(3*age+i);
                float y = 592-age*290+15*Mathf.Cos(i);
                if(x<465 && x>97 && y<530) continue;
                float light = Mathf.Sin(age*Mathf.PI)*(.65f+.35f*Mathf.Sin(2*t+i));
                Box(new Rect(x-5,y-5,10,10),new Color(1,.74f,.12f,.13f*light),5);
                Gem(x,y,2+i%3,new Color(1,.91f,.45f,light));
            }
            menuLabel ??= new GUIStyle(centered) { fontSize=26, wordWrap=false };
            guideText ??= new GUIStyle(body) { fontSize=19, alignment=TextAnchor.MiddleLeft };
            if (overlay==Overlay.Settings || overlay==Overlay.Regions) { GUI.matrix = saved; return; }
            if (lessonOpen) DrawLesson(1111,625);
            else if (!guide)
            {
                MenuChoice(0,342,"Oyuna Başla",StartRegion);
                MenuChoice(1,422,"Nasıl Oynanır?",()=>guide=true);
                MenuChoice(2,502,"Ayarlar",OpenSettings);
                TitleShortcut(3,539,$"Doğa Günlüğü   {CountEntries(discoveries)}/{Entries.Length}   [G]",OpenJournal);
                if (completed) TitleShortcut(4,468,"Bölge Seç",OpenRegions);
                // Decorative compass points below the choices.
                for(int n=-1;n<=1;n+=2)
                {
                    Box(new Rect(279+n*62-39,594,78,1),new Color(1,.79f,.36f,.5f),0);
                    Gem(279+n*18,594,4,Gold);
                }
                Gem(279,594,9,Gold);
                Gem(279,594,5,Ink);
            }
            else
            {
                Box(new Rect(0,0,1111,625),new Color(0,.045f,.055f,.6f),0);
                Box(new Rect(244,49,623,527),Gold,24);
                Box(new Rect(246,51,619,523),new Color(.025f,.145f,.14f),23);
                GUI.Label(new Rect(264,70,582,48),"Nasıl Oynanır?",menuLabel);
                GUI.Label(new Rect(292,117,530,76),"Ada ile üç bölgeyi keşfet. Canlı sayılarını karşılaştır, dengenin neden bozulduğunu bul ve kararının sonucunu izle.",guideText);
                if (ShowKeys)
                {
                    GuideLine(206,"WASD / Oklar","Yürü, yüz veya kürek çek");
                    GuideLine(247,"Shift + yön","Karada koş");
                    GuideLine(288,"E / Enter","Işığa git ve gözlemle");
                    GuideLine(329,"A / B / C","Bir müdahale seç");
                    GuideLine(370,"V","Besin zinciri filmini izle");
                    GuideLine(411,"R / Esc","Bölgeyi yenile / Oyunu duraklat");
                }
                else
                {
                    GuideLine(206,"Işığa git","Gözlem düğmesine dokun.");
                    GuideLine(247,"Su ve kıyı","Gitmek istediğin yere dokun.");
                    GuideLine(288,"Karar ver","Konuşma bitince bir seçenek seç.");
                    GuideLine(329,"Doğa Günlüğü","Kartlara dokunarak canlıları incele.");
                    GuideLine(370,"Kısa film","Besin zincirini keşfet.");
                    GuideLine(411,"Duraklat","Oyunu durdur veya sesleri ayarla.");
                }
                DrawButton(new Rect(270,481,302,56),"Kısa filmi izle   [V]",OpenLesson);
                DrawButton(new Rect(586,481,255,56),"Geri dön   [Esc]",()=>{ guide=false; menuIndex=0; });
            }
            GUI.matrix = saved;
        }

        private void GuideLine(int y,string key,string action)
        {
            Box(new Rect(270,y,164,36),Gold,8);
            GUI.Label(new Rect(270,y,164,36),key,button);
            GUI.Label(new Rect(447,y,405,36),action,guideText);
        }

        private void TitleShortcut(int index,float y,string text,System.Action choose)
        {
            var rect=new Rect(748,y,330,58);
            var e=Event.current;
            if (rect.Contains(e.mousePosition) && (e.type==EventType.MouseDown || e.type==EventType.MouseMove))
                menuIndex=index;
            bool focus=index==menuIndex;
            Box(rect,Gold,15);
            Box(new Rect(rect.x+2,y+2,326,54),focus ? Gold : Pine,13);
            PrintShortcut(rect,text,focus);
            Gem(rect.x+19,rect.center.y,8,focus ? Ink : Gold);
            Gem(rect.xMax-19,rect.center.y,8,focus ? Ink : Gold);
            if (Tapped(rect) && pendingAction==null)
                pendingAction=()=>{menuIndex=index;choose();};
        }

        private void PrintShortcut(Rect rect,string text,bool focus)
        {
            menuLabel.fontSize=18;
            menuLabel.normal.textColor=focus ? Ink : Cream;
            GUI.Label(rect,Hint(text),menuLabel);
            menuLabel.normal.textColor=Cream;
            menuLabel.fontSize=26;
        }

        private void MenuChoice(int i, float y, string text, System.Action action)
        {
            var hit = new Rect(117,y,324,62);
            bool hover = hit.Contains(Event.current.mousePosition);
            if (hover && (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseDown))
                menuIndex = i;
            if (Tapped(hit) && pendingAction == null) pendingAction = () => { Effect("UI_Secim"); action(); };
            bool focus = i==menuIndex;
            if(Event.current.type==EventType.Repaint)
                emphasis[i]=Mathf.MoveTowards(emphasis[i],hover ? 1 : 0,Time.unscaledDeltaTime*8);
            float extra = emphasis[i]*7;
            float dy = hover && GUIUtility.hotControl!=0 ? 4 : 0;
            var r = new Rect(hit.x-extra,y+dy,hit.width+2*extra,hit.height);
            Color edge = new Color(1,.81f,.4f);
            Color face = i==0 ? Color.Lerp(new Color(1,.71f,.16f),new Color(1,.88f,.45f),emphasis[i])
                              : Color.Lerp(new Color(.035f,.19f,.18f),new Color(.08f,.32f,.26f),emphasis[i]);
            Box(new Rect(r.x,r.y+5-dy,r.width,r.height),i==0 ? new Color(.55f,.245f,.045f) : new Color(.005f,.07f,.07f),16);
            Box(r,i==0 ? new Color(1,.94f,.64f) : edge,16);
            Box(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),face,14);
            if (focus)
            {
                float distance = 182+extra+3*Mathf.Sin(Time.unscaledTime*4);
                Gem(279-distance,r.center.y,11,edge);
                Gem(279+distance,r.center.y,11,edge);
            }
            Color ink = i==0 ? new Color(.05f,.14f,.10f) : Cream;
            menuLabel.normal.textColor = ink;
            GUI.Label(r,text,menuLabel);
            menuLabel.normal.textColor = Cream;
            Gem(r.x+23,r.center.y,6,i==0 ? Ink : Gold);
            Gem(r.xMax-23,r.center.y,6,i==0 ? Ink : Gold);
        }
    }
}
