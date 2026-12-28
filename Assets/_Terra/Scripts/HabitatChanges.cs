using UnityEngine;
using Meal = Terra.RegionRun.Meal;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private Texture2D scenery;
        private enum Prop { Stream = 0, Bush = 2, Sand = 4, Cave = 5, Reed = 6, Mat, Rock }

        private void Place(Prop item, float x, float bottom, float width, float height, float alpha=1)
        {
            if (width < 1 || alpha <= 0) return;
            var old = GUI.color;
            GUI.color = new Color(1,1,1,alpha);
            int cell = (int)item;
            if (sampling)
            {
                var target=new Rect(x-width*.4f,bottom-height*.85f,width*.8f,height*.72f);
                if (item==Prop.Sand) Consider(Subject.Sand,target,2);
                if (item==Prop.Reed) Consider(Subject.Reed,target,2);
                if (item==Prop.Mat)
                {
                    target.position+=new Vector2(274,399);
                    Consider(Subject.Cover,target,3);
                }
            }
            GUI.DrawTextureWithTexCoords(new Rect(x-width/2,bottom-height,width,height),scenery,
                new Rect((cell%3)/3f,(2-cell/3)/3f,1/3f,1/3f));
            GUI.color = old;
        }

        private void DrawBayState(float t)
        {
            var p = run.Population;
            float chase = p.hunting*.01f;
            float sand = (Healing ? HabitatLevel(observed.sand,run.Choice.settled.sand) : p.sand)*.01f;
            for (int i=0;i<6;i++)
            {
                float x = 155 + i*170;
                if (Story.number != 3 || i>1) Place(Prop.Rock,x,490,155,110);
                float wash=Healing && Story.number==2 ? observed.sand*.01f-sand : 0;
                Place(Prop.Sand,x+wash*81,521+wash*34,231*sand,204-wash*65,sand);
            }
            if (Story.number == 3)
            {
                DrawGrotto((Healing ? HabitatLevel(observed.obstruction,run.Choice.settled.obstruction) : p.obstruction)*.01f);
            }
            int kelp=Healing ? run.Choice.settled.kelp : p.kelp;
            for (int i=0;i<kelp;i++)
            {
                float x = 109+(i*257)%953;
                float size = 49+(i*19)%45;
                if (Healing && i>=observed.kelp)
                {
                    float growth=Sprout(i,observed.kelp,kelp);
                    if (growth<.02f) continue;
                    size*=growth;
                    x+=Mathf.Sin(i+t*4)*14*(1-growth);
                }
                float drift = Story.number==2 && run.Choice==Story.choices[0] && i>=3 ? Progress : 0;
                Animal(Life.Kelp,x+drift*410,478-size*.69f-drift*126,size,i%2==0);
            }
            for(int i=0;i<p.urchins;i++)
            {
                var point = UrchinPoint(i,t);
                Animal(Life.Urchin,point.x,point.y,37+i%3*3);
            }
            bool migrating=Healing && run.Index==5;
            int orcas=migrating ? observed.orcas : p.orcas;
            for(int i=0;i<orcas;i++)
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
                if (migrating && i>=run.Choice.settled.orcas)
                {
                    float exit=Ease(0,.6f);
                    pos.x=Mathf.Lerp(pos.x,1205,exit);
                    pos.y=Mathf.Lerp(pos.y,144,exit);
                    left=false;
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
                float entry=Healing && i>=observed.otters ?
                    1-Ease(.02f+.06f*(i-observed.otters),.5f+.08f*(i-observed.otters)) : 0;
                var pos=new Vector2(Mathf.Lerp(x,1170,entry),y-62*Mathf.Sin(entry*Mathf.PI));
                bool left=entry>0 || Mathf.Cos(u)<0;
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
            float algae=(Healing ? HabitatLevel(observed.algae,run.Choice.settled.algae) : p.algae)*.01f;
            DrawAlgae(algae);
            int reeds=Healing ? run.Choice.settled.reeds : p.reeds;
            for(int i=0;i<reeds;i++)
            {
                float x=1092-((i*191)%810);
                float k=Healing && i>=observed.reeds ? Sprout(i,observed.reeds,reeds) : 1;
                Place(Prop.Reed,x,418+12*Mathf.Sin(i),98*Mathf.Sqrt(k),(126+(i*29)%58)*k);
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
            int insectsInFlight=Healing ? run.Choice.settled.dragonflies : p.dragonflies;
            for(int i=0;i<insectsInFlight;i++)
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
                float flight=Healing && i>=observed.dragonflies ? Sprout(i,observed.dragonflies,insectsInFlight) : 1;
                if (flight<.01f) continue;
                pos=Vector2.Lerp(new Vector2(1092-((i*191)%810),379),pos,flight);
                pos.y-=66*Mathf.Sin(flight*Mathf.PI);
                Animal(Life.Dragonfly,pos.x,pos.y,68*Mathf.Sqrt(flight),left);
            }
        }
    }
}
