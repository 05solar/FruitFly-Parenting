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
        Text count,title,description,body,storyLabel,status;
        readonly GazeAction[] rows=new GazeAction[14];
        readonly Text[] numbers=new Text[14],marks=new Text[14];
        readonly GameObject[] selection=new GameObject[14];
        public static readonly Color LockedColor=new Color32(31,34,40,255);
        public static readonly Color CollectedColor=new Color32(39,78,71,255);
        public int VisibleEntryCount=>Total;
        GazeAction outfitsTab,endingsTab,storyPrevious,storyNext,rotateLeft,rotateRight;
        OutfitPreview preview;
        EndingDefinition ending;
        int selected=-1,storyPage;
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
            Label("Title","도감",new Vector2(440,56),new Vector2(-290,310),34);
            count=Label("Collection count","",new Vector2(680,32),new Vector2(-170,267),19,InterfaceSkin.Secondary);
            Button("닫기","닫기",new Vector2(104,44),new Vector2(458,310),close);
            outfitsTab=Button("의상 도감","의상",new Vector2(250,44),new Vector2(-385,210),()=>SelectTab(false));
            endingsTab=Button("엔딩 도감","엔딩",new Vector2(250,44),new Vector2(-121,210),()=>SelectTab(true));
            InterfaceSkin.Rule(transform,new Vector2(1,530),new Vector2(28,-25));
            for(int i=0;i<rows.Length;i++)
            {
                int index=i;var at=new Vector2(-385+(i%2)*264,142-(i/2)*69);
                rows[i]=Button("Collection entry "+i,"",new Vector2(250,60),at,()=>SelectEntry(index));
                var label=rows[i].GetComponentInChildren<Text>();label.alignment=TextAnchor.MiddleLeft;
                label.fontSize=19;label.rectTransform.sizeDelta=new Vector2(218,28);label.rectTransform.anchoredPosition=new Vector2(0,-10);
                numbers[i]=InterfaceSkin.Label(rows[i].transform,"Number",font,(i+1).ToString("00"),new Vector2(52,20),new Vector2(-83,17),14,InterfaceSkin.Secondary);
                marks[i]=InterfaceSkin.Label(rows[i].transform,"Acquired",font,"수집",new Vector2(64,20),new Vector2(77,17),13,new Color32(171,217,197,255),TextAnchor.MiddleRight);
                selection[i]=JournalUI.Panel(rows[i].transform,"Selected",new Vector2(3,40),new Vector2(-123,0),Color.white,0).gameObject;
            }
            title=Label("Entry title","",new Vector2(446,52),new Vector2(285,214),28);
            status=Label("Entry status","",new Vector2(446,30),new Vector2(285,172),18,InterfaceSkin.Secondary);
            var raw=JournalUI.Rect(transform,"Costume model",new Vector2(446,300),new Vector2(285,0)).gameObject.AddComponent<RawImage>();raw.raycastTarget=false;
            preview=gameObject.AddComponent<OutfitPreview>();preview.Build(raw);
            description=Label("Entry description","",new Vector2(446,105),new Vector2(285,-242),22);
            body=Label("Ending story","",new Vector2(440,280),new Vector2(285,10),27);body.alignment=TextAnchor.UpperLeft;
            storyLabel=Label("Story page","",new Vector2(200,40),new Vector2(285,-165),18,InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
            storyPrevious=Button("이야기 이전","‹ 이전",new Vector2(104,44),new Vector2(114,-165),()=>ReadStory(-1));
            storyNext=Button("이야기 다음","다음 ›",new Vector2(104,44),new Vector2(456,-165),()=>ReadStory(1));
            rotateLeft=Button("모델 왼쪽 회전","‹ 회전",new Vector2(104,40),new Vector2(114,-130),()=>preview.Rotate(-45));
            rotateRight=Button("모델 오른쪽 회전","회전 ›",new Vector2(104,40),new Vector2(456,-130),()=>preview.Rotate(45));
            Label("Collection footer","Esc / VR 왼손 Y   닫기",new Vector2(1020,28),new Vector2(0,-334),16,InterfaceSkin.Secondary,TextAnchor.MiddleRight);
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
            endings=showEndings;selected=0;
            for(int i=0;i<Total;i++)if(Unlocked(i)) { selected=i;break; }
            outfitsTab.SetSelected(!endings);endingsTab.SetSelected(endings);Refresh();
        }
        int Total=>endings ? EndingCatalog.Titles.Length:OutfitCatalog.All.Length;
        bool Unlocked(int index)=>endings ? progress.HasEnding("ending_"+(index+1).ToString("00")):progress.HasOutfit(OutfitCatalog.All[index].Id);
        void RenderList()
        {
            for(int i=0;i<rows.Length;i++)
            {
                rows[i].gameObject.SetActive(i<Total);if(i>=Total)continue;
                bool unlocked=Unlocked(i);
                rows[i].GetComponentInChildren<Text>().text=unlocked ? (endings ? EndingCatalog.Titles[i]:OutfitCatalog.All[i].Title):"???";
                rows[i].SetSurfaceColor(unlocked ? CollectedColor:LockedColor);
                rows[i].SetSelected(i==selected);selection[i].SetActive(i==selected);
                marks[i].gameObject.SetActive(unlocked);
                numbers[i].color=unlocked ? new Color32(171,217,197,255):InterfaceSkin.Secondary;
            }
        }
        public void SelectEntry(int index)
        {
            selected=Mathf.Clamp(index,0,Total-1);storyPage=0;RenderList();
            if(ending!=null)Destroy(ending);ending=null;
            bool unlocked=Unlocked(selected);
            status.text=unlocked ? "수집 완료":"";
            preview.Show(!endings && unlocked ? OutfitCatalog.All[selected]:null);
            rotateLeft.gameObject.SetActive(!endings && unlocked);rotateRight.gameObject.SetActive(!endings && unlocked);
            storyPrevious.gameObject.SetActive(endings && unlocked);storyNext.gameObject.SetActive(endings && unlocked);storyLabel.gameObject.SetActive(endings && unlocked);
            body.gameObject.SetActive(endings || !unlocked);
            if(!unlocked)
            {
                title.text="";body.text="???";body.alignment=TextAnchor.MiddleCenter;body.fontSize=40;
                description.text="";return;
            }
            body.alignment=TextAnchor.UpperLeft;body.fontSize=27;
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
