using System;
using System.Linq;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFlyParenting.Ending
{
    public sealed class EndingPresentation : MonoBehaviour
    {
        Font font;
        float gazeSeconds;
        Transform root;
        Text text, titleText, gallerySummary, totals, selectionHint;
        readonly Text[] memoryLabels=new Text[3], memoryEffects=new Text[3];
        GameObject gallery;
        Action restart;
        GameState state;
        string collectedEndingId;
        public string CardText { get; private set; }
        public string GalleryText { get; private set; }
        public string SelectedRoom { get; private set; }
        public bool GalleryVisible=>gallery!=null && gallery.activeSelf;
        public static readonly string[] Rooms={"00_Prologue","01_Infant","03_Childhood","04_Adolescence","05_YoungAdult","06_MiddleAge"};
        static readonly string[] Names={"기억의 방","첫 손길","놀이터와 첫 약속","갈림길","자기 방","되돌아온 문"};
        public void Initialize(Font value,float dwell,Action restartAction)
        {
            font=value; gazeSeconds=dwell; restart=restartAction;
            root=CorridorUI.Canvas("Ending Card",transform,new Vector3(12,2.1f,12.2f),new Vector2(1020,680),.0015f,100).transform;
            UI.InterfaceSkin.Panel(root,"Panel",new Vector2(1020,680),Vector2.zero);
            UI.InterfaceSkin.Label(root,"Chapter",font,"엔딩",new Vector2(900,32),new Vector2(0,284),18,UI.InterfaceSkin.Secondary);
            titleText=UI.InterfaceSkin.Label(root,"Title",font,"",new Vector2(900,70),new Vector2(0,220),36);
            titleText.resizeTextForBestFit=true;titleText.resizeTextMinSize=30;titleText.resizeTextMaxSize=36;
            UI.InterfaceSkin.Rule(root,new Vector2(900,1),new Vector2(0,170));
            UI.InterfaceSkin.Label(root,"Memories heading",font,"주요 경험",new Vector2(520,38),new Vector2(-190,130),22,UI.InterfaceSkin.Secondary);
            for(int i=0;i<3;i++)
            {
                var row=UI.JournalUI.Rect(root,"Memory row "+i,new Vector2(530,88),new Vector2(-185,57-i*94));
                UI.InterfaceSkin.Rule(row,new Vector2(480,1),new Vector2(0,-44));
                memoryLabels[i]=UI.InterfaceSkin.Label(row,"Experience",font,"",new Vector2(480,40),new Vector2(0,19),25);
                memoryLabels[i].resizeTextForBestFit=true;memoryLabels[i].resizeTextMinSize=22;memoryLabels[i].resizeTextMaxSize=25;
                memoryEffects[i]=UI.InterfaceSkin.Label(row,"Changes",font,"",new Vector2(480,34),new Vector2(0,-20),18,UI.InterfaceSkin.Secondary);
            }
            var quote=UI.JournalUI.Rect(root,"Child letter",new Vector2(310,320),new Vector2(295,-10));
            UI.InterfaceSkin.Label(quote,"Child heading",font,"마지막 말",new Vector2(280,36),new Vector2(0,129),20,UI.InterfaceSkin.Secondary);
            text=UI.InterfaceSkin.Label(quote,"Result",font,"",new Vector2(280,240),new Vector2(0,-18),26);
            text.resizeTextForBestFit=true;text.resizeTextMinSize=22;text.resizeTextMaxSize=26;
            totals=UI.InterfaceSkin.Label(root,"Totals",font,"",new Vector2(900,36),new Vector2(0,-215),20,UI.InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
            Button(root,"회고 갤러리",new Vector2(-350,-273),()=>ShowGallery());
            Button(root,"수집 도감",new Vector2(0,-273),()=>
            {
                var owner=Comfort.ComfortController.Current;if(owner==null)return;
                owner.OpenCollection();
                if(owner.CollectionOpen) { owner.Collection.SelectTab(true);owner.Collection.SelectEntry(CollectionProgress.EndingIndex(collectedEndingId)); }
            });
            Button(root,"다시 시작",new Vector2(350,-273),restart);
            selectionHint=UI.InterfaceSkin.Label(root,"Selection hint",font,"",new Vector2(900,28),new Vector2(0,-317),17,UI.InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
            UI.JournalUI.Adapt(root.GetComponent<Canvas>(),new Vector2(1100,780),Vector2.one*.5f,Vector2.zero);
            root.gameObject.SetActive(false);
        }
        public void Show(GameState game,EndingDefinition definition,string childLine)
        {
            collectedEndingId=definition.endingId;
            state=game; var s=state.FinalYoungAdultSnapshot; var memories=EndingEvaluator.DecisiveExperiences(state.EventLog);
            string experiences=memories.Length==0 ? "수치 변화가 기록된 경험은 아직 없어요." : string.Join("\n",memories.Select((e,i)=>$"{i+1}. {e.label}  ·  S {e.stress:+0.##;-0.##;0} / R {e.rebellion:+0.##;-0.##;0} / T {e.trust:+0.##;-0.##;0}"));
            string hint=Wheelchair.DesktopControls.Current!=null && Wheelchair.DesktopControls.Current.IsDesktopMode ? "아래 버튼을 클릭해 다음 이야기를 선택하세요." : "버튼을 2초 바라보면 선택해요.";
            string body="결정적 경험\n"+experiences+"\n\n아이의 한마디\n“"+childLine+"”\n\n개입 "+s.Interventions+"회 · 자율 방문 "+s.AutonomousVisits+"회\n"+hint;
            CardText=definition.title+"\n\n"+body;
            titleText.text=definition.title; text.text="“"+childLine+"”";
            totals.text=$"개입 {s.Interventions}회   ·   자율 방문 {s.AutonomousVisits}회"; selectionHint.text=hint;
            for(int i=0;i<3;i++)
            {
                memoryLabels[i].transform.parent.gameObject.SetActive(i<memories.Length || i==0);
                memoryLabels[i].text=i<memories.Length ? $"{i+1:00}   {memories[i].label}" : i==0 ? "아직 기록된 경험이 없어요." : "";
                memoryEffects[i].text=i<memories.Length ? $"스트레스 {memories[i].stress:+0.##;-0.##;0}     반항 {memories[i].rebellion:+0.##;-0.##;0}     신뢰 {memories[i].trust:+0.##;-0.##;0}" : "";
            }
            PlaceAhead(root);root.gameObject.SetActive(true);
        }
        GazeAction Button(Transform parent,string label,Vector2 position,Action action)
        {
            bool again=label=="다시 시작";
            return UI.InterfaceSkin.Button(parent,label,font,label,again ? "rotate-ccw" : "book-open",
                new Vector2(330,46),position,action,gazeSeconds,false,!again,23);
        }

        public void ShowGallery()
        {
            root.gameObject.SetActive(false);
            if(gallery==null)
            {
                var canvas=CorridorUI.Canvas("Life Gallery",transform,new Vector3(12,2.1f,12.1f),new Vector2(1180,820),.0015f,100); gallery=canvas.gameObject;
                UI.InterfaceSkin.Panel(canvas.transform,"Panel",new Vector2(1180,820),Vector2.zero);

                UI.InterfaceSkin.Label(canvas.transform,"Title",font,"플레이 기록",new Vector2(1050,70),new Vector2(0,340),34);
                UI.InterfaceSkin.Label(canvas.transform,"Description",font,"방을 선택해 함께 지나온 경험을 읽어보세요",new Vector2(1050,40),new Vector2(0,271),23,UI.InterfaceSkin.Secondary);
                UI.InterfaceSkin.Rule(canvas.transform,new Vector2(1050,1),new Vector2(0,230));
                for(int i=0;i<Rooms.Length;i++)
                {
                    int index=i;
                    var item=UI.InterfaceSkin.Button(canvas.transform,"Miniature "+Rooms[i],font,Names[i],"door-open",new Vector2(340,64),new Vector2(-355,171-i*76),()=>SelectRoom(index),gazeSeconds,false,false,23);
                    UI.InterfaceSkin.Label(item.transform,"Chapter",font,(i+1).ToString("00"),new Vector2(34,32),new Vector2(143,0),16,UI.InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
                }
                UI.InterfaceSkin.Panel(canvas.transform,"Memory paper",new Vector2(680,456),new Vector2(185,-21),true);
                gallerySummary=UI.InterfaceSkin.Label(canvas.transform,"Summary",font,"",new Vector2(610,400),new Vector2(185,-21),26);
                gallerySummary.alignment=TextAnchor.UpperLeft;
                gallerySummary.resizeTextForBestFit=true;gallerySummary.resizeTextMinSize=21;gallerySummary.resizeTextMaxSize=26;
                Button(canvas.transform,"엔딩 카드",new Vector2(-270,-332),()=>{ gallery.SetActive(false); PlaceAhead(root);root.gameObject.SetActive(true); });
                Button(canvas.transform,"다시 시작",new Vector2(270,-332),restart);
                UI.JournalUI.Adapt(canvas,new Vector2(1280,920),Vector2.one*.5f,Vector2.zero);
            }
            PlaceAhead(gallery.transform);gallery.SetActive(true); SelectRoom(4);
        }
        static void PlaceAhead(Transform panel)
        {
            if(Wheelchair.DesktopControls.Current!=null && Wheelchair.DesktopControls.Current.IsDesktopMode)return;
            var viewer=Camera.main.transform;
            var forward=Vector3.ProjectOnPlane(viewer.forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.01f)forward=Vector3.forward;
            // Anchor once where the player is looking, including entry through the
            // west corridor. The result must not remain at a distant fixed seat.
            panel.position=viewer.position+forward*2.5f;
            panel.rotation=Quaternion.LookRotation(forward,Vector3.up);
            panel.localScale=Vector3.one*.0015f;
        }
        public void SelectRoom(int index)
        {
            if(index<0 || index>=Rooms.Length) throw new ArgumentOutOfRangeException(nameof(index));
            SelectedRoom=Rooms[index]; var recap=CorridorRecapModel.Build(state.EventLog,SelectedRoom,3);
            string lines=string.Join("\n",recap.Memories.Select(m=>m.Experience.displayName+" — "+m.Experience.narrative+(m.WasPushedAway ? " (중단된 기억)" : "")));
            if(recap.Memories.Length==0) lines=index==0 && state.EventLog.Any(e=>e.eventType=="prologue_complete") ? "알이 스스로 부화했다. 수치 변화와 개입이 없던 시간." : index==5 ? titleText.text : "이 방에는 방문으로 남은 경험이 없어요.";
            if(index==4 && !string.IsNullOrEmpty(state.FinalYoungAdultSnapshot.LastLetter)) lines+="\n마지막 편지: "+state.FinalYoungAdultSnapshot.LastLetter;
            GalleryText=Names[index]+"\n"+lines+"\n이 방의 개입 "+recap.InterventionCount+"회";
            gallerySummary.text=GalleryText;
        }
        public void Hide()=>root?.gameObject.SetActive(false);
    }
}
