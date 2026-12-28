using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private const float ArrivalDuration=2.45f;
        private bool arriving;
        private float arrivalTime;
        private GUIStyle regionName,regionIndex,regionTagline;
        private Texture2D hills;

        private void BeginArrival()
        {
            arriving=true;
            arrivalTime=0;
            pendingAction=null;
        }

        private void TickArrival(Keyboard k)
        {
            arrivalTime+=Time.deltaTime;
            bool skip=k!=null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                k.spaceKey.wasPressedThisFrame);
            if ((Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame) ||
                Touchscreen.current?.primaryTouch.press.wasPressedThisFrame==true) skip=true;
            if (arrivalTime<ArrivalDuration && !(skip && arrivalTime>.16f)) return;
            arriving=false;
            fadeUntil=Time.time+(skip ? .08f : .25f);
            if (!FreeSurvey && run.Stage==Stage.Explore) BeginOpening();
        }

        private void DrawArrival(float width,float height)
        {
            bool pond=run.Stage==Stage.Complete;
            int area=pond ? 3 : water==Water.None ? 0 : AtSea ? 1 : 2;
            string line=pond ? "Son halkayı sen tamamla." :
                area==0 ? "Otların arasında kim saklanıyor?" :
                area==1 ? "Dalgaların altında bir orman var." : "Sazlıkların sesini dinle.";
            if (!hills && water==Water.None)
            {
                var backdrop=meadow.grass.parent.Find("Tepeler");
                hills=backdrop ? backdrop.GetComponent<SpriteRenderer>().sprite.texture : cover;
            }
            Texture2D picture=water==Water.None ? hills : landscape;
            float t=arrivalTime/ArrivalDuration;
            float appear=Mathf.SmoothStep(0,1,arrivalTime/.36f);
            float leave=Mathf.SmoothStep(0,1,(arrivalTime-ArrivalDuration+.32f)/.32f);
            float center=width*.5f, y=height*.5f+24*(1-appear)-12*leave;
            var frame=new Rect(0,0,width,height);
            float zoom=1.12f-.11f*Mathf.SmoothStep(0,1,t);
            GUI.DrawTexture(new Rect(center*(1-zoom),height*(1-zoom)*.5f,width*zoom,height*zoom),
                picture,ScaleMode.ScaleAndCrop);
            Box(frame,new Color(.002f,.058f,.076f,area==0 || pond ? .64f : .47f),0);
            // The three terrain colours echo the meadow, deep water and marsh.
            Color accent=area==1 ? new Color(.49f,.97f,.96f) : area==2 ? new Color(.76f,.97f,.63f) : Gold;
            for(int i=0;i<46;i++)
            {
                float u=Mathf.Repeat(i*.427f+arrivalTime*.14f,1);
                float px=(i*.618f%1)*width+14*Mathf.Sin(i+u*5);
                if (Mathf.Abs(px-center)<300 && Mathf.Abs(u-.5f)<.22f) continue;
                Color c=accent;
                c.a=.65f*Mathf.Sin(u*Mathf.PI);
                float d=3+i%5;
                if (AtSea) GUI.DrawTexture(new Rect(px,height*(1-u),d,d),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,c,1.2f,d/2);
                else Gem(px,height*(1-u),d*.7f,c);
            }
            float bars=height*.095f*appear;
            Box(new Rect(0,0,width,bars),Pine,0);
            Box(new Rect(0,height-bars,width,bars),Pine,0);
            regionName ??= new GUIStyle(centered) {fontSize=69,wordWrap=false};
            regionIndex ??= new GUIStyle(centered) {fontSize=19,wordWrap=false};
            regionTagline ??= new GUIStyle(centered) {fontSize=26,wordWrap=false};
            regionIndex.normal.textColor=accent;
            string badge=pond ? "SON GÖREV" : FreeSurvey ? "BONUS KEŞİF" : "BÖLGE  0"+(area+1);
            GUI.Label(new Rect(0,y-124,width,40),badge,regionIndex);
            float lineWidth=142*appear;
            for(int sign=-1;sign<=1;sign+=2)
            {
                Gem(center+sign*104,y-104,8,accent);
                Box(new Rect(center+(sign==1 ? 118 : -118-lineWidth),y-105,lineWidth,2),accent,0);
            }
            regionName.normal.textColor=new Color(.002f,.06f,.054f);
            GUI.Label(new Rect(0,y-77,width,100),AreaName,regionName);
            regionName.normal.textColor=Cream;
            GUI.Label(new Rect(0,y-81,width,100),AreaName,regionName);
            GUI.Label(new Rect(0,y+26,width,50),line,regionTagline);
            for(int i=0;i<3;i++)
            {
                float x=center+(i-1)*74;
                if(i<2) Box(new Rect(x+12,y+112,50,2),i<area ? accent : new Color(1,1,1,.35f),0);
                Gem(x,y+113,i==area ? 20 : 11,i<=area ? accent : Cream);
                if (i>=area) Gem(x,y+113,i==area ? 10 : 6,Pine);
            }
            GUI.Label(new Rect(width-211,height-49,193,39),Hint("Geç   [Boşluk]"),centered);
            Box(frame,new Color(.008f,.073f,.07f,Mathf.Max(1-appear,leave)),0);
        }
    }
}
