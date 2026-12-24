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

        private void Animal(Life kind, float x, float y, float size, bool flip = false)
        {
            Rect b = Frames[(int)kind];
            Rect uv = new Rect((flip ? b.xMax : b.x) / 1254, 1 - b.yMax / 1254,
                (flip ? -b.width : b.width) / 1254, b.height / 1254);
            float h = size * b.height / b.width;
            GUI.DrawTextureWithTexCoords(new Rect(x - size/2, y - h/2, size, h), atlas, uv);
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
            if (consumer == Life.Frog)
                actor.y -= 232 * approach * (1 - approach);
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

        private void DrawDiver(float t)
        {
            float px = explorer.x, py = explorer.y + Mathf.Sin(t*3)*3;
            Animal(Life.Diver, px, py, 192, facingLeft);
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
            // Hops follow parabolic arcs between pairs of pads, with a pause on landing.
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = i==0 ? new Vector2(510,431) : i==1 ? new Vector2(748,481) : new Vector2(911,423);
                Vector2 b = i==0 ? new Vector2(380,457) : i==1 ? new Vector2(643,429) : new Vector2(986,454);
                float u = Mathf.Repeat(.39f*t+i*.75f,2);
                float jump = Mathf.Clamp01((u%1-.72f)/.28f);
                Vector2 pad = Vector2.Lerp(a,b,u<1 ? jump : 1-jump);
                Animal(Life.Frog,pad.x,pad.y-21-202*jump*(1-jump),70,(b.x<a.x)==(u<1));
                if (jump>0.82f) Ripple(pad.x,pad.y,63*jump);
            }
            if (station==0) ObservePair(Life.Mosquito,Life.Dragonfly,new Vector2(680,295),30,86,new Vector2(-187,-37));
            else ObservePair(Life.Dragonfly,Life.Frog,new Vector2(813,366),67,77,new Vector2(170,63));
        }

        private void DrawBoat(float t)
        {
            float yBoat = explorer.y+2*Mathf.Sin(t*2);
            Ripple(explorer.x, yBoat, 207);
            GUI.DrawTextureWithTexCoords(new Rect(explorer.x-110, yBoat-103, 220, 114), canoe,
                facingLeft ? new Rect(1,0,-1,1) : new Rect(0,0,1,1));
        }

        private void Marker()
        {
            float x = TargetPoint.x, y = TargetPoint.y - 12;
            float d = 48 + 6*Mathf.Sin(waterTime*3);
            for(int i=0;i<3;i++)
            {
                float s = d+i*14;
                GUI.DrawTexture(new Rect(x-s/2,y-s/2,s,s),Texture2D.whiteTexture,ScaleMode.StretchToFill,
                    true,0,i==0 ? Cream : new Color(.6f,1f,.91f,.17f),i==0?3:7,s/2);
            }
            Box(new Rect(x-19,y-19,38,38),Surface,19);
            GUI.Label(new Rect(x-19,y-19,38,38),(FreeSurvey ? station+1 : Story.number).ToString(),centered);
            Ripple(x,y+48,68);
        }
    }
}
