using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private const string JournalKey = "Terra.Journal.v1";
        private static readonly int[] Pages = { 0,3,7,11 };
        private static readonly string[] Regions = { "Yelova", "Neriva", "Morna" };
        private static readonly (string name,string role,string note,string link)[] Entries =
        {
            ("Çayır otu","Üretici bitki","Güneş ışığı ve suyla büyür. Dere kuruduğunda çayırın yeşil örtüsü seyrekleşir.","Tavşanların besinidir. Çok sayıda tavşan aynı yerde otlarsa yeni filizler büyümeye zaman bulamaz."),
            ("Tavşan","Birincil tüketici (otçul)","Çayırda otlar, tehlike sezerse çalılıklara sığınır. Besin bolken sayısı artabilir.","Kızıl tilkinin avıdır. Tilkiler azalınca daha çok tavşan hayatta kalır ve ot tüketimi artar."),
            ("Kızıl tilki","İkincil tüketici (avcı)","Çayırda tavşanların peşine düşer. Av bulmak zorlaştığında tilkiler de aç kalabilir.","Tavşanları avlayarak otların yeniden büyümesine fırsat verir. Fazla tilki ise tavşanların sayısını çok düşürebilir."),
            ("Kelp","Üretici alg","Körfezin su altı ormanlarını oluşturan büyük algdir. Genç kelpler kayalara tutunarak büyür.","Deniz kestaneleri kelple beslenir. Kestaneler çoğaldığında genç kelplerin gelişmesi zorlaşır."),
            ("Deniz kestanesi","Birincil tüketici (otçul)","Kayalık tabanda yaşar. Dikenli gövdesini kelplerin arasında görebilirsin.","Kelpleri yer ve deniz samurlarına besin olur. Samurlar azalırsa kestanelerin sayısı hızla artabilir."),
            ("Deniz samuru","İkincil tüketici (avcı)","Kayalıkların çevresinde dalarak avlanır. Sığ kovuklar tehlike anında sığınak sağlar.","Deniz kestanelerini yiyerek kelp ormanının toparlanmasına yardım eder. Orkalar onu avlayabilir."),
            ("Orka","Üçüncül tüketici (üst düzey avcı)","Açık denizle körfez arasında yüzer. Sığ kayalıklar büyük gövdesiyle geçemeyeceği kadar dar olabilir.","Samurları avlar. Samurlar azalınca kestaneler çoğalabilir ve kelp örtüsü seyrekleşebilir."),
            ("Sivrisinek","Tüketici (larvaları alglerle beslenebilir)","Su yüzeyine yakın uçar. Morna’da vızıltısını en çok sazlıkların seyreldiği kıyılarda duyarsın.","Yusufçuklara ve kurbağalara besin olur. Avcıları azaldığında sürüleri büyüyebilir."),
            ("Yusufçuk","Tüketici (böcek avcısı)","Suyun üzerinde böcek avlar. Uçuşlar arasında dinlenmek için saz saplarına konar.","Sivrisinekleri yer. Büyük kurbağalar yusufçukları avladığında sivrisineklerin üzerindeki baskı da azalır."),
            ("Kurbağa","Tüketici (sivrisinek ve yusufçuk avcısı)","Yüzen yaprakların üzerinde bekler. Yakınından geçen böcekleri diliyle yakalar.","Hem sivrisinek hem yusufçuk avlar. Çok sayıda kurbağa, diğer avcıların da azalmasına yol açabilir."),
            ("Saz","Barınak sağlayan üretici kıyı bitkisi","Sığ kıyılarda yetişir. Su yüzeyindeki yoğun örtü seyreldiğinde genç sazlara daha fazla ışık ulaşır.","Yusufçuklar sazlarda dinlenir. Kıyıdaki bitkiler kurbağalara da saklanacak yer sağlar.")
        };

        private int discoveries, seenThisRun, newEntries, page, entry;
        private bool returnToReport;
        private Texture2D habitatPhoto;
        private GUIStyle bookText, bookStrong, bookCenter, bookTitle;
        private static readonly Color Paper = new(1,.972f,.854f);
        private static readonly Color Jade = new(.07f,.34f,.27f);

        private static int CountEntries(int mask)
        {
            int count=0;
            for (int i=0;i<Entries.Length;i++) count+=(mask>>i)&1;
            return count;
        }

        private bool Found(int i) => (discoveries & (1<<i))!=0;

        private void Discover(Population p)
        {
            int[] counts={p.grass,p.rabbits,p.foxes,p.kelp,p.urchins,p.otters,p.orcas,
                p.mosquitoes,p.dragonflies,p.frogs,p.reeds};
            int mask=0;
            int region=run.Index/3;
            for(int i=Pages[region];i<Pages[region+1];i++)
                if(counts[i]>0) mask |= 1<<i;
            seenThisRun |= mask;
            SaveDiscovery(mask);
        }

        private void DiscoverPair(Life hunter,Life food)
        {
            int EntryOf(Life kind) => (AtSea ? 6 : 13)-(int)kind;
            SaveDiscovery((1<<EntryOf(hunter)) | (1<<EntryOf(food)));
        }

        private void SaveDiscovery(int mask)
        {
            newEntries=CountEntries(mask & ~discoveries);
            if (newEntries==0) return;
            discoveries |= mask;
            PlayerPrefs.SetInt(JournalKey,discoveries);
            PlayerPrefs.Save();
            PlayDetail(Detail.Discovery);
        }

        private void OpenJournal()
        {
            if (Speaking || arriving || lessonOpen) return;
            returnToReport=overlay==Overlay.Report;
            if (!returnToReport && (run.Stage!=Stage.Title || FreeSurvey)) PauseGame();
            SetOverlay(Overlay.Journal);
            newEntries=0;
            TurnPage(FreeSurvey ? (AtSea ? 1 : 2) : run.Stage==Stage.Title ? 0 : run.Index/3);
        }

        private void TurnPage(int region)
        {
            PlayDetail(Detail.Paper);
            page=region;
            entry=Pages[page];
            for(int i=entry;i<Pages[page+1];i++) if(Found(i)) { entry=i; break; }
            if (page==0)
            {
                if (!hills)
                {
                    var backdrop=meadow.grass.parent.Find("Tepeler");
                    hills=backdrop ? backdrop.GetComponent<SpriteRenderer>().sprite.texture : cover;
                }
                habitatPhoto=hills;
            }
            else
            {
                if (!atlas) atlas=Resources.Load<Texture2D>("Habitat/wild");
                habitatPhoto=Resources.Load<Texture2D>(page==1 ? "Habitat/neriva" : "Habitat/morna");
            }
        }

        private void CloseBook()
        {
            if (overlay==Overlay.Journal && returnToReport) SetOverlay(Overlay.Report);
            else if (paused) LeavePause(true);
            else SetOverlay(Overlay.None);
        }

        private void BookInput(Keyboard k)
        {
            if (k.gKey.wasPressedThisFrame)
            {
                if (overlay==Overlay.Journal) CloseBook(); else OpenJournal();
                return;
            }
            if (overlay==Overlay.Report)
            {
                if (k.dKey.wasPressedThisFrame) { CloseBook(); return; }
                int row=Navigate(k,reviewRow+1,11)-1;
                if (row!=reviewRow) ReviewEvent(row);
                return;
            }
            if(k.leftArrowKey.wasPressedThisFrame) TurnPage((page+2)%3);
            if(k.rightArrowKey.wasPressedThisFrame) TurnPage((page+1)%3);
            SelectCard(Pages[page]+Navigate(k,entry-Pages[page],Pages[page+1]-Pages[page]));
        }

        private void SelectCard(int index)
        {
            if (entry==index) return;
            entry=index;
            PlayDetail(Detail.Paper);
        }

        private void DrawBook(float width,float height)
        {
            bookText ??= new GUIStyle(body){ fontSize=18,alignment=TextAnchor.MiddleLeft };
            bookStrong ??= new GUIStyle(centered){ fontSize=17,alignment=TextAnchor.MiddleLeft };
            bookCenter ??= new GUIStyle(centered){ fontSize=16 };
            bookTitle ??= new GUIStyle(bookStrong){ fontSize=31 };
            Box(new Rect(0,0,width,height),Pine,0);
            var save=GUI.matrix;
            float zoom=Mathf.Min(width/1050,height/625);
            GUI.matrix*=Matrix4x4.TRS(new Vector3((width-1050*zoom)/2,(height-625*zoom)/2,0),
                Quaternion.identity,new Vector3(zoom,zoom,1));
            if (overlay==Overlay.Report) DrawReview(); else DrawJournal();
            GUI.matrix=save;
        }

        private void Print(Rect rect,string value,GUIStyle style,Color color)
        {
            style.normal.textColor=color;
            GUI.Label(rect,PanelText(value),style);
        }

        private void BookRow(Rect r,System.Action action)
        {
            if (Tapped(r) && pendingAction==null)
                pendingAction=()=>{if (overlay!=Overlay.Journal) Effect("UI_Tiklama");action();};
        }

        private void Specimen(int i,float x,float y,float size)
        {
            if(i==10) { Place(Prop.Reed,x,y+size*.36f,size*.75f,size*.85f); return; }
            if(i<3)
            {
                var sprite=meadowIcons[i];
                Rect b=sprite.rect;
                float k=size*(i==2 ? 1.94f : 1)/Mathf.Max(b.width,b.height);
                var tex=sprite.texture;
                GUI.DrawTextureWithTexCoords(new Rect(x-b.width*k/2,y-b.height*k/2,b.width*k,b.height*k),
                    tex,new Rect(b.x/tex.width,b.y/tex.height,b.width/tex.width,b.height/tex.height));
                return;
            }
            Rect cell=Frames[(i<7 ? 6 : 13)-i];
            float w=size*Mathf.Min(1,cell.width/cell.height);
            float h=w*cell.height/cell.width;
            GUI.DrawTextureWithTexCoords(new Rect(x-w/2,y-h/2,w,h),atlas,CellUV(cell,false));
        }

        private void DrawJournal()
        {
            Print(new Rect(37,10,300,59),"Doğa günlüğü",bookTitle,Cream);
            Print(new Rect(326,19,230,44),$"{CountEntries(discoveries)} / {Entries.Length} canlı keşfedildi",bookStrong,Mint);
            DrawButton(new Rect(815,17,201,47),returnToReport ? "Kararlara dön" : "Kapat  [Esc]",CloseBook,false);
            Box(new Rect(24,80,1002,519),Jade,21);
            Box(new Rect(32,87,986,503),Gold,17);
            Box(new Rect(34,89,420,499),new Color(.94f,.918f,.79f),15);
            Box(new Rect(455,89,561,499),Paper,15);
            for(int i=0;i<7;i++)
            {
                float y=126+i*70;
                Box(new Rect(431,y,12,12),Ink,6);
                Box(new Rect(466,y,12,12),Ink,6);
                Box(new Rect(435,y+2,39,6),Gold,3);
            }
            for(int i=0;i<3;i++)
            {
                int n=i;
                var tab=new Rect(54+122*i,106,117,53);
                Box(tab,page==i ? Jade : new Color(.84f,.84f,.69f),10);
                Print(tab,Regions[i],bookCenter,page==i ? Cream : Ink);
                BookRow(tab,()=>{if (n!=page) TurnPage(n);});
            }
            Print(new Rect(60,168,365,33),Events[page*3].region,bookStrong,Jade);
            for(int i=Pages[page];i<Pages[page+1];i++)
            {
                int n=i;
                var r=new Rect(54,214+76*(i-Pages[page]),359,67);
                bool active=entry==i;
                Box(r,active ? Gold : r.Contains(Event.current.mousePosition) ? Color.white : Paper,12);
                if (Found(i)) Specimen(i,93,r.center.y,52);
                else Print(new Rect(73,r.y,40,r.height),"?",bookCenter,Jade);
                Print(new Rect(135,r.y,248,r.height),Found(i) ? Entries[i].name : "Henüz keşfedilmedi",bookStrong,Ink);
                if (active) Gem(389,r.center.y,8,Jade);
                BookRow(r,()=>SelectCard(n));
            }
            Print(new Rect(60,535,353,30),ShowKeys ? "Yön tuşlarıyla sayfaları gez." : "Bir bölgeye ve canlı kartına dokun.",bookCenter,Jade);
            Rect photo=new Rect(493,109,500,191);
            GUI.DrawTexture(photo,habitatPhoto,ScaleMode.ScaleAndCrop);
            Box(photo,new Color(.02f,.14f,.1f,.2f),0);
            Box(new Rect(653,114,180,180),new Color(1,.985f,.86f,.9f),90);
            if (!Found(entry))
            {
                Print(new Rect(731,160,45,85),"?",bookTitle,Jade);
                Print(new Rect(499,326,481,58),"Keşif bekliyor",bookTitle,Ink);
                Print(new Rect(499,389,465,95),Events[page*3].region+" bölgesindeki ışıklı noktada gözlem yap. Gördüğün canlılar bu sayfaya eklenecek.",bookText,Jade);
                return;
            }
            Specimen(entry,743,203,151);
            var card=Entries[entry];
            Print(new Rect(495,311,476,45),card.name,bookTitle,Ink);
            Print(new Rect(497,358,485,29),card.role,bookStrong,Jade);
            Print(new Rect(497,390,485,75),card.note,bookText,Ink);
            Box(new Rect(495,472,490,2),new Color(.76f,.73f,.54f),0);
            Print(new Rect(497,480,480,27),"Besin ağındaki yeri",bookStrong,Jade);
            Print(new Rect(497,507,485,73),card.link,bookText,Ink);
        }
    }
}
