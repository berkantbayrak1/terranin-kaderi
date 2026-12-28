using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private enum Overlay { None, Pause, Settings, ConfirmExit, ConfirmRestart, Journal, Report, Regions }
        private Overlay overlay;
        private bool paused;
        private int focusRow;
        private float savedTimeScale;
        private GUIStyle modalTitle, modalText, modalSmall, modalRow, sliderName;
        private static readonly Color Pine = new(.018f,.132f,.124f);
        private static readonly Color Mint = new(.68f,.88f,.77f);

        private static int Navigate(Keyboard k,int index,int count)
        {
            if (k.upArrowKey.wasPressedThisFrame || (k.tabKey.wasPressedThisFrame && k.shiftKey.isPressed))
                return (index+count-1)%count;
            if (k.downArrowKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) return (index+1)%count;
            return index;
        }

        private void SetOverlay(Overlay page,int focus=0)
        {
            overlay=page;
            focusRow=focus;
            pendingAction=null;
        }

        private void OpenRegions()
        {
            if (completed && run.Stage==Stage.Title && !FreeSurvey)
                SetOverlay(Overlay.Regions);
        }

        private void OpenSettings() => SetOverlay(Overlay.Settings);

        private void PauseGame()
        {
            if (paused || (run.Stage==Stage.Title && !FreeSurvey)) return;
            skipHeld=trackingTouch=false;
            paused=true;
            savedTimeScale=Time.timeScale;
            Time.timeScale=0;
            PauseAudio();
            SetOverlay(Overlay.Pause);
        }

        private void LeavePause(bool resume)
        {
            paused=false;
            Time.timeScale=savedTimeScale;
            SetOverlay(Overlay.None);
            if (!resume)
            {
                arriving=false;
                CancelSpeech();
                run.ReadingOpening=recalling=false;
                CloseLesson();
            }
            else
            {
                if (Speaking && !started) loadingSince=Time.realtimeSinceStartup;
            }
            ResumeAudio(resume);
        }

        private void CloseOverlayOnDisable()
        {
            if (overlay==Overlay.Settings) SaveMix();
            if (paused) Time.timeScale=savedTimeScale;
            paused=arriving=false;
            SetOverlay(Overlay.None);
        }

        private void BackOverlay()
        {
            if (overlay==Overlay.Regions) { SetOverlay(Overlay.None); menuIndex=4; return; }
            if (overlay==Overlay.Journal || overlay==Overlay.Report) { CloseBook(); return; }
            if (overlay==Overlay.Settings)
            {
                SaveMix();
                SetOverlay(paused ? Overlay.Pause : Overlay.None,1);
            }
            else if (overlay==Overlay.Pause) LeavePause(true);
            else SetOverlay(Overlay.Pause);
        }

        // Process pause before the speech lock, game shortcuts and simulation.
        private bool HandleOverlay(Keyboard k)
        {
            if (k!=null && k.escapeKey.wasPressedThisFrame)
            {
                if (overlay!=Overlay.None) { BackOverlay(); return true; }
                if (run.ReadingOpening && recalling) { DismissOpening(); return true; }
                if (run.Stage!=Stage.Title || FreeSurvey) { PauseGame(); return true; }
            }
            if (overlay==Overlay.None)
            {
                if (k==null || OpeningVisible || Speaking || arriving || lessonOpen || guide) return false;
                if (k.gKey.wasPressedThisFrame) { OpenJournal(); return true; }
                if (k.dKey.wasPressedThisFrame && HasReport) { OpenReport(); return true; }
                return false;
            }
            if (pendingAction!=null)
            {
                var action=pendingAction;
                pendingAction=null;
                action();
                return true;
            }
            if (k==null) return true;
            if (overlay==Overlay.Journal || overlay==Overlay.Report) { BookInput(k); return true; }
            int rows=overlay==Overlay.Settings || overlay==Overlay.Regions ? 6 : overlay==Overlay.Pause ? 4 : 2;
            focusRow=Navigate(k,focusRow,rows);
            if (overlay==Overlay.Settings && focusRow<4)
            {
                int change=k.leftArrowKey.wasPressedThisFrame ? -5 : k.rightArrowKey.wasPressedThisFrame ? 5 : 0;
                if (change!=0)
                {
                    mix[focusRow]=Mathf.Clamp(mix[focusRow]+change,0,100);
                    SaveMix();
                    Effect("UI_Tiklama");
                }
            }
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                PickOverlay(focusRow);
            return true;
        }

        private void PickOverlay(int row)
        {
            Effect("UI_Secim");
            if (overlay==Overlay.Regions)
            {
                if (row==5 || !completed) BackOverlay();
                else
                {
                    SetOverlay(Overlay.None);
                    BeginJourney(row);
                }
                return;
            }
            if (overlay==Overlay.Settings)
            {
                if (row==4) { System.Array.Copy(MixDefaults,mix,mix.Length); SaveMix(); }
                else BackOverlay();
            }
            else if (overlay==Overlay.Pause)
            {
                if (row==0) LeavePause(true);
                else if (row==1) OpenSettings();
                else SetOverlay(row==2 ? Overlay.ConfirmRestart : Overlay.ConfirmExit);
            }
            else if (row==0) BackOverlay();
            else
            {
                bool exit=overlay==Overlay.ConfirmExit;
                LeavePause(false);
                if (exit) Home();
                else if (FreeSurvey) EnterWater(water);
                else if (run.Stage==Stage.Complete) StartRegion();
                else Restart();
            }
        }

        private string AreaName => FreeSurvey ? (AtSea ? "Neriva Körfezi" : "Morna Bataklığı") :
            run.Stage==Stage.Complete ? "Gölet" : Story.region;

        private void DrawOverlay(float width,float height)
        {
            if (overlay==Overlay.Journal || overlay==Overlay.Report) { DrawBook(width,height); return; }
            var saved=GUI.matrix;
            if (!paused) DrawTitle(width,height);
            else if (water!=Water.None) DrawWater(width,height);
            GUI.matrix=saved;
            Box(new Rect(0,0,width,height),new Color(.004f,.048f,.055f,.72f),0);
            modalTitle ??= new GUIStyle(centered) {fontSize=36,wordWrap=false};
            modalText ??= new GUIStyle(centered) {fontSize=20};
            modalSmall ??= new GUIStyle(centered) {fontSize=16,normal={textColor=Mint}};
            modalRow ??= new GUIStyle(centered) {fontSize=21,wordWrap=false};
            sliderName ??= new GUIStyle(modalText) {alignment=TextAnchor.MiddleLeft};
            bool settings=overlay==Overlay.Settings;
            bool regions=overlay==Overlay.Regions;
            bool confirm=overlay==Overlay.ConfirmRestart || overlay==Overlay.ConfirmExit;
            float w=settings ? 648 : 536;
            float h=regions ? 536 : settings ? 486 : confirm ? 324 : 460;
            float x=w/2;
            GUI.matrix*=Matrix4x4.Translate(new Vector3((width-w)/2,(height-h)/2+8,0));
            Box(new Rect(-5,6,w+10,h+4),new Color(0,.03f,.03f,.6f),33);
            Box(new Rect(0,0,w,h),Gold,28);
            Box(new Rect(2,2,w-4,h-4),Pine,26);
            Box(new Rect(x-38,-31,76,76),Gold,38);
            Box(new Rect(x-35,-28,70,70),new Color(.034f,.23f,.202f),35);
            if (regions) Gem(x,7,25,Gold);
            else if (settings)
            {
                for(int i=0;i<3;i++)
                {
                    Box(new Rect(x-16,-5+i*12,32,3),Gold,1);
                    Box(new Rect(x+(i==1?3:-10),-8+i*12,8,9),Cream,3);
                }
            }
            else for(int i=-1;i<=1;i+=2) Box(new Rect(x+i*8-4,-8,8,31),Gold,3);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Gem(x+sign*55,15,6,Gold);
                Gem(x+sign*69,15,3,Gold);
            }
            if (regions)
            {
                GUI.Label(new Rect(0,51,w,48),"Bölge Seç",modalTitle);
                GUI.Label(new Rect(0,101,w,30),"Yolculuğa nereden başlamak istersin?",modalSmall);
                for (int i=0;i<5;i++)
                    MenuRow(i,new Rect(50,144+i*62,w-100,54),i<3 ? Events[i*3].region :
                        i==3 ? "Gölet Son Görevi" : "Besin Eşleştirme");
                MenuRow(5,new Rect(120,462,w-240,50),"Geri dön  [Esc]");
            }
            else if (settings) DrawSettings();
            else if (confirm)
            {
                bool exit=overlay==Overlay.ConfirmExit;
                GUI.Label(new Rect(0,58,w,52),exit ? "Ana menüye dönülsün mü?" : "Yeniden başlansın mı?",modalTitle);
                GUI.Label(new Rect(34,111,w-68,52),exit || run.Stage==Stage.Complete ?
                    "Bu oyundaki ilerlemen kaybolacak." : "Bu bölgeye ilk gözlemden başlayacaksın.",modalText);
                MenuRow(0,new Rect(55,174,w-110,54),"Vazgeç");
                MenuRow(1,new Rect(55,238,w-110,54),exit ? "Ana menüye dön" : "Yeniden başla");
            }
            else
            {
                GUI.Label(new Rect(0,52,w,48),"Oyun duraklatıldı",modalTitle);
                string context=AreaName;
                if (FreeSurvey) context+="    /    Besin eşleştirme";
                else if (run.Stage!=Stage.Complete) context+="    /    Olay "+Story.number+" / 3";
                GUI.Label(new Rect(0,100,w,30),context,modalSmall);
                MenuRow(0,new Rect(55,146,w-110,54),"Devam et");
                MenuRow(1,new Rect(55,213,w-110,54),"Ayarlar");
                MenuRow(2,new Rect(55,280,w-110,54),run.Stage==Stage.Complete ? "Oyunu yeniden başlat" : "Bölgeyi yeniden başlat");
                MenuRow(3,new Rect(55,347,w-110,54),"Ana menüye dön");
                GUI.Label(new Rect(0,410,w,36),ShowKeys ? "Esc ile oyuna dön" : "Devam etmek için ilk satıra dokun",modalSmall);
            }
            GUI.matrix=saved;
        }

        private void MenuRow(int index,Rect area,string label)
        {
            var e=Event.current;
            bool hover=area.Contains(e.mousePosition);
            if (hover && (e.type==EventType.MouseMove || e.type==EventType.MouseDown)) focusRow=index;
            if (Tapped(area) && pendingAction==null)
                pendingAction=()=>PickOverlay(index);
            bool selected=index==focusRow;
            Box(area,selected ? Gold : new Color(.103f,.286f,.249f),14);
            modalRow.normal.textColor=selected ? Ink : Cream;
            GUI.Label(area,Hint(label),modalRow);
            if (selected)
            {
                Gem(area.x+20,area.center.y,6,Ink);
                Gem(area.xMax-20,area.center.y,6,Ink);
            }
        }

        private void DrawSettings()
        {
            GUI.Label(new Rect(0,53,648,44),"Ses ayarları",modalTitle);
            for (int i=0;i<mix.Length;i++)
            {
                float y=137+60*i;
                var row=new Rect(34,y-26,580,52);
                if (row.Contains(Event.current.mousePosition) && Event.current.type==EventType.MouseDown) focusRow=i;
                bool active=focusRow==i;
                Box(row,active ? new Color(.095f,.30f,.25f) : new Color(.04f,.20f,.18f),12);
                GUI.Label(new Rect(53,y-18,135,36),MixNames[i],sliderName);
                var bar=new Rect(191,y-26,330,52);
                TouchSlider(i,bar);
                int control=GUIUtility.GetControlID(FocusType.Passive);
                var e=Event.current;
                if (e.type==EventType.MouseDown && e.button==0 && bar.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl=control;
                    focusRow=i;
                }
                if (GUIUtility.hotControl==control && (e.type==EventType.MouseDrag || e.type==EventType.MouseUp || e.type==EventType.MouseDown))
                {
                    mix[i]=Mathf.RoundToInt(100*Mathf.InverseLerp(bar.x+9,bar.xMax-9,e.mousePosition.x));
                    if (e.type==EventType.MouseUp) { GUIUtility.hotControl=0; SaveMix(); Effect("UI_Tiklama"); }
                    e.Use();
                }
                float fill=(bar.width-18)*mix[i]*.01f;
                Box(new Rect(bar.x+9,y-4,bar.width-18,8),Ink,4);
                if (fill>0) Box(new Rect(bar.x+9,y-4,fill,8),active ? Gold : Mint,4);
                Box(new Rect(bar.x+fill-1,y-10,20,20),active ? Gold : Cream,10);
                GUI.Label(new Rect(530,y-17,75,34),"%"+mix[i],modalText);
            }
            GUI.Label(new Rect(0,350,648,32),"Ses düzeyleri otomatik kaydedilir.",modalSmall);
            MenuRow(4,new Rect(34,398,283,55),"Varsayılana dön");
            MenuRow(5,new Rect(331,398,283,55),"Geri dön   [Esc]");
        }
    }
}
