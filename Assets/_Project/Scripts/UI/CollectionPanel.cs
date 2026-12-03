using System;
using FruitFlyParenting.Core;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Fly;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFlyParenting.UI
{
    public sealed class CollectionPanel : MonoBehaviour
    {
        public const float Width=1100,Height=730;
        Font font;
        CollectionProgress progress;
        Text count,title,description,body,pageLabel,storyLabel,status;
        readonly GazeAction[] rows=new GazeAction[6];
        GazeAction outfitsTab,endingsTab,previous,next,storyPrevious,storyNext,rotateLeft,rotateRight;
        OutfitPreview preview;
        EndingDefinition ending;
        int page,selected=-1,storyPage;
        bool endings;
        public bool EndingsTab => endings;
        public string DetailTitle => title.text;
        public string DetailBody => body.text;
        public OutfitPreview Preview => preview;
        public int SelectedIndex => selected;
        public int StoryPage => storyPage;
        public void Build(Font face,Action close)
        {
            font=face;progress=CollectionProgress.Current;
            JournalUI.Panel(transform,"Collection surface",new Vector2(Width,Height),Vector2.zero,new Color32(22,24,27,255),4);
            Label("Title","도감",new Vector2(440,56),new Vector2(-290,300),34);
            count=Label("Collection count","",new Vector2(750,32),new Vector2(-135,253),20,InterfaceSkin.Secondary);
            Button("닫기","닫기",new Vector2(120,46),new Vector2(450,300),close);
            outfitsTab=Button("의상 도감","의상",new Vector2(210,48),new Vector2(-405,192),()=>SelectTab(false));
            endingsTab=Button("엔딩 도감","엔딩",new Vector2(210,48),new Vector2(-175,192),()=>SelectTab(true));
            InterfaceSkin.Rule(transform,new Vector2(1,520),new Vector2(-42,-40));
            for(int i=0;i<rows.Length;i++)
            {
                int row=i;
                rows[i]=Button("Collection entry "+i,"",new Vector2(440,58),new Vector2(-290,116-i*65),()=>SelectEntry(page*6+row));
                var text=rows[i].GetComponentInChildren<Text>();text.alignment=TextAnchor.MiddleLeft;text.rectTransform.anchoredPosition=new Vector2(10,0);text.fontSize=22;
            }
            previous=Button("목록 이전","‹",new Vector2(52,44),new Vector2(-484,-294),()=>ChangePage(-1));
            next=Button("목록 다음","›",new Vector2(52,44),new Vector2(-96,-294),()=>ChangePage(1));
            pageLabel=Label("Collection page","",new Vector2(260,42),new Vector2(-290,-294),19,InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
            title=Label("Entry title","",new Vector2(500,54),new Vector2(250,194),28);
            status=Label("Entry status","",new Vector2(500,30),new Vector2(250,150),18,InterfaceSkin.Secondary);
            var raw=JournalUI.Rect(transform,"Costume model",new Vector2(500,320),new Vector2(250,-32)).gameObject.AddComponent<RawImage>();raw.raycastTarget=false;
            preview=gameObject.AddComponent<OutfitPreview>();preview.Build(raw);
            description=Label("Entry description","",new Vector2(500,88),new Vector2(250,-251),23);
            body=Label("Ending story","",new Vector2(490,252),new Vector2(250,-6),28);body.alignment=TextAnchor.UpperLeft;
            storyLabel=Label("Story page","",new Vector2(240,40),new Vector2(250,-183),18,InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
            storyPrevious=Button("이야기 이전","‹ 이전",new Vector2(110,44),new Vector2(55,-183),()=>ReadStory(-1));
            storyNext=Button("이야기 다음","다음 ›",new Vector2(110,44),new Vector2(445,-183),()=>ReadStory(1));
            rotateLeft=Button("모델 왼쪽 회전","‹ 회전",new Vector2(110,40),new Vector2(55,-169),()=>preview.Rotate(-45));
            rotateRight=Button("모델 오른쪽 회전","회전 ›",new Vector2(110,40),new Vector2(445,-169),()=>preview.Rotate(45));
            Label("Collection footer","수집 기록은 새로 시작해도 유지됩니다.   ·   Esc / VR 왼손 Y  닫기",new Vector2(1020,30),new Vector2(0,-341),17,InterfaceSkin.Secondary);
            gameObject.AddComponent<InterfaceNavigation>();SelectTab(false);InterfaceSkin.KeepInFront(transform);
        }
        Text Label(string name,string value,Vector2 size,Vector2 at,int point,Color? color=null,TextAnchor align=TextAnchor.MiddleLeft)
            =>InterfaceSkin.Label(transform,name,font,value,size,at,point,color,align);
        GazeAction Button(string name,string value,Vector2 size,Vector2 at,Action action)
            =>InterfaceSkin.Button(transform,name,font,value,null,size,at,action,2,true,false,22);
        public void Refresh()
        {
            count.text=$"의상  {progress.OutfitCount} / {OutfitCatalog.All.Length}     ·     엔딩  {progress.EndingCount} / {EndingCatalog.Titles.Length}";
            RenderList();SelectEntry(selected<0 ? 0:selected);
        }
        public void SelectTab(bool showEndings)
        {
            endings=showEndings;page=0;selected=0;
            for(int i=0;i<Total;i++)if(Unlocked(i)) { selected=i;page=i/6;break; }
            outfitsTab.SetSelected(!endings);endingsTab.SetSelected(endings);Refresh();
        }
        int Total=>endings ? EndingCatalog.Titles.Length:OutfitCatalog.All.Length;
        bool Unlocked(int index)=>endings ? progress.HasEnding("ending_"+(index+1).ToString("00")):progress.HasOutfit(OutfitCatalog.All[index].Id);
        public void ChangePage(int delta)
        { page=Mathf.Clamp(page+delta,0,(Total-1)/6);RenderList();SelectEntry(page*6); }
        void RenderList()
        {
            for(int i=0;i<rows.Length;i++)
            {
                int index=page*6+i;rows[i].gameObject.SetActive(index<Total);if(index>=Total)continue;
                bool unlocked=Unlocked(index);
                rows[i].GetComponentInChildren<Text>().text=$"{index+1:00}   "+(unlocked ? (endings ? EndingCatalog.Titles[index]:OutfitCatalog.All[index].Title):"미발견")+(unlocked ? "   · 수집":"");
                rows[i].SetSelected(index==selected);
            }
            pageLabel.text=$"{page+1} / {(Total+5)/6}";previous.SetInteractable(page>0);next.SetInteractable(page<(Total-1)/6);
        }
        public void SelectEntry(int index)
        {
            selected=Mathf.Clamp(index,0,Total-1);page=selected/6;storyPage=0;RenderList();
            if(ending!=null)Destroy(ending);ending=null;
            bool unlocked=Unlocked(selected);
            status.text=unlocked ? "수집 완료":"아직 수집하지 않았습니다";
            preview.Show(!endings && unlocked ? OutfitCatalog.All[selected]:null);
            rotateLeft.gameObject.SetActive(!endings && unlocked);rotateRight.gameObject.SetActive(!endings && unlocked);
            storyPrevious.gameObject.SetActive(endings && unlocked);storyNext.gameObject.SetActive(endings && unlocked);storyLabel.gameObject.SetActive(endings && unlocked);
            body.gameObject.SetActive(endings || !unlocked);
            if(!unlocked)
            {
                title.text="미발견";body.text=endings ? "이야기를 마치면 이곳에 엔딩이 기록됩니다.\n\n수집한 엔딩의 대사를 언제든 다시 읽을 수 있습니다.":OutfitCatalog.All[selected].Hint;
                description.text="새로운 이야기를 이어 가며 채워 보세요.";return;
            }
            if(!endings)
            {
                var entry=OutfitCatalog.All[selected];title.text=entry.Title;description.text=entry.Description;body.text="";return;
            }
            ending=ScriptableObject.CreateInstance<EndingDefinition>();EndingCatalog.Configure(ending,selected+1);
            title.text=ending.title;description.text=ending.sceneLine;ReadStory(0);
        }
        public void ReadStory(int delta)
        {
            if(ending==null)return;
            storyPage=Mathf.Clamp(storyPage+delta,0,EndingStory.PageCount-1);
            body.text=EndingStory.Line(ending,storyPage,progress.ChildLine(ending.endingId)??ending.childLine);
            string who=EndingStory.Speaker(ending,storyPage);
            storyLabel.text=$"{(string.IsNullOrEmpty(who) ? "이야기":who)}   {storyPage+1} / {EndingStory.PageCount}";
            storyPrevious.SetInteractable(storyPage>0);storyNext.SetInteractable(storyPage<EndingStory.PageCount-1);
        }
        void OnDestroy() { if(ending!=null)Destroy(ending); }
    }
}
