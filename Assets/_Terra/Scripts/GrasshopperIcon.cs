using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        // Draw once at four times display size. Coordinates run from the upper left.
        private static Texture2D DrawGrasshopper()
        {
            const int w=192,h=144;
            var pixels=new Color32[w*h];
            Color32 edge=new(36,54,28,255), lime=new(179,209,63,255), leaf=new(114,162,42,255);
            Color32 dark=new(66,116,44,255), light=new(237,239,132,255);
            void Stroke(int x,int y,int u,int v,float radius,Color32 color)
            {
                int pad=Mathf.CeilToInt(radius);
                for (int j=Mathf.Max(0,Mathf.Min(y,v)-pad);j<=Mathf.Min(h-1,Mathf.Max(y,v)+pad);j++)
                for (int i=Mathf.Max(0,Mathf.Min(x,u)-pad);i<=Mathf.Min(w-1,Mathf.Max(x,u)+pad);i++)
                {
                    float t=Mathf.Clamp01(((i-x)*(u-x)+(j-y)*(v-y))/(float)Mathf.Max(1,(u-x)*(u-x)+(v-y)*(v-y)));
                    float dx=i-x-t*(u-x),dy=j-y-t*(v-y);
                    if(dx*dx+dy*dy<=radius*radius) pixels[(h-1-j)*w+i]=color;
                }
            }
            void Limb(int x,int y,int u,int v,int r,Color32 fill)
            {
                Stroke(x,y,u,v,r+4,edge);
                Stroke(x,y,u,v,r,fill);
            }
            Stroke(141,54,165,10,3,edge);
            Stroke(149,51,184,25,3,edge);
            Limb(101,84,111,126,3,dark);
            Limb(121,85,151,124,3,dark);
            Stroke(146,124,167,124,4,edge);
            Limb(32,68,108,84,15,dark);
            Limb(25,63,99,72,12,leaf);
            Limb(100,77,121,69,20,lime);
            Limb(133,50,146,67,23,lime);
            Stroke(149,54,149,55,12,edge);
            Stroke(152,50,152,50,4,Color.white);
            Stroke(136,76,151,81,2,edge);
            Limb(73,86,50,48,10,leaf);
            Stroke(70,78,51,49,4,light);
            Limb(48,51,24,125,4,lime);
            Stroke(8,126,27,126,4,edge);
            Limb(90,93,79,125,3,lime);
            Stroke(76,126,96,126,4,edge);
            var icon=new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            icon.SetPixels32(pixels);
            icon.Apply(true,true);
            return icon;
        }
    }
}
