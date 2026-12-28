using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private Texture2D lily;

        // Each frog owns two pads. The pad centres double as foot anchors.
        private readonly struct PadPair
        {
            public readonly Vector2 a, b;
            public PadPair(float x, float y, float tx, float ty)
            {
                a = new Vector2(x,y);
                b = new Vector2(tx,ty);
            }
        }

        private static readonly PadPair[] Paths =
        {
            new(510,433,667,421), new(754,482,925,516), new(444,493,574,516),
            new(809,433,919,424), new(330,482,197,505), new(1004,451,886,470),
            new(351,419,429,454), new(650,512,783,529), new(552,470,659,463)
        };

        private void Pad(Vector2 center, float width)
        {
            // The bitmap includes transparent top and bottom margins.
            GUI.DrawTextureWithTexCoords(new Rect(center.x-width/2,center.y-10,width,21),lily,
                new Rect(.04f,.206f,.916f,.51f));
        }

        private void DrawLilyHops(float t, int count, bool hunting)
        {
            if (!lily) lily = Resources.Load<Texture2D>("Habitat/Lily");
            int leaves = FreeSurvey ? count : Mathf.Max(count, Story.initial.frogs);
            for (int i=0; i<leaves; ++i)
            {
                float w = Paths[i].a.y < 450 ? 78 : 91;
                Pad(Paths[i].a,w);
                Pad(Paths[i].b,w);
            }
            bool departing=Healing && run.Index==8;
            int visible=departing ? observed.frogs : count;
            for (int i=0; i<visible; ++i)
            {
                var pair = Paths[i];
                float duration = HopPeriod + .19f*(i%4);
                float clock = Mathf.Repeat(t + i*.83f, 2*duration);
                bool back = clock >= duration;
                float elapsed = back ? clock-duration : clock;
                float progress = Mathf.Clamp01((elapsed-duration+.56f)/.56f);
                var from = back ? pair.b : pair.a;
                var to = back ? pair.a : pair.b;
                float width = pair.a.y < 450 ? 62 : 72;
                Vector2 feet = Vector2.Lerp(from,to,progress);
                float lift = 4*progress*(1-progress)*(48 + 6*(i%3));
                if (hunting && i==3)
                {
                    Vector2 prey = (pair.a+pair.b)*.5f;
                    Animal(Life.Dragonfly,prey.x+19*Mathf.Sin(2*t),prey.y-99+6*Mathf.Cos(4*t),57);
                }
                // Keep foot contact and the arc continuous while the limb poses are held.
                float step = Mathf.Floor(elapsed*meadow.AnimationFPS)/meadow.AnimationFPS;
                int pose = progress<=0 ? 0 : step>duration-.22f ? 2 : 1;
                float bend = step<.17f || (progress==0 && step>duration-.8f) ? -.16f :
                    pose==1 ? .08f : .02f*Mathf.Sin(step*4);
                if (departing && i>=run.Choice.settled.frogs)
                {
                    float start=.06f+.11f*(visible-1-i);
                    float dive=Ease(start,start+.2f);
                    if(dive>0)
                    {
                        float wave=Ease(start+.08f,start+.35f);
                        Ring(feet.x,feet.y+5,wave*136,1-wave);
                        if(dive>=1) continue;
                        lift+=Mathf.Sin(dive*Mathf.PI)*34;
                        width*=1-dive;
                        pose=2;
                    }
                }
                float k = width/275;
                Rect cell = Swimming[6+pose];
                float w = cell.width*k*(1-bend*.42f*meadow.Exaggeration);
                float h = cell.height*k*(1+bend*meadow.Exaggeration);
                var frog=new Rect(feet.x-w*.5f,feet.y-lift-h+1,w,h);
                GUI.DrawTextureWithTexCoords(frog,wildMotion,CellUV(cell,to.x<from.x));
                Consider(Subject.Frog,frog);
                if (elapsed < .27f && t > .27f) Ripple(from.x,from.y+12,40+elapsed*180);
            }
        }
    }
}
