using System.Text;
using UnityEngine;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        // Keep failed attempts across a region restart, but count each restored event once.
        private readonly int[,] picks=new int[9,3];
        private readonly bool[] solved=new bool[10], firstPass=new bool[10];
        private readonly int[] errors=new int[10];
        private int reviewStart;
        private int insectErrors, plantErrors, reasonErrors, reviewRow;
        private Vector2 reviewScroll;
        private string reviewText, reviewTopic;
        private static readonly string[] Outcomes =
        {
            "Besin Zinciri Dengesi",
            "Yaşam Alanı ve Çevre Koşulları (Su, Zemin, Işık)",
            "Çoklu Baskı ve Besin Ağı"
        };
        private GUIStyle eventRow;
        private bool HasReport => !FreeSurvey && (run.Stage==Stage.Lost || (run.Stage==Stage.Complete && finished));

        private void ResetReview()
        {
            System.Array.Clear(picks,0,picks.Length);
            System.Array.Clear(errors,0,errors.Length);
            System.Array.Clear(solved,0,solved.Length);
            System.Array.Clear(firstPass,0,firstPass.Length);
            insectErrors=plantErrors=reasonErrors=seenThisRun=newEntries=0;
        }

        private void RecordChoice(int option)
        {
            int row=run.Index;
            picks[row,option]++;
            if (!run.Choice.correct) errors[row]++;
            else if (!solved[row])
            {
                solved[row]=true;
                firstPass[row]=errors[row]==0;
            }
        }

        private void RecordPond(int reason)
        {
            if (finished)
            {
                solved[9]=true;
                firstPass[9]=errors[9]==0;
                return;
            }
            errors[9]++;
            if(insects!=1) insectErrors++;
            if(plants!=-1) plantErrors++;
            if(explanation!=reason) reasonErrors++;
        }

        private void OpenReport()
        {
            if (!HasReport || Speaking) return;
            SetOverlay(Overlay.Report);
            ReviewEvent(reviewStart==9 ? 9 : -1);
        }

        private void ReviewEvent(int row)
        {
            reviewRow=row;
            reviewScroll=Vector2.zero;
            if (row<0) return; // The summary has no selected event.
            reviewTopic=row==9 ? "Besin zincirinde tahmin ve gerekçe" : Events[row].topic;
            if (reviewTopic=="Abiyotik / Çevresel Etken") reviewTopic="Cansız Çevre Koşulları (Su Akışı)";
            var text=new StringBuilder();
            if (row<reviewStart) text.Append("Bu aşama seçtiğin başlangıç noktasından önceydi.");
            else if (!solved[row] && errors[row]==0)
                text.Append("Bu aşamaya henüz ulaşmadın.");
            else if(row==9)
            {
                var pond=eventData.challenge;
                text.AppendLine(pond.prompt).AppendLine();
                text.AppendLine("Doğru tahmin   /   Çekirge artar, ot azalır.");
                text.AppendLine(pond.explanations[pond.correctReason]).AppendLine();
                text.AppendLine($"Hatalı deneme   {errors[9]}");
                text.Append($"Çekirge tahmini   {insectErrors}     Ot tahmini   {plantErrors}     Gerekçe   {reasonErrors}");
            }
            else
            {
                var choices=Events[row].choices;
                string reflection=null;
                for(int i=0;i<choices.Length;i++)
                {
                    var option=choices[i];
                    if (!option.correct || picks[row,i]==0) continue;
                    reflection=option.reflection;
                    text.AppendLine("Doğru kararın").AppendLine(option.label).AppendLine();
                    text.AppendLine(option.result).AppendLine();
                }
                for(int i=0;i<choices.Length;i++)
                {
                    var option=choices[i];
                    if(option.correct || picks[row,i]==0) continue;
                    text.AppendLine($"Hatalı seçim   /   {picks[row,i]} kez").AppendLine(option.label).AppendLine();
                    text.AppendLine(option.result).AppendLine();
                }
                if (solved[row] && !string.IsNullOrWhiteSpace(reflection))
                    text.AppendLine("Ada’nın çıkarımı").Append(reflection);
            }
            reviewText=PanelText(text.ToString().TrimEnd());
        }

        // An event contributes once. A later replay does not change the original first-pass result.
        private (int total,int solvedCount,int first,int mistakes) OutcomeCounts(int number)
        {
            int total=0, count=0, first=0, mistakes=0;
            for (int i=reviewStart;i<Events.Count;i++)
            {
                if (Events[i].number!=number) continue;
                total++;
                if (solved[i]) count++;
                if (firstPass[i]) first++;
                mistakes+=errors[i];
            }
            return (total,count,first,mistakes);
        }

        private void DrawOutcomes()
        {
            Print(new Rect(484,151,521,39),"Bölge olayları   •   Gölet ayrı değerlendirilir",bookStrong,Jade);
            for (int i=0;i<Outcomes.Length;i++)
            {
                var (total,count,first,mistakes)=OutcomeCounts(i+1);
                float y=193+97*i;
                Box(new Rect(484,y,518,2),Gold,0);
                Print(new Rect(484,y+9,521,34),Outcomes[i],bookStrong,Ink);
                if (total==0)
                {
                    Print(new Rect(484,y+44,521,34),"Bu rotada yer almıyor.",bookText,Jade);
                    continue;
                }
                Print(new Rect(484,y+44,122,34),$"Çözülen  {count}/{total}",bookStrong,Jade);
                Print(new Rect(608,y+44,154,34),$"İlk denemede  {first}",bookStrong,Jade);
                Print(new Rect(765,y+44,144,34),$"Düzeltilen  {count-first}",bookStrong,Jade);
                Print(new Rect(912,y+44,92,34),$"Hata  {mistakes}",bookStrong,Ink);
            }
        }

        private void DrawReview()
        {
            eventRow ??= new GUIStyle(bookStrong){fontSize=15,wordWrap=false};
            int correct=0, clean=0, wrong=0;
            bool recovered=false;
            for(int i=reviewStart;i<10;i++)
            {
                if(solved[i]) correct++;
                if(firstPass[i]) clean++;
                wrong+=errors[i];
                if(solved[i] && !firstPass[i]) recovered=true;
            }
            Print(new Rect(29,8,556,60),"Yolculuğun değerlendirmesi",bookTitle,Cream);
            DrawButton(new Rect(603,14,206,47),"Doğa günlüğü  [G]",OpenJournal,false);
            DrawButton(new Rect(820,14,204,47),run.Stage==Stage.Lost ? "Geri dön  [Esc]" : "Finale dön  [Esc]",CloseBook);
            Box(new Rect(25,77,999,54),Jade,15);
            Print(new Rect(43,78,248,52),$"Doğru karar   {correct} / {10-reviewStart}",bookStrong,Cream);
            Print(new Rect(297,78,240,52),$"İlk denemede   {clean}",bookStrong,Mint);
            Print(new Rect(536,78,228,52),$"Hatalı deneme   {wrong}",bookStrong,Gold);
            Print(new Rect(771,78,230,52),$"Keşif   {CountEntries(seenThisRun)} / {Entries.Length}",bookStrong,Cream);
            DrawButton(new Rect(25,144,424,41),"Kazanım Özeti",()=>ReviewEvent(-1),reviewRow<0);
            for(int i=0;i<10;i++)
            {
                int row=i;
                Rect r=new Rect(25,190+i*31,424,28);
                bool active=i==reviewRow;
                Box(r,active ? Gold : r.Contains(Event.current.mousePosition) ? Jade : new Color(.042f,.21f,.187f),7);
                string title=i==9 ? "Gölet tahmini" : Events[i].title;
                string mark=i<reviewStart ? "Atlandı" : errors[i]>0 ? $"{errors[i]} hata" : solved[i] ? "Doğru" : "-";
                Color tint=active ? Ink : solved[i] || errors[i]>0 ? Cream : Mint;
                Print(new Rect(37,r.y,27,28),$"{i+1:00}",bookCenter,tint);
                Print(new Rect(74,r.y,291,28),title,eventRow,tint);
                Print(new Rect(365,r.y,80,28),mark,bookCenter,active ? Ink : errors[i]>0 ? Gold : Mint);
                BookRow(r,()=>ReviewEvent(row));
            }
            Box(new Rect(464,145,560,348),Paper,16);
            if (reviewRow<0) DrawOutcomes();
            else DrawReviewDetails();
            Print(new Rect(28,498,660,42),"Başarıların",bookStrong,Cream);
            int earned=0;
            void Badge(string name)
            {
                float x=26+earned++*167;
                Box(new Rect(x,541,162,62),Jade,12);
                Gem(x+20,572,14,Gold);
                Gem(x+20,572,6,Pine);
                Print(new Rect(x+34,541,120,62),name,bookCenter,Cream);
            }
            for(int i=reviewStart;i<9;i+=3)
                if(solved[i] && solved[i+1] && solved[i+2]) Badge(Regions[i/3]+" koruyucusu");
            if (CountEntries(seenThisRun)==Entries.Length) Badge("Doğa bilgini");
            if (recovered) Badge("Pes etmedin");
            if (solved[9]) Badge(clean==10 && wrong==0 ? "Kusursuz yolculuk" : "Gölet uzmanı");
            if(earned==0) Print(new Rect(28,540,951,54),"İlk rozetin için bir bölgedeki üç olayı tamamla.",bookText,Mint);
        }

        private void DrawReviewDetails()
        {
            string region=reviewRow==9 ? "Gölet" : Events[reviewRow].region;
            string status=reviewRow<reviewStart ? "Atlandı" : firstPass[reviewRow] ? "İlk denemede doğru" : solved[reviewRow] ? "Düzelttin" :
                errors[reviewRow]>0 ? "Yeniden dene" : "Bekliyor";
            Print(new Rect(484,151,517,30),region+"    /    "+status,bookStrong,Jade);
            Print(new Rect(484,181,517,30),reviewTopic,bookStrong,Ink);
            Box(new Rect(484,218,516,2),Gold,0);
            bookText.normal.textColor=Ink;
            float h=bookText.CalcHeight(new GUIContent(reviewText),493)+10;
            var area=new Rect(484,228,524,249);
            DragText(area,ref reviewScroll,h);
            reviewScroll=GUI.BeginScrollView(area,reviewScroll,new Rect(0,0,493,h));
            GUI.Label(new Rect(0,0,493,h),reviewText,bookText);
            GUI.EndScrollView();
        }
    }
}
