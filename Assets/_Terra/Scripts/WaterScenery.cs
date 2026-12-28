using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private Texture2D grotto, moss;

        private void DrawGrotto(float blocked)
        {
            if (!grotto) grotto=Resources.Load<Texture2D>("Grotto");
            GUI.DrawTexture(new Rect(36,193,392,317),grotto);
            Consider(Subject.Cave,new Rect(84,242,304,220),2);
            // A submerged rockfall opens from the middle as the passage clears.
            Place(Prop.Rock,184,479,125,93);
            Place(Prop.Rock,312,479,119,89);
            float shift=Healing ? (1-blocked)*85 : 0;
            Place(Prop.Rock,239-shift*.4f,462+shift*.65f,136,124,blocked);
            Place(Prop.Rock,198-shift,480+shift*.4f,117,104,blocked);
            Place(Prop.Rock,279+shift,481+shift*.4f,129,109,blocked);
        }

        private void DrawAlgae(float density)
        {
            if (density<=0) return;
            // Reserve the pier and its piles for moss, keeping floating mats on water.
            GUI.BeginGroup(new Rect(274,399,FieldWidth-274,226));
            Box(new Rect(0,0,FieldWidth-274,226),new Color(.02f,.07f,.05f,density*.45f),0);
            for(int i=0;i<Mathf.CeilToInt(density*19);i++)
            {
                float k=Mathf.SmoothStep(0,1,Mathf.Clamp01(density*19-i));
                Place(Prop.Mat,91+123*(i%7)+22*Mathf.Sin(i*2),83+44*(i/7)+11*Mathf.Sin(i),(155+i%3*12)*k,(119+i%4*10)*k,k);
            }
            GUI.EndGroup();
            if (!moss) moss=PierMoss();
            var old=GUI.color;
            GUI.color=new Color(1,1,1,density);
            GUI.DrawTexture(new Rect(0,354,272,230),moss);
            GUI.color=old;
        }

        private static Texture2D PierMoss()
        {
            const int w=272, h=230;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels=new Color32[w*h];
            for(int j=0;j<h;j++)
            for(int x=0;x<w;x++)
            {
                int y=j+354;
                bool top=y>=403 && y<437 && x<271-(y-403)*.72f;
                bool edge=y>=437 && y<454 && x<247;
                bool post=(x<20 && y>=403 && y<=578) || (x>=248 && x<268 && y>=359 && y<477)
                    || (x>31 && x<52 && y>=454 && y<509);
                if (!top && !edge && !post) continue;
                float noise=.65f*Mathf.PerlinNoise(x*.09f,y*.15f)+.35f*Mathf.PerlinNoise(x*.51f,y*.69f);
                float light=top ? 1 : .55f;
                Color c=Color.Lerp(new Color(.075f,.28f,.07f),new Color(.62f,.81f,.19f),noise)*light;
                c.a=.22f+.51f*Mathf.SmoothStep(0,1,(noise-.35f)*3.9f);
                pixels[(h-1-j)*w+x]=c;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }
    }
}
