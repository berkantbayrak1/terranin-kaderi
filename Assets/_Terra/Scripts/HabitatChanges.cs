using UnityEngine;
using Meal = Terra.RegionRun.Meal;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private Texture2D scenery;
        private enum Prop { Sand = 4, Reed = 6, Mat, Rock }

        private void Place(Prop item, float x, float bottom, float width, float height, float alpha=1)
        {
            if (width < 1 || alpha <= 0) return;
            var old = GUI.color;
            GUI.color = new Color(1,1,1,alpha);
            int cell = (int)item;
            GUI.DrawTextureWithTexCoords(new Rect(x-width/2,bottom-height,width,height),scenery,
                new Rect((cell%3)/3f,(2-cell/3)/3f,1/3f,1/3f));
            GUI.color = old;
        }

        private void DrawBayState(float t)
        {
            var p = run.Population;
            float chase = p.hunting*.01f;
            float sand = p.sand*.01f;
            for (int i=0;i<6;i++)
            {
                float x = 155 + i*170;
                if (Story.number != 3 || i>1) Place(Prop.Rock,x,490,155,110);
                Place(Prop.Sand,x,521,231*sand,204,sand);
            }
            if (Story.number == 3)
            {
                DrawGrotto(p.obstruction*.01f);
            }
            for (int i=0;i<p.kelp;i++)
            {
                float x = 109+(i*257)%953;
                float size = 49+(i*19)%45;
                float drift = Story.number==2 && run.Choice==Story.choices[0] && i>=3 ? Progress : 0;
                Animal(Life.Kelp,x+drift*410,478-size*.69f-drift*126,size,i%2==0);
            }
            for(int i=0;i<p.urchins;i++)
            {
                var point = UrchinPoint(i,t);
                Animal(Life.Urchin,point.x,point.y,37+i%3*3);
            }
            for(int i=0;i<p.orcas;i++)
            {
                float u=t*.28f+2.1f*i;
                float x=668+Mathf.Sin(u)*316;
                float y=199+i*19+13*Mathf.Sin(2*u);
                var pos=new Vector2(x,y+chase*(91+28*Mathf.Cos(u*3)));
                if (i>0 && Story.number==3)
                {
                    pos.y-=chase*(i==1 ? 54 : 100);
                    pos.x=740+Mathf.Sin(u)*244;
                }
                bool left=Mathf.Cos(u)<0;
                if (i==0 && Catching(Meal.Orca))
                {
                    pos=Vector2.Lerp(pos,SeaPrey+new Vector2(67,-11),Approach);
                    if (Approach>.08f) left=true;
                }
                Animal(Life.Orca,pos.x,pos.y,126+44*chase,left);
            }
            for(int i=0;i<p.otters;i++)
            {
                float u=t*.51f+1.9f*i;
                float x=635+Mathf.Sin(u)*336;
                float y=327+i%3*34+36*Mathf.Sin(u*3);
                if(Story.number==3)
                {
                    float shelter = 1-p.obstruction*.01f;
                    x=Mathf.Lerp(x,200+36*i+62*Mathf.Sin(u),shelter*.85f);
                    if(i<2 && shelter<.3f) x=322+135*i+80*Mathf.Sin(u+i);
                }
                if(Story.number==1 && run.Choice==Story.choices[2]) x+=Progress*800;
                if(Story.number==1 && run.Choice==Story.choices[1]) y+=39*Mathf.Sin(t*2+i);
                var pos=new Vector2(x,y);
                bool left=Mathf.Cos(u)<0;
                if (!caught && i==p.otters-1 && Catching(Meal.Orca))
                    pos=Vector2.Lerp(pos,SeaPrey,Approach);
                if (i==0 && Catching(Meal.Otter))
                {
                    bool fromRight=SeaPrey.x<550;
                    pos=Vector2.Lerp(pos,SeaPrey+new Vector2(fromRight?32:-32,-15),Approach);
                    if (Approach>.1f) left=fromRight;
                }
                Animal(Life.Otter,pos.x,pos.y,95,left);
            }
        }

        private void DrawMarshState(float t)
        {
            var p = run.Population;
            float algae=p.algae*.01f;
            DrawAlgae(algae);
            for(int i=0;i<p.reeds;i++)
            {
                float x=1092-((i*191)%810);
                Place(Prop.Reed,x,418+12*Mathf.Sin(i),98,126+(i*29)%58);
            }
            DrawLilyHops(t, p.frogs, false);
            Tongue();
            for(int i=0;i<p.mosquitoes;i++)
            {
                float u=t*2.4f+3*i;
                var pos=new Vector2(315+(i*263)%730+28*Mathf.Sin(u),321+49*Mathf.Sin(i)+19*Mathf.Cos(u));
                if(i==p.mosquitoes-1 && (Catching(Meal.Dragonfly) || Catching(Meal.FrogMosquito)))
                    pos=InsectPrey(pos);
                Animal(Life.Mosquito,pos.x,pos.y,25,Mathf.Cos(u)<0);
            }
            for(int i=0;i<p.dragonflies;i++)
            {
                float u=t*.95f+2.32f*i;
                float perch = p.reeds>3 ? Mathf.SmoothStep(0,1,Mathf.Clamp01(3*Mathf.Sin(u*.6f)-1)) : 0;
                float x=Mathf.Lerp(260+(i*157)%732+130*Mathf.Sin(u),1092-((i*191)%810),perch);
                float y=Mathf.Lerp(215+49*Mathf.Cos(2*u)+i%3*33,317,perch);
                var pos=new Vector2(x,y);
                bool left=Mathf.Cos(u)<0;
                if (i==p.dragonflies-1 && Catching(Meal.FrogDragonfly)) pos=InsectPrey(pos);
                if (i==0 && Catching(Meal.Dragonfly))
                {
                    pos=Vector2.Lerp(pos,new Vector2(714,267),Approach);
                    if (Approach>.1f) left=false;
                }
                Animal(Life.Dragonfly,pos.x,pos.y,68,left);
            }
        }
    }
}
