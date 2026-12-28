using UnityEngine;
using UnityEngine.InputSystem;

namespace Terra
{
    public sealed partial class TerraPrototype
    {
        private bool recalling;
        private Vector2 openingScroll;
        private GUIStyle openingText, openingTitle, openingMeta;
        private bool VoicedOpening => Speaking && currentLine!=null &&
            currentLine.EndsWith("_giris",System.StringComparison.Ordinal);
        private bool OpeningVisible => run.ReadingOpening || VoicedOpening;

        // The normal speech queue owns both clips, including skip permissions and disposal.
        private void BeginOpening()
        {
            recalling=false;
            openingScroll=Vector2.zero;
            string line=VoiceId+"_giris";
            run.ReadingOpening=!Resources.Load<AudioClip>("Ses/"+line);
            if (!run.ReadingOpening) Speak(line,VoiceId+"_ada");
        }

        private void RecallOpening()
        {
            if (run.Stage!=Stage.Explore || Speaking || overlay!=Overlay.None || arriving) return;
            openingScroll=Vector2.zero;
            walkTarget=null;
            walkToLight=steering=seekStation=false;
            noteUntil=0;
            recalling=run.ReadingOpening=true;
        }

        private void ReadOpeningInput(Keyboard keys)
        {
            // Actions from the card are applied once, outside IMGUI's layout/repaint passes.
            var action=pendingAction;
            pendingAction=null;
            if (action!=null) { action(); return; }
            if (keys!=null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame ||
                keys.spaceKey.wasPressedThisFrame)) DismissOpening();
        }

        private void DismissOpening()
        {
            if (!run.ReadingOpening) return;
            run.ReadingOpening=false;
            pendingAction=null;
            trackingTouch=fingerHeld=fingerUp=false;
            speechEndFrame=Time.frameCount;
            if (!recalling) Speak(VoiceId+"_ada");
            recalling=false;
        }

        private void DrawOpening(float width,float height)
        {
            const float w=828, inset=40, textWidth=w-2*inset-20;
            openingMeta ??=new GUIStyle(heading){fontSize=18,alignment=TextAnchor.MiddleLeft};
            openingTitle ??=new GUIStyle(centered){fontSize=34,alignment=TextAnchor.MiddleLeft};
            openingText ??=new GUIStyle(body){fontSize=22,normal={textColor=Ink}};
            var text=new GUIContent(PanelText(Story.opening));
            float contentHeight=openingText.CalcHeight(text,textWidth)+6;
            float readingHeight=Mathf.Min(336,contentHeight);
            float h=readingHeight+229;
            float foot=h-82;
            var card=new Rect((width-w)*.5f,(height-h)*.5f,w,h);

            Box(new Rect(0,0,width,height),new Color(.015f,.075f,.068f,.49f),0);
            Box(new Rect(card.x,card.y+9,w,h),new Color(.01f,.05f,.04f,.33f),26);
            Box(card,Gold,26);
            BeginControls(card);
            Box(new Rect(2,2,w-4,h-4),Pine,24);
            GUI.Label(new Rect(inset,16,640,33),$"{Story.region}   •   Olay {Story.number} / 3",openingMeta);
            GUI.Label(new Rect(inset-1,48,w-2*inset,51),Story.title,openingTitle);
            Box(new Rect(2,114,w-4,h-116),Paper,24);
            Box(new Rect(2,114,w-4,28),Paper,0);
            var area=new Rect(inset,138,w-2*inset,readingHeight);
            if (contentHeight>readingHeight)
            {
                DragText(area,ref openingScroll,contentHeight);
                openingScroll=GUI.BeginScrollView(area,openingScroll,new Rect(0,0,textWidth,contentHeight));
                GUI.Label(new Rect(0,0,textWidth,contentHeight),text,openingText);
                GUI.EndScrollView();
            }
            else GUI.Label(new Rect(inset,138,textWidth,contentHeight),text,openingText);

            Box(new Rect(inset,foot,w-inset*2,1.5f),new Color(.28f,.39f,.23f,.25f),1);
            var status=new Rect(inset,foot+15,w-2*inset,49);
            if (VoicedOpening) SpeechStatus(status);
            else if (recalling)
                DrawButton(new Rect((w-257)/2,foot+15,257,49),"Kapat  [Esc]",DismissOpening);
            else
            {
                DrawButton(new Rect(inset,foot+15,208,49),"Duraklat  [Esc]",PauseGame,false);
                DrawButton(new Rect(w-inset-307,foot+15,307,49),"Keşfe Başla  [Enter]",DismissOpening);
            }
            EndControls();

            // Gem rotates in canvas coordinates, outside the card's local GUI group.
            for (int i=0;i<3;i++)
            {
                float x=card.xMax-inset-63+27*i;
                Gem(x,card.y+33,14,i<Story.number ? Gold : Mint);
                if (i>=Story.number) Gem(x,card.y+33,9,Pine);
            }
        }
    }
}
