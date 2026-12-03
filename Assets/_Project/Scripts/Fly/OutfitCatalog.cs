using FruitFlyParenting.Corridor;

namespace FruitFlyParenting.Fly
{
    public sealed class OutfitEntry
    {
        public readonly string Id,Title,Description,Hint;
        public readonly LifeStage Stage;
        public readonly bool Alternative;
        public OutfitEntry(string id,string title,string description,string hint,LifeStage stage,bool alternative=false)
        { Id=id;Title=title;Description=description;Hint=hint;Stage=stage;Alternative=alternative; }
    }
    public static class OutfitCatalog
    {
        public static readonly OutfitEntry[] All={
            new OutfitEntry("infant","처음의 턱받이","크림색 옷과 살구색 턱받이. 함께 보낸 첫날의 옷입니다.","유아기의 초파리를 만나 보세요.",LifeStage.Infant),
            new OutfitEntry("childhood","파란 모자","파란 조끼와 앞으로 쓴 모자. 세상을 탐험할 준비가 됐습니다.","아동기의 초파리를 만나 보세요.",LifeStage.Childhood),
            new OutfitEntry("adolescence_uniform","단정한 교복","짙은 남색 조끼와 밝은 셔츠 깃, 금색 넥타이.","청소년기의 기본 의상을 만나 보세요.",LifeStage.Adolescence),
            new OutfitEntry("adolescence_alternative","나만의 스타일","붉은 조끼와 거꾸로 쓴 모자, 커다란 가방. 스스로 고른 모습입니다.","어린 시절의 스트레스가 청소년기의 의상에 영향을 줍니다.",LifeStage.Adolescence,true),
            new OutfitEntry("youngadult","여행자의 스카프","민트색 조끼와 긴 스카프, 가방. 자신만의 길을 찾아갑니다.","청년기의 초파리를 만나 보세요.",LifeStage.YoungAdult),
            new OutfitEntry("middleage","오랜 날의 안경","크림색 조끼와 둥근 안경. 함께한 시간이 쌓였습니다.","엔딩 하나를 끝까지 확인해 보세요.",LifeStage.MiddleAge),
            new OutfitEntry("starlight","별빛의 약속","남색 옷과 금색 별 장식, 붉은 망토. 오래 간직한 꿈을 입었습니다.","별빛 의상이 등장하는 엔딩을 수집해 보세요.",LifeStage.MiddleAge,true)
        };
        public static OutfitEntry Find(string id) { foreach(var e in All)if(e.Id==id)return e;return null; }
        public static OutfitEntry ForStage(LifeStage stage,bool alternative=false)
        { foreach(var e in All)if(e.Stage==stage && e.Alternative==alternative)return e;return null; }
    }
}
