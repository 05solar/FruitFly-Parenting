using System.Linq;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Data;
using FruitFlyParenting.Fly;
using NUnit.Framework;
using UnityEngine;

namespace FruitFlyParenting.Tests.EditMode
{
    public class ApplePreferenceTests
    {
        GameBalanceConfig config;GameState state;
        [SetUp] public void Setup(){config=ScriptableObject.CreateInstance<GameBalanceConfig>();state=new GameState(config,42);}
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(config);
        [TestCase(LifeStage.Infant,0f)]
        [TestCase(LifeStage.YoungAdult,200f)]
        public void SmallItemRewardRaisesOnlyItsOwnChanceAndKeepsExploration(LifeStage stage,float elapsed)
        {
            var model=new ItemChoiceModel(config,state,new SystemRandomSource(new System.Random(42)));
            var choices=new[]{new ItemChoiceCandidate("chair",new[]{TagDefinitions.Rest}),new ItemChoiceCandidate("bed",new[]{TagDefinitions.Rest}),new ItemChoiceCandidate("desk",new[]{TagDefinitions.Study})};
            double before=model.Evaluate(choices,null,stage,elapsed).Candidates[0].Probability;
            state.Preferences.RewardApple("chair");
            var decision=model.Evaluate(choices,null,stage,elapsed);
            Assert.That(decision.Candidates[0].Probability,Is.GreaterThan(before).And.LessThan(before+.03));
            Assert.That(state.Preferences.GetItemAffinity("bed"),Is.Zero);
            Assert.That(state.Preferences.GetPreference(TagDefinitions.Rest),Is.Zero);
            for(int i=0;i<200;i++)state.Preferences.RewardApple("chair");
            Assert.That(state.Preferences.GetItemAffinity("chair"),Is.EqualTo(.8f).Within(.0001));
            Assert.That(model.Evaluate(choices,null,stage,elapsed).Candidates.All(c=>c.Probability>.1),Is.True);
            Assert.That(model.Evaluate(choices,"chair",stage,elapsed).Candidates.Any(c=>c.Id=="chair"),Is.False);
        }
        [Test] public void RewardSurvivesSaveButOldSavesAndNewRunsHaveNoAffinity()
        {
            state.Preferences.RewardApple("infant_bed");
            var json=JsonUtility.ToJson(state.ToSaveData());
            var loaded=GameState.FromSaveData(config,JsonUtility.FromJson<GameStateSaveData>(json));
            Assert.That(loaded.Preferences.GetItemAffinity("infant_bed"),Is.EqualTo(.08f).Within(.0001));
            var old=state.ToSaveData();old.itemAffinities=null;
            Assert.That(GameState.FromSaveData(config,old).Preferences.GetItemAffinity("infant_bed"),Is.Zero);
            Assert.That(new GameState(config,43).Preferences.GetItemAffinity("infant_bed"),Is.Zero);
        }
    }
}
