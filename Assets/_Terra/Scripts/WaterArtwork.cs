using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        // Pixel bounds on the 1254 x 1254 transparent atlas, measured from the top.
        private static readonly Rect[] Frames =
        {
            new(35, 106, 365, 213), new(454, 152, 356, 151), new(910, 108, 278, 231),
            new(90, 425, 260, 371), new(478, 532, 301, 220), new(915, 503, 268, 199),
            new(114, 950, 233, 173), new(427, 948, 400, 168)
        };
        private const float FieldWidth = 1111f;
        private static readonly Color Surface = new(.035f, .125f, .15f, .93f);
        private static readonly Color Foam = new(.75f, 1f, .96f, .68f);

        private Texture2D wildMotion;
        private static readonly Rect[] Swimming = {
            new(49,62,354,226), new(437,62,379,226), new(847,62,352,226),
            new(58,337,350,264), new(428,337,390,264), new(873,337,338,264),
            new(85,681,262,203), new(418,629,419,232), new(901,687,303,208),
            new(62,931,285,253), new(462,929,332,253), new(870,919,311,300)
        };

        private static Rect CellUV(Rect b,bool flip) => new Rect((flip ? b.xMax : b.x)/1254,
            1-b.yMax/1254,(flip ? -b.width : b.width)/1254,b.height/1254);

        private void Animal(Life kind, float x, float y, float size, bool flip = false)
        {
            int step = Mathf.FloorToInt(waterTime*meadow.AnimationFPS);
            int cycle = (step+(int)size)%4;
            int offset = kind==Life.Orca ? 0 : kind==Life.Otter ? 3 : kind==Life.Dragonfly ? 9 : -1;
            bool animate = offset>=0 && (!FreeSurvey || survey==Survey.Explore);
            Rect b = animate ? Swimming[offset+(cycle==3 ? 1 : cycle)] : Frames[(int)kind];
            Rect uv = CellUV(b,flip);
            float h = size*b.height/(animate ? Swimming[offset].width : b.width);
            var saved = GUI.matrix;
            float beat = Mathf.Sin(step*Mathf.PI/2 + size);
            float punch = meadow.Exaggeration * beat;
            if (kind==Life.Orca || kind==Life.Otter)
            {
                Tilt(punch*(flip ? -1 : 1)*(kind==Life.Orca ? 4 : 8), new Vector2(x,y));
            }
            else if (kind==Life.Dragonfly || kind==Life.Mosquito)
            {
                h *= 1 + .17f * punch;
                Tilt(9*punch,new Vector2(x,y));
            }
            var rect=new Rect(x-size/2,y-h/2,size,h);
            GUI.DrawTextureWithTexCoords(rect,animate ? wildMotion : atlas,uv);
            if (kind!=Life.Diver) Consider(Subject.Orca+(int)kind,rect,kind==Life.Kelp ? 1 : 0);
            GUI.matrix = saved;
        }

        private static void Ripple(float x, float y, float w)
        {
            Box(new Rect(x-w/2, y, w, 2), Foam, 1);
            Box(new Rect(x-w/3, y+5, w*.44f, 1), Foam, 1);
        }

        // Approach the prey, rest briefly at contact, then leave it visible for another look.
        private void ObservePair(Life prey, Life consumer, Vector2 target, float preyWidth,
            float consumerWidth, Vector2 offset)
        {
            float phase = Mathf.Repeat(waterTime, 6) / 6;
            float approach = Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Abs(phase-.5f)*2.5f-.18f));
            Vector2 actor = target + offset * (.26f + approach*.74f);
            Animal(prey, target.x, target.y + 2 * Mathf.Sin(waterTime*3), preyWidth, offset.x < 0);
            Animal(consumer, actor.x, actor.y, consumerWidth, (offset.x>0) == (phase<=.57f));
            if (approach < .04f) Ripple(target.x,target.y+preyWidth*.46f,40);
        }

        private void DrawSea()
        {
            float t = waterTime;
            if (!FreeSurvey) DrawBayState(t);
            else DrawBaySurvey(t);
            DrawDiver(t);
        }

        private void DrawBaySurvey(float t)
        {
            for (int i = 0; i < 11; i++)
            {
                float x = 135 + i*91 + 22*Mathf.Sin(i*5);
                float w = 46 + (i*17)%48;
                Animal(Life.Kelp, x, 486 - .7f*w, w, i%2 == 1);
                if (i%3 != 0) Animal(Life.Urchin, x + 39, 477 + 11*Mathf.Sin(i), 38);
            }
            for (int i = 0; i < (station==2 ? 1 : 2); i++)
            {
                float phase = t*.33f + 1.5f + 3.1f*i;
                Animal(Life.Orca, 645 + 332*Mathf.Sin(phase), 202 + 46*i + 18*Mathf.Sin(phase*2),
                    158 + i*37, Mathf.Cos(phase)<0);
            }
            for (int i = 0; i < (station==0 ? 3 : 2); i++)
            {
                float phase = t*.56f + 2.1f*i;
                Animal(Life.Otter, 640 + 356*Mathf.Sin(phase), 302 + 41*i + 24*Mathf.Cos(phase*3),
                    93 + 9*i, Mathf.Cos(phase)<0);
            }
            if (station==0) ObservePair(Life.Kelp,Life.Urchin,new Vector2(574,448),49,43,new Vector2(112,27));
            if (station==1) ObservePair(Life.Urchin,Life.Otter,new Vector2(711,459),40,106,new Vector2(174,-111));
            if (station==2) ObservePair(Life.Otter,Life.Orca,new Vector2(736,273),99,172,new Vector2(270,-34));
        }

        // Top-left pixel bounds of the four strokes and four kicks. The chosen
        // pivot follows the hull waterline or the diver's mask, not the moving blade/fins.
        private static readonly Rect[] Poses = {
            new(18,19,598,308), new(640,16,599,311), new(18,331,598,337), new(640,330,599,337),
            new(48,692,516,227), new(636,693,608,226), new(48,978,563,216), new(646,979,511,207)
        };
        private static readonly Vector2[] Pins = {
            new(317,313), new(938,313), new(317,631), new(938,631),
            new(524,781), new(1124,778), new(505,1056), new(1111,1057)
        };

        private void WaterPose(int idx, Vector2 pin, float k, float angle)
        {
            Rect cell = Poses[idx];
            Vector2 delta = Pins[idx]-cell.position;
            if (facingLeft) delta.x = cell.width-delta.x;
            Rect uv = CellUV(cell,facingLeft);
            Matrix4x4 saved = GUI.matrix;
            Tilt(facingLeft ? -angle : angle,pin);
            GUI.DrawTextureWithTexCoords(new Rect(pin-delta*k,cell.size*k),waterSheet,uv);
            GUI.matrix = saved;
        }

        private int StrokeFrame => waterMotion.State == MotionState.Idle ? 3 : waterMotion.Frame%4;

        private void DrawDiver(float t)
        {
            int f = waterMotion.Frame;
            bool kicking = waterMotion.State == MotionState.Swim;
            float beat = Mathf.Sin((kicking ? f*.5f : f/6f)*Mathf.PI);
            float weight = meadow.Exaggeration;
            float px = explorer.x, py = explorer.y + beat * weight * (kicking ? 5 : 3);
            WaterPose(4+StrokeFrame,new Vector2(px+(facingLeft ? -70 : 70),py),
                .35f,beat*weight*(2+6*waterMotion.Strain));
            for (int i = 0; i < 9; i++)
            {
                float age = Mathf.Repeat(t*.57f + i*.113f, 1);
                float y = py - 6 - age*130;
                if (y < 157) continue;
                float x = px + (facingLeft ? -82 : 82) + 9*Mathf.Sin(age*11+i);
                float d = 4 + age*8;
                GUI.DrawTexture(new Rect(x, y, d, d), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                    true, 0, Foam, 1.4f, d/2);
            }
        }

        private void DrawMarsh()
        {
            float t = waterTime;
            for (int i = 0; i < 34; i++)
            {
                float x = (i*347)%1090;
                float y = Mathf.Repeat(t*(186+i%6*24)+i*99, 610);
                if (y < 488) Box(new Rect(x,y,1.3f,14),new Color(.77f,.91f,1,.28f),1);
                else if (y < 523) Ripple(x, 432 + (i*23)%85, y - 487);
            }
            if (!FreeSurvey) DrawMarshState(t);
            else DrawMarshSurvey(t);
            DrawBoat(t);
        }

        private void DrawMarshSurvey(float t)
        {
            for (int i = 0; i < 12; i++)
            {
                float u = t*(1.4f+i*.06f) + i*4;
                Animal(Life.Mosquito, 430 + i*48 + 24*Mathf.Sin(u), 311 + 53*Mathf.Cos(i*5) +
                    21*Mathf.Cos(u*1.4f), 24, Mathf.Cos(u)<0);
            }
            for (int i = 0; i < 4; i++)
            {
                float u = t*.94f + 2.1f*i;
                Animal(Life.Dragonfly, 325 + i*196 + 119*Mathf.Sin(u),
                    214 + 20*i + 50*Mathf.Sin(u*2.7f), 67, Mathf.Cos(u)<0);
            }
            if (station==0) ObservePair(Life.Mosquito,Life.Dragonfly,new Vector2(680,295),30,86,new Vector2(-187,-37));
            DrawLilyHops(t, station==0 ? 3 : 4, station==1);
        }

        private void DrawBoat(float t)
        {
            bool rowing = waterMotion.State == MotionState.Row;
            int f = StrokeFrame;
            float beat = Mathf.Cos(waterMotion.Frame*Mathf.PI*(rowing ? .5f : 1f/6f));
            float y = explorer.y + 2 * beat * meadow.Exaggeration;
            Ripple(explorer.x,y,207);
            WaterPose(f,new Vector2(explorer.x,y),.37f,beat*meadow.Exaggeration*(.7f+1.4f*waterMotion.Strain));
            if (rowing && (f==1 || f==2))
            {
                float blade = explorer.x+(facingLeft ? -1 : 1)*(f==1 ? 12 : -69);
                Ripple(blade,y+6,38);
                Ripple(blade-5,y+11,20);
            }
        }

        private Vector2 MarkerPoint => TargetPoint - Vector2.up * (AtSea ? 12 : 123);

        private Texture2D swirl, ring;
        private void Marker()
        {
            if (!swirl) swirl = Resources.Load<Texture2D>("Gozlem");
            if (!ring) ring = Resources.Load<Texture2D>("Halka");
            float x=MarkerPoint.x, y=MarkerPoint.y;
            float size=92+6*Mathf.Sin(waterTime*3);
            float foot=AtSea ? y+49 : TargetPoint.y-10;
            GUI.DrawTexture(new Rect(x-68,foot-20,136,40),ring);
            var saved = GUI.matrix;
            y+=4*Mathf.Sin(2.4f*waterTime);
            Tilt(27*waterTime,new Vector2(x,y));
            GUI.DrawTexture(new Rect(x-size/2,y-size/2,size,size),swirl);
            GUI.matrix=saved;
            for(int i=0;i<9;i++)
            {
                float u=Mathf.Repeat(waterTime*.54f+i*.37f,1);
                Gem(x+36*Mathf.Sin(i*5+u),Mathf.Lerp(foot,y-24,u),2+2*Mathf.Sin(i+u*3),
                    new Color(.92f,1,.85f,Mathf.Sin(u*Mathf.PI)));
            }
        }
    }
}
