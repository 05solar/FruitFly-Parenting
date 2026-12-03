using System;
using System.Collections.Generic;
using System.Linq;
using FruitFlyParenting.Ending;
using UnityEngine;

namespace FruitFlyParenting.Core
{
    // Independent of checkpoints, new games and settings resets.
    public sealed class CollectionProgress
    {
        public const string DefaultKey="FruitFlyParenting.Collection.v1";
        [Serializable] sealed class Data { public int version=1; public List<string> outfits=new List<string>(); public List<Memory> endings=new List<Memory>(); }
        [Serializable] public sealed class Memory { public string id,childLine; }
        static CollectionProgress current;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime()=>current=null;
        public static CollectionProgress Current => current ?? (current=new CollectionProgress(Application.isEditor ? DefaultKey+".editor":DefaultKey));
        public static void UseSessionKey(string key) => current=key==null ? null:new CollectionProgress(key);
        readonly string key;
        Data data;
        public int OutfitCount => data.outfits.Count;
        public int EndingCount => data.endings.Count;
        public CollectionProgress(string storageKey)
        {
            key=storageKey;
            try { data=JsonUtility.FromJson<Data>(PlayerPrefs.GetString(key,"")); } catch(ArgumentException) { }
            if(data==null)data=new Data();
            data.outfits=(data.outfits??new List<string>()).Where(id=>Fly.OutfitCatalog.Find(id)!=null).Distinct().ToList();
            data.endings=(data.endings??new List<Memory>()).Where(m=>m!=null && EndingIndex(m.id)>=0).GroupBy(m=>m.id).Select(g=>g.First()).ToList();
        }
        public bool HasOutfit(string id)=>data.outfits.Contains(id);
        public bool HasEnding(string id)=>data.endings.Any(m=>m.id==id);
        public string ChildLine(string id)=>data.endings.FirstOrDefault(m=>m.id==id)?.childLine;
        public bool UnlockOutfit(string id)
        {
            if(Fly.OutfitCatalog.Find(id)==null || HasOutfit(id))return false;
            data.outfits.Add(id);Save();return true;
        }
        public bool UnlockEnding(string id,string childLine)
        {
            if(EndingIndex(id)<0 || HasEnding(id))return false;
            data.endings.Add(new Memory { id=id,childLine=childLine });Save();return true;
        }
        public static int EndingIndex(string id)
        {
            for(int i=0;i<EndingCatalog.Titles.Length;i++)if(id=="ending_"+(i+1).ToString("00"))return i;
            return -1;
        }
        public void ImportCompletedMemories(GameState state)
        {
            if(state==null)return;
            foreach(var entry in state.EventLog)
                if(entry.eventType=="ending_card")
                {
                    int i=EndingIndex(entry.payload);
                    if(i>=0)
                    {
                        UnlockEnding(entry.payload,EndingCatalog.Lines[i]);UnlockOutfit("middleage");
                        if(i==1)UnlockOutfit("starlight");
                    }
                }
        }
        void Save() { PlayerPrefs.SetString(key,JsonUtility.ToJson(data));PlayerPrefs.Save(); }
    }
}
