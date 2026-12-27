using UnityEngine;

namespace Terra
{
    public enum MotionState { Idle, Walk, Run, Swim, Row }

    // Only presentation reads this clock. Never gate input, AI or displacement on a pose tick.
    internal sealed class RetroMotion
    {
        public MotionState State { get; private set; }
        public int Frame { get; private set; }
        public float Strain { get; private set; }
        public float Blend { get; private set; } = 1;
        private double fraction;

        public void Reset()
        {
            State = MotionState.Idle;
            Frame = 0;
            fraction = Strain = 0;
            Blend = 1;
        }

        public void Step(float dt, float speed, MotionState environment, float fps)
        {
            MotionState next = speed < .05f ? MotionState.Idle :
                environment == MotionState.Walk ? (speed > 4.2f ? MotionState.Run : MotionState.Walk) : environment;
            if (State != next)
            {
                // Match the supporting foot between the walk and sprint cycles.
                bool ground = (State == MotionState.Walk || State == MotionState.Run) &&
                              (next == MotionState.Walk || next == MotionState.Run);
                Frame = ground ? Frame % 4 : 0;
                State = next;
                Blend = 0;
                fraction = 0;
            }
            Blend = Mathf.Min(1,Blend + dt * 10);
            Strain = Mathf.MoveTowards(Strain, State == MotionState.Idle ? 0 : 1, dt * 7);
            fraction += (double)dt * Mathf.Clamp(fps, 1, 24);
            int ticks = (int)fraction;
            Frame = (Frame + ticks) % 240;
            fraction -= ticks;
        }

        public static Sprite[] SprintFrames()
        {
            Texture2D source = Resources.Load<Texture2D>("AdaRun");
            if (!source) return System.Array.Empty<Sprite>();
            // Individual boot and hip anchors on the original 1254 px sheet.
            int[] hips = { 284, 869, 278, 856 };
            int[] ground = { 564, 573, 1204, 1205 };
            float k = source.width / 1254f;
            var frames = new Sprite[4];
            for (int i=0; i<4; i++)
            {
                int left = i%2 * 633, top = i/2 * 614;
                int width = i%2 == 0 ? 633 : 621, height = top == 0 ? 614 : 640;
                var cell = new Rect(left*k,(1254-top-height)*k,width*k,height*k);
                var pivot = new Vector2((hips[i]-left)/(float)width,1-(ground[i]-top)/(float)height);
                frames[i] = Sprite.Create(source,cell,pivot,193f*k,0,SpriteMeshType.FullRect);
                frames[i].name = "AdaRun" + i;
            }
            return frames;
        }
    }
}
