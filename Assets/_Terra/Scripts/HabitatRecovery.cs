using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private Texture2D sunbeam, waterRing;
        private bool recoverySoundPending;

        private void TickRecoverySound()
        {
            if (!recoverySoundPending || !Healing) return;
            // Let the correct-choice cue finish before the second phase.
            if (Progress<.38f || (effects && effects.isPlaying)) return;
            recoverySoundPending=false;
            PlayDetail(water==Water.None ? Detail.Breeze : Detail.Wave);
        }
        private bool Healing => run.Stage==Stage.Transition && run.Choice.correct;
        private float Ease(float start,float stop) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,stop,Progress));
        private float Glow => Ease(.03f,.46f)*(1-Ease(.78f,1));
        private float HabitatLevel(int start,int stop) => Mathf.Lerp(start,stop,Ease(0,.74f));
        private float Sprout(int i,int first,int end)
        {
            float offset=.4f*(i-first)/Mathf.Max(1,end-first);
            return Ease(.14f+offset,.56f+offset);
        }

        private static readonly (string action,string change)[] Restoration =
        {
            ("Kızıl tilkiler çayıra dönüyor.","Tavşanlar dengeleniyor, otlar yeniden filizleniyor."),
            ("Dere yatağı açılıyor, su çayıra ulaşıyor.","Kıyılar yeşeriyor, tavşanlar otlamaya dönüyor."),
            ("Bazı tilkiler komşu vadiye geçiyor.","Tavşanlar çalılıklardan çıkıp çayıra yayılıyor."),
            ("Samurlar yeniden körfeze yerleşiyor.","Kestaneler azalıyor, kelp ormanı büyüyor."),
            ("Kum çekiliyor, kayalar açığa çıkıyor.","Genç kelpler kayalara tutunarak büyüyor."),
            ("Kayalık geçit açılıyor, orkalar uzaklaşıyor.","Samurlar sığ kovuklara sığınıyor."),
            ("Sazlar kıyı boyunca büyüyor.","Yusufçuklar avlandıkça sivrisinekler azalıyor."),
            ("Yüzey örtüsü açılıyor, suya ışık ulaşıyor.","Yeni sazların arasına kurbağalar yerleşiyor."),
            ("Bazı kurbağalar komşu sulak alana geçiyor.","Sazların üzerinde yeniden yusufçuklar uçuyor.")
        };

        private void DrawRecoveryCaption(float width,float height)
        {
            var line=Restoration[run.Index];
            float t=Progress,x=width/2,y=height-58;
            var area=new Rect(x-303,y-29,606,58);
            Box(area,Panel,24);
            Gem(x-273,y,13,Gold);
            Gem(x+273,y,13,Gold);
            GUI.Label(new Rect(x-261,y-26,522,44),t<.46f ? line.action : line.change,centered);
            Box(new Rect(x-208,y+18,416,3),Jade,2);
            Box(new Rect(x-208,y+18,416*t,3),Gold,2);
            Gem(x-208+416*t,y+19,7,Cream);
        }

        // All light, growth and ripples share the paused story clock. No simulation writes here.
        private string firstChange,secondChange;

        private float PrepareConsequence()
        {
            string story=PanelText(run.Choice.sceneChange).Trim();
            int split=0;
            for(int i=1;i<story.Length-1;i++)
            {
                if (!char.IsWhiteSpace(story[i]) || ".!?…".IndexOf(story[i-1])<0) continue;
                if (split==0 || Mathf.Abs(2*i-story.Length)<Mathf.Abs(2*split-story.Length)) split=i;
            }
            firstChange=split>0 ? story.Substring(0,split) : story;
            secondChange=split>0 ? story.Substring(split).TrimStart() : firstChange;
            int longest=Mathf.Max(firstChange.Length,secondChange.Length);
            return Mathf.Max(run.TransitionSeconds,(split>0 ? 2f : 1f)*(.55f+longest/23f));
        }

        private void DrawClouds(float width,float height)
        {
            if (Event.current.type!=EventType.Repaint) return;
            EnsureLightTexture();
            float dim=Ease(0,.23f)*(1-.65f*Ease(.84f,1));
            Box(new Rect(0,0,width,height),new Color(.23f,.27f,.33f,.18f*dim),0);
            var previous=GUI.color;
            GUI.color=new Color(.14f,.185f,.24f,.33f*dim);
            for(int i=-1;i<=2;i++)
            {
                float x=width*(i*.47f-.34f+.32f*Progress);
                GUI.DrawTexture(new Rect(x,-height*.12f,width*1.08f,height*1.15f),sunbeam);
            }
            GUI.color=previous;
        }

        private void DrawConsequence(float width,float height)
        {
            float t=Progress;
            string text=t<.5f ? firstChange : secondChange;
            float w=Mathf.Min(width-52,892);
            float h=Mathf.Max(72,centered.CalcHeight(new GUIContent(text),w-90)+36);
            float x=(width-w)/2,y=height-h-17;
            Color amber=new(1,.69f,.47f);
            Box(new Rect(x,y,w,h),Panel,20);
            Gem(x+24,y+h*.45f,11,amber);
            Gem(x+w-24,y+h*.45f,11,amber);
            GUI.Label(new Rect(x+45,y+7,w-90,h-29),text,centered);
            Box(new Rect(x+47,y+h-15,w-94,3),Jade,2);
            Box(new Rect(x+47,y+h-15,(w-94)*t,3),amber,2);
            if (firstChange!=secondChange) Gem(width*.5f,y+h-14,7,Cream);
        }

        private void EnsureLightTexture()
        {
            if (!sunbeam)
            {
                sunbeam=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                for(int y=0;y<64;y++)
                for(int x=0;x<64;x++)
                {
                    float v=y/63f;
                    float u=Mathf.Abs((x-31.5f)/32)/(.99f-.68f*v);
                    float a=Mathf.SmoothStep(1,0,u)*Mathf.SmoothStep(0,1,v);
                    sunbeam.SetPixel(x,y,new Color(1,1,1,a));
                }
                sunbeam.Apply(false,true);
            }
        }

        private void DrawSunlight(float width,float height,bool blue)
        {
            if (Event.current.type!=EventType.Repaint) return;
            EnsureLightTexture();
            var old=GUI.matrix;
            var color=GUI.color;
            var hue=blue ? new Color(.48f,1,.99f) : new Color(1,.92f,.53f);
            float alpha=Glow;
            Box(new Rect(0,0,width,height),new Color(hue.r,hue.g,hue.b,.065f*alpha),0);
            for(int i=0;i<8;i++)
            {
                float x=width*(.12f+.146f*i+.064f*Mathf.Sin(Progress*4+i));
                Tilt(18+6*Mathf.Sin(i+Progress*2),new Vector2(x,0));
                hue.a=alpha*(.25f+.09f*Mathf.Cos(i*2));
                GUI.color=hue;
                float w=width*(.13f+.07f*(i%3));
                GUI.DrawTexture(new Rect(x-w/2,-14,w,height*.98f),sunbeam);
                GUI.matrix=old;
            }
            GUI.color=color;
        }

        private static void Glint(float x,float y,float size,float alpha)
        {
            var light=new Color(1,1,.84f,alpha);
            Box(new Rect(x-size*1.7f,y-size*1.7f,size*3.4f,size*3.4f),new Color(1,.87f,.37f,alpha*.14f),size*2);
            Box(new Rect(x-size,y-1,2*size,2),light,1);
            Box(new Rect(x-1,y-size,2,2*size),light,1);
        }

        private void DrawMeadowRecovery(float width,float height)
        {
            if (Event.current.type!=EventType.Repaint) return;
            DrawSunlight(width,height,false);
            float t=Progress;
            float glow=Glow;
            var camera=meadow.sceneCamera;
            Vector2 Point(Vector3 position)
            {
                Vector3 p=camera.WorldToViewportPoint(position);
                return new Vector2(width*p.x,height*(1-p.y));
            }
            if(run.Index==1)
            {
                for(int i=0;i<17;i++)
                {
                    float u=Mathf.Repeat(t*3+i*.173f,1);
                    Vector2 p=Point(new Vector3(4.43f+(.32f+.85f*u)*Mathf.Sin(i*14+4*u),-1.1f-u*1.85f,0));
                    Glint(p.x,p.y,2+4*u,glow);
                }
            }
            int goal=run.Choice.settled.grass;
            for(int i=0;i<Mathf.Min(goal,meadow.grass.childCount);i++)
            {
                var tuft=meadow.grass.GetChild(i);
                var point=Point(tuft.position);
                float phase=.16f+.42f*Mathf.Clamp01(point.x/width);
                float k=Ease(phase,phase+.33f);
                if(k<=0) continue;
                // Preview growth on bare patches until the real meadow settles.
                if(!tuft.gameObject.activeSelf)
                {
                    float size=meadowIcons[0].bounds.size.x*tuft.lossyScale.x*height/(2*camera.orthographicSize);
                    Specimen(0,point.x,point.y-size*.19f*k,size*k);
                }
                float age=Mathf.Repeat(3*t+i*.37f,1);
                float x=point.x+16*Mathf.Sin(age*4+i), y=point.y-14-age*109;
                Glint(x,y,3+4*age,glow*Mathf.Sin(age*Mathf.PI));
                if (i%2==0) continue;
                float bloom=k*(1-Ease(.82f,1));
                for(int j=0;j<5;j++)
                {
                    float angle=j*1.257f;
                    float radius=bloom*5;
                    Box(new Rect(point.x+radius*Mathf.Cos(angle)-radius*.65f,
                        point.y-15+radius*Mathf.Sin(angle)-radius*.65f,radius*1.3f,radius*1.3f),Cream,radius);
                }
                Box(new Rect(point.x-3*bloom,point.y-15-3*bloom,6*bloom,6*bloom),Gold,3);
            }
        }

        private void Ring(float x,float y,float width,float alpha)
        {
            if (Event.current.type!=EventType.Repaint || width<1 || alpha<=0) return;
            if (!waterRing)
            {
                waterRing=new Texture2D(128,32,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                for(int v=0;v<32;v++)
                for(int u=0;u<128;u++)
                {
                    float r=new Vector2((u-63.5f)/62,(v-15.5f)/15).magnitude;
                    waterRing.SetPixel(u,v,new Color(.76f,1,.93f,Mathf.Clamp01(1-Mathf.Abs(r-.90f)*10)));
                }
                waterRing.Apply(false,true);
            }
            var previous=GUI.color;
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTexture(new Rect(x-width/2,y-width/9,width,width/4.5f),waterRing);
            GUI.color=previous;
        }

        private void DrawWaterRecovery()
        {
            if (Event.current.type!=EventType.Repaint) return;
            float t=Progress, glow=Glow;
            for(int i=0;i<45;i++)
            {
                float u=Mathf.Repeat(1.85f*t+i*.38197f,1);
                float x=91+(i*257)%967+19*Mathf.Sin(i+u*7);
                float a=glow*Mathf.Sin(u*Mathf.PI);
                if(AtSea)
                {
                    if (run.Index==5 && i%2==0) x=207+83*Mathf.Sin(i+u*4);
                    float y=480-u*347;
                    float r=2+(i%6)*.97f;
                    GUI.DrawTexture(new Rect(x-r,y-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,
                        true,0,new Color(.73f,1,1,a*.77f),1.3f,r);
                    Box(new Rect(x-r*.59f,y-r*.72f,2,2),new Color(1,1,1,a),1);
                    if (run.Index==4)
                    {
                        float dust=Mathf.Repeat(t*2+i*.12f,1);
                        Box(new Rect(x+dust*115,460-70*dust,7,4),new Color(.99f,.86f,.55f,a*(1-t)),3);
                    }
                }
                else if(i%3==0)
                {
                    float w=104*u+8;
                    Ring(Mathf.Max(324,x),422+i%7*14,w,a*.8f);
                }
                else Glint(x,419-u*185,2+i%5,a);
            }
        }
    }
}
