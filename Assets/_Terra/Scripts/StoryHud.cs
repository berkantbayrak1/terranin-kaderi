using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private Texture2D portraits;
        private GUIStyle eventHeading, bannerLabel, countLabel;
        private GUIStyle EventHeading => eventHeading ??= new GUIStyle(heading) { fontSize=31, wordWrap=false };
        private string mouthTrack;
        private void SetMouthTrack(string line)
        {
            var track = Resources.Load<TextAsset>("AdaMouth");
            mouthTrack=null;
            if (!track) return;
            foreach (var row in track.text.Split('\n'))
                if (row.StartsWith(line+"=",System.StringComparison.Ordinal))
                {
                    mouthTrack=row.Substring(line.Length+1).TrimEnd();
                    break;
                }
        }

        private void DrawSpeaker(Rect r)
        {
            if (!portraits) portraits = Resources.Load<Texture2D>("AdaSpeech");
            int row = water == Water.None ? 0 : AtSea ? 1 : 2;
            float t = Speaking && adaSpeaking && started && speech.isPlaying ? speech.time : 0;
            int index=Mathf.FloorToInt(t*10);
            int mouth=mouthTrack==null ? index%3 : index<mouthTrack.Length ? mouthTrack[index]-'0' : 0;
            float size = r.height-4;
            var frame = new Rect(r.x+3,r.y+2,size,size);
            Box(frame,Gold,size/2);
            Box(new Rect(frame.x+2,frame.y+2,size-4,size-4),Ink,size/2);
            // Measured cell edges leave a small gutter between adjacent faces.
            GUI.DrawTextureWithTexCoords(frame,portraits,new Rect((mouth*156+7)/500f,
                (2-row)/3f,150/500f,1/3f));
        }

        private void EventBanner(float width)
        {
            bannerLabel ??= new GUIStyle(centered) { fontSize=34, wordWrap=false };
            float cx = width*.5f;
            float half = bannerLabel.CalcSize(new GUIContent(Story.title)).x*.5f + 59;
            var r = new Rect(cx-half,68,2*half,58);
            Box(new Rect(r.x,72,r.width,58),new Color(.01f,.06f,.05f,.42f),24);
            bool available=run.Stage==Stage.Explore && !Speaking && !OpeningVisible &&
                overlay==Overlay.None && speechEndFrame!=Time.frameCount;
            bool hover=available && !lastWasTouch && r.Contains(Event.current.mousePosition);
            if (available && Tapped(r) && pendingAction==null) pendingAction=RecallOpening;
            Box(r,hover ? Cream : Gold,24);
            Box(new Rect(r.x+2,70,r.width-4,54),new Color(.026f,.155f,.14f),22);
            for(int side=-1;side<=1;side+=2)
            {
                Gem(cx+side*(half-29),97,10,Gold);
                Gem(cx+side*(half-43),97,4,Cream);
            }
            bannerLabel.normal.textColor = new Color(.01f,.07f,.06f);
            GUI.Label(new Rect(r.x,71,r.width,58),Story.title,bannerLabel);
            bannerLabel.normal.textColor = new Color(1,.91f,.63f);
            GUI.Label(r,Story.title,bannerLabel);
            if (hover && !(run.Simulating && (Time.time<hungerNoticeEnds || run.Population.grass==0)))
            {
                var hint=new Rect(cx-88,132,176,36);
                Box(hint,Pine,16);
                GUI.Label(hint,"Ne olmuştu?",centered);
            }
        }

        // Icons are anchored to a fixed rectangle and never inherit world motion.
        private Sprite[] meadowIcons;
        private void CacheMeadowIcons()
        {
            meadowIcons=new[] {
                meadow.grassStages[meadow.grassStages.Length-1],
                meadow.rabbits.GetChild(0).GetComponent<SpriteRenderer>().sprite,
                meadow.foxes.GetChild(0).GetComponent<SpriteRenderer>().sprite
            };
        }

        private void SpeciesIcon(int index, float x, float y, float scale=1)
        {
            Texture2D texture;
            Rect bounds;
            if (water==Water.None)
            {
                var sprite=meadowIcons[index];
                texture=sprite.texture;
                bounds=sprite.rect;
            }
            else
            {
                // Counters list kelp through orca, then mosquito through frog.
                int cell=(AtSea ? (int)Life.Kelp : (int)Life.Mosquito)-index;
                texture=atlas;
                var cellBounds=Frames[cell];
                bounds=new Rect(cellBounds.x,1254-cellBounds.yMax,cellBounds.width,cellBounds.height);
            }
            float k=Mathf.Min(38/bounds.width,29/bounds.height)*scale;
            float w=water==Water.None ? texture.width : 1254;
            float h=water==Water.None ? texture.height : 1254;
            GUI.DrawTextureWithTexCoords(new Rect(x-bounds.width*k/2,y-bounds.height*k/2,bounds.width*k,bounds.height*k),
                texture,new Rect(bounds.x/w,bounds.y/h,bounds.width/w,bounds.height/h));
        }

        private void DrawCounters(float width, Population p)
        {
            int count = AtSea ? 4 : 3;
            float step = Mathf.Min(189,(width-429)/count);
            float left = (width+173-step*count)/2;
            if (water == Water.None)
            {
                Counter(0,$"Ot  {p.grass}");
                Counter(1,$"Tavşan  {p.rabbits}");
                Counter(2,$"Tilki  {p.foxes}");
            }
            else if (AtSea)
            {
                Counter(0,$"Kelp  {p.kelp}");
                Counter(1,$"Kestane  {p.urchins}");
                Counter(2,$"Samur  {p.otters}");
                Counter(3,$"Orka  {p.orcas}");
            }
            else
            {
                Counter(0,$"Sivrisinek  {p.mosquitoes}");
                Counter(1,$"Yusufçuk  {p.dragonflies}");
                Counter(2,$"Kurbağa  {p.frogs}");
            }

            void Counter(int i,string text)
            {
                var r = new Rect(left+i*step,14,step-7,42);
                Color tint = Panel;
                if (water == Water.None && Time.time < highlightEnds[i])
                    tint = increased[i] ? new Color(.1f,.4f,.22f) : new Color(.56f,.22f,.08f);
                Box(r,tint,21);
                countLabel ??= new GUIStyle(centered) { fontSize=17,wordWrap=false };
                float tw = countLabel.CalcSize(new GUIContent(text)).x;
                float x = r.center.x - (tw+8)*.5f;
                Box(new Rect(x-19,17,38,36),new Color(.75f,.95f,.82f,.16f),18);
                SpeciesIcon(i,x,r.center.y);
                GUI.Label(new Rect(x+23,14,tw+3,42),text,countLabel);
            }
        }

        private GUIStyle comparisonHeader, comparisonName, comparisonValue, comparisonChange;
        private int HabitatRows => Story.id switch
        {
            "Yelova02" => observed.bushes!=run.Population.bushes ? 2 : 1,
            "Morna02" => 2,
            "Yelova03" or "Neriva02" or "Neriva03" or "Morna01" or "Morna03" => 1,
            _ => 0
        };
        private int LivingRows => AtSea ? 4 : 3;
        private float ComparisonHeight => 42+(LivingRows+HabitatRows)*40;

        private void DrawComparison(float x,float y,float w)
        {
            comparisonHeader ??= new GUIStyle(centered) {fontSize=15, normal={textColor=Gold}};
            comparisonName ??= new GUIStyle(centered) {fontSize=17,alignment=TextAnchor.MiddleLeft};
            comparisonValue ??= new GUIStyle(centered) {fontSize=20};
            comparisonChange ??= new GUIStyle(centered) {fontSize=16};
            GUI.BeginGroup(new Rect(x,y,w,ComparisonHeight));
            Box(new Rect(0,0,w,ComparisonHeight),new Color(.02f,.118f,.107f,.98f),16);
            bool narrow=w<530;
            float a=w*(narrow ? .46f : .404f), b=w*(narrow ? .66f : .626f), c=w*.861f;
            Box(new Rect(17,14,11,11),Gold,6);
            GUI.Label(new Rect(33,1,145,36),HabitatRows==0 ? "CANLI" : "CANLI / ÇEVRE",comparisonHeader);
            GUI.Label(new Rect(a-40,1,80,36),"ÖNCE",comparisonHeader);
            GUI.Label(new Rect(b-40,1,80,36),"SONRA",comparisonHeader);
            GUI.Label(new Rect(c-56,1,112,36),"DEĞİŞİM",comparisonHeader);
            var p=run.Population;
            if (water==Water.None)
            {
                Row(0,"Ot",observed.grass,p.grass);
                Row(1,"Tavşan",observed.rabbits,p.rabbits);
                Row(2,"Tilki",observed.foxes,p.foxes);
            }
            else if (AtSea)
            {
                Row(0,"Kelp",observed.kelp,p.kelp);
                Row(1,"Kestane",observed.urchins,p.urchins);
                Row(2,"Samur",observed.otters,p.otters);
                Row(3,"Orka",observed.orcas,p.orcas);
            }
            else
            {
                Row(0,"Sivrisinek",observed.mosquitoes,p.mosquitoes);
                Row(1,"Yusufçuk",observed.dragonflies,p.dragonflies);
                Row(2,"Kurbağa",observed.frogs,p.frogs);
            }
            switch (Story.id)
            {
                case "Yelova02":
                    Row(3,"Dere akışı",observed.flow,p.flow,Prop.Stream);
                    if (HabitatRows==2) Row(4,"Çalılık sığınak",observed.bushes,p.bushes,Prop.Bush);
                    break;
                case "Yelova03": Row(3,"Çalılık sığınak",observed.bushes,p.bushes,Prop.Bush); break;
                case "Neriva02": Row(4,"Kayaları örten kum",observed.sand,p.sand,Prop.Sand,true); break;
                case "Neriva03": Row(4,"Kovuk geçidi engeli",observed.obstruction,p.obstruction,Prop.Cave,true); break;
                case "Morna01":
                case "Morna02":
                case "Morna03":
                    Row(3,"Sazlık",observed.reeds,p.reeds,Prop.Reed);
                    if (Story.id=="Morna02") Row(4,"Su yüzeyi örtüsü",observed.algae,p.algae,Prop.Mat,true);
                    break;
            }
            GUI.EndGroup();

            void Row(int i,string label,int before,int after,Prop? icon=null,bool lowerIsBetter=false)
            {
                float cy=56+i*40;
                bool percent=icon.HasValue && icon!=Prop.Reed;
                string prefix=percent ? "%" : "";
                Box(new Rect(7,cy-18,w-14,36),icon.HasValue ? new Color(.13f,.29f,.31f) : new Color(.085f,.237f,.20f),10);
                if (icon.HasValue) Place(icon.Value,30,cy+17,36,34);
                else SpeciesIcon(i,30,cy,.94f);
                comparisonName.fontSize=narrow && icon.HasValue ? 14 : 17;
                GUI.Label(new Rect(53,cy-18,a-86,36),label,comparisonName);
                GUI.Label(new Rect(a-31,cy-18,62,36),prefix+before,centered);
                float mid=(a+b)/2;
                Box(new Rect(mid-13,cy-1,25,2),Mint,1);
                // Build the arrow in the table's own coordinates, including inside nested GUI groups.
                for(int j=0;j<8;j++)
                    Box(new Rect(mid+12-j,cy-1-j,2,2+j*2),Mint,0);
                GUI.Label(new Rect(b-31,cy-18,62,36),prefix+after,comparisonValue);
                int change=after-before;
                string note=change==0 ? "Aynı" : percent ? (change>0 ? "+" : "")+change+" puan" :
                    change>0 ? change+" arttı" : (-change)+" azaldı";
                Color tint=change==0 ? new Color(.75f,.85f,.82f) :
                    (lowerIsBetter ? change<0 : change>0) ? new Color(.59f,.93f,.70f) : new Color(1,.74f,.56f);
                Box(new Rect(c-53,cy-14,106,28),tint,12);
                comparisonChange.normal.textColor=Ink;
                GUI.Label(new Rect(c-53,cy-14,106,28),note,comparisonChange);
            }
        }
    }
}
