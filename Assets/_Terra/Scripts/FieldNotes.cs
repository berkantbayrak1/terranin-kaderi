using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private enum Subject { Grass,Rabbit,Fox,Stream,Bush,Orca,Otter,Urchin,Kelp,Frog,
            Dragonfly,Mosquito,Sand,Cave,Reed,Cover }
        private static readonly string[] Notes =
        {
            "Ot   •   Tavşanlar genç sürgünleri yiyor.",
            "Tavşan   •   Otlanırken tilkilere dikkat eder.",
            "Kızıl tilki   •   Çayırda tavşan avlar.",
            "Dere   •   Taş ve dallar suyun akışını yavaşlatıyor.",
            "Çalılık   •   Tavşanlar burada saklanabilir.",
            "Orka   •   Açık suda samurları avlayabilir.",
            "Deniz samuru   •   Deniz kestaneleriyle beslenir.",
            "Deniz kestanesi   •   Kayalıklarda kelp yer.",
            "Kelp   •   Genç kelpler sert kayalara tutunur.",
            "Kurbağa   •   Yaprakta bekleyip böcek avlar.",
            "Yusufçuk   •   Suyun üzerinde sivrisinek avlar.",
            "Sivrisinek   •   Kurbağa ve yusufçuklara besin olur.",
            "Kum   •   Kelplerin tutunacağı kayaları örtmüş.",
            "Kovuk   •   Taşlar samurların geçişini engelliyor.",
            "Sazlık   •   Yusufçuklar saz saplarında dinlenir.",
            "Yüzey örtüsü   •   Suya ulaşan ışığı azaltır."
        };

        private GUIStyle microLabel;
        private bool sampling, touchNote;
        private Vector2 samplePoint,noteAnchor;
        private float bestDistance,noteUntil;
        private string note;
        private SpriteRenderer[][] fieldSprites;

        private void BeginNotes(float height)
        {
            sampling=false;
            if (Event.current.type!=EventType.Repaint || run.Stage!=Stage.Explore ||
                Speaking || overlay!=Overlay.None || arriving || speechEndFrame==Time.frameCount) return;
            touchNote=fingerUp;
            if (!touchNote && lastWasTouch) return;
            samplePoint=touchNote ? LocalPoint(lastPoint) : Event.current.mousePosition;
            note=null;
            if (samplePoint.y<135 || samplePoint.y>height-80) return;
            sampling=true;
            bestDistance=float.PositiveInfinity;
        }

        private void Consider(Subject id,Rect target,float priority=0)
        {
            if (!sampling) return;
            var delta=samplePoint-target.center;
            float extra=touchNote ? 14 : 3;
            float dx=delta.x/(target.width*.5f+extra),dy=delta.y/(target.height*.5f+extra);
            float rank=dx*dx+dy*dy+priority;
            if (Mathf.Abs(dx)>1 || Mathf.Abs(dy)>1 || rank>=bestDistance) return;
            bestDistance=rank;
            noteAnchor=samplePoint;
            note=id==Subject.Stream && run.Population.flow>50 ?
                "Dere   •   Su çayırdaki otlara ulaşıyor." : Notes[(int)id];
            noteUntil=Time.time+(touchNote ? 1.95f : .08f);
        }

        private void DrawNote(float width,float height)
        {
            sampling=false;
            if (Event.current.type!=EventType.Repaint || note==null || noteUntil<Time.time ||
                Speaking || overlay!=Overlay.None || arriving || run.Stage!=Stage.Explore) return;
            microLabel ??= new GUIStyle(centered){fontSize=17};
            var content=new GUIContent(note);
            float w=Mathf.Min(width-32,microLabel.CalcSize(content).x+46);
            float h=Mathf.Max(43,microLabel.CalcHeight(content,w-32)+13);
            float top=water==Water.None && (Time.time<hungerNoticeEnds || run.Population.grass==0) ? 188 : 140;
            float x=Mathf.Clamp(noteAnchor.x-w/2,16,width-w-16);
            float y=noteAnchor.y-h-29;
            if (y<top) y=noteAnchor.y+29;
            y=Mathf.Clamp(y,top,height-83-h);
            Box(new Rect(x,y+3,w,h),new Color(0,.05f,.04f,.32f),15);
            Box(new Rect(x,y,w,h),Gold,15);
            Box(new Rect(x+1.5f,y+1.5f,w-3,h-3),Pine,14);
            GUI.Label(new Rect(x+15,y,w-30,h),content,microLabel);
        }

        private void DrawMeadowField(float width,float height)
        {
            var camera=meadow.sceneCamera;
            Vector2 Point(Vector3 world)
            {
                var v=camera.WorldToViewportPoint(world);
                return new Vector2(width*v.x,height*(1-v.y));
            }
            Vector2 lamp=Point(meadow.lookout.position);
            Vector2 beaconPoint=Point(meadow.beacon.position);
            if(Event.current.type==EventType.Repaint)
            {
                float time=Time.time;
                for(int i=0;i<28;i++)
                {
                    float u=Mathf.Repeat(time*(.035f+i%5*.006f)+i*.38197f,1);
                    float x=width*u;
                    float y=height*(.26f+.40f*Mathf.Repeat(i*.618f,1))+
                        12*Mathf.Sin(time*.84f+i)+13*Mathf.Cos(u*12+i);
                    float a=Mathf.Sin(u*Mathf.PI)*(.45f+.24f*Mathf.Sin(2*time+i));
                    float r=1.5f+i%3*.52f;
                    Box(new Rect(x-2*r,y-2*r,4*r,4*r),new Color(1,.88f,.45f,a*.22f),2*r);
                    Box(new Rect(x-r,y-r,2*r,2*r),new Color(1,.99f,.71f,a),r);
                }
            }
            if(Speaking || speechEndFrame==Time.frameCount) return;
            BeginNotes(height);
            if(sampling)
            {
                fieldSprites ??=new[] { meadow.grass.GetComponentsInChildren<SpriteRenderer>(true),
                    meadow.rabbits.GetComponentsInChildren<SpriteRenderer>(true),
                    meadow.foxes.GetComponentsInChildren<SpriteRenderer>(true) };
                float pixels=height/(2*camera.orthographicSize);
                for(int group=0;group<fieldSprites.Length;group++)
                {
                    foreach(var sprite in fieldSprites[group])
                    {
                        if(!sprite.isVisible || !sprite.enabled || sprite.transform.parent!=
                            (group==0 ? meadow.grass : group==1 ? meadow.rabbits : meadow.foxes)) continue;
                        var bounds=sprite.bounds;
                        Vector2 size=(Vector2)bounds.size*pixels;
                        var c=Point(bounds.center);
                        if (group!=0)
                        {
                            float scale=sprite.transform.lossyScale.x;
                            size=Vector2.Min(size,new Vector2(group==1 ? 1.18f : 2.1f,group==1 ? .91f : 1.42f)*pixels*scale);
                            c=Point(sprite.transform.position)-Vector2.up*(size.y*.45f);
                        }
                        Consider((Subject)group,new Rect(c-size*.5f,size),group==0 ? 1 : 0);
                    }
                }
                var river=meadow.River;
                if (river!=null && river.Active)
                {
                    var bank=Point(new Vector3(MeadowRiver.LeftBank+river.Offset,-.94f,0));
                    Consider(Subject.Stream,new Rect(bank.x,bank.y,3.05f*pixels,2.88f*pixels),3);
                    for(int i=0;i<3;i++)
                    {
                        var b=river.Shrub(i).bounds;
                        Consider(Subject.Bush,Rect.MinMaxRect(Point(b.min).x,Point(b.max).y,Point(b.max).x,Point(b.min).y),2);
                    }
                }
            }
            DrawNote(width,height);
            Vector2 click=fingerUp ? LocalPoint(lastPoint) : Event.current.mousePosition;
            if (Tapped(new Rect(0,135,width,height-215)))
            {
                bool onLight=Vector2.Distance(click,lamp)<50 || Vector2.Distance(click,beaconPoint)<52;
                walkToLight=onLight;
                if (onLight) walkTarget=null;
                else walkTarget=meadow.LimitX(camera.ViewportToWorldPoint(new Vector3(click.x/width,
                    1-click.y/height,-camera.transform.position.z)).x);
            }
        }
    }
}
