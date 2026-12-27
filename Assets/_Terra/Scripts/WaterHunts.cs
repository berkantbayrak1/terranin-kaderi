using UnityEngine;
using Meal = Terra.RegionRun.Meal;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private const float HopPeriod = 2.32f;
        private int huntCycle;
        private Meal meal;
        private float HuntTime => waterTime-huntCycle*2*HopPeriod;
        private float Approach => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,3.47f,HuntTime)) *
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.84f,4.63f,HuntTime)));
        private bool Catching(Meal kind) => run.Stage == Stage.Explore && meal==kind;
        private void ResetHunts() { huntCycle = -1; meal = Meal.None; }

        // Update once per frame. IMGUI may paint the scene several times in the same frame.
        private void TickHunts()
        {
            if (water==Water.None || run.Stage!=Stage.Explore) return;
            int cycle = Mathf.FloorToInt(waterTime/(2*HopPeriod));
            if (huntCycle!=cycle)
            {
                huntCycle=cycle;
                caught=false;
                if (AtSea) meal=run.CanFeed(Meal.Orca) ? Meal.Orca : Meal.Otter;
                else if (cycle==0 && run.CanFeed(Meal.FrogDragonfly)) meal=Meal.FrogDragonfly;
                else meal=cycle%2==1 ? Meal.Dragonfly : Meal.FrogMosquito;
                if (!run.CanFeed(meal)) meal=Meal.None;
            }
            if (HuntTime>=3.82f && !caught)
            {
                run.Feed(meal);
                caught=true;
            }
        }

        private bool caught;
        private static Vector2 UrchinPoint(int i,float t) =>
            new(130+(i*197)%910+7*Mathf.Sin(t*.4f+i),462+(i*31)%36);
        private Vector2 SeaPrey => Catching(Meal.Orca) ? new Vector2(414,357) :
            UrchinPoint(run.Population.urchins-(caught ? 0 : 1),waterTime);

        // Frog zero sits on its second pad from 2.32s until 4.08s, looking left.
        private Vector2 Mouth => Paths[0].b + new Vector2(-23,-22);
        private Vector2 TongueTip
        {
            get
            {
                float reach = Mathf.InverseLerp(3.24f,3.47f,HuntTime) *
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.54f,3.82f,HuntTime)));
                return Mouth + new Vector2(-122,-75)*reach;
            }
        }

        private void Tongue()
        {
            if (!Catching(Meal.FrogDragonfly) && !Catching(Meal.FrogMosquito)) return;
            Vector2 d = TongueTip-Mouth;
            if (d.sqrMagnitude<1) return;
            var saved=GUI.matrix;
            Tilt(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,Mouth);
            Box(new Rect(Mouth.x-2,Mouth.y-3.5f,d.magnitude+6,7),new Color(.32f,.09f,.13f),4);
            Box(new Rect(Mouth.x-1,Mouth.y-2,d.magnitude+3,4),new Color(1,.39f,.48f),2);
            Box(new Rect(Mouth.x+d.magnitude-6,Mouth.y-5,12,10),new Color(1,.57f,.55f),5);
            GUI.matrix=saved;
        }

        private Vector2 InsectPrey(Vector2 normal)
        {
            if (caught || HuntTime<.35f) return normal;
            Vector2 point = Catching(Meal.Dragonfly) ? new Vector2(741,281) :
                HuntTime<3.47f ? Mouth+new Vector2(-122,-75) : TongueTip;
            return Vector2.Lerp(normal,point,Approach);
        }
    }
}
