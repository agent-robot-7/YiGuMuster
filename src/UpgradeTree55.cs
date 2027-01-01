using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // One instance per upgrade batch. Read the live tree; never infer a path
    // from translated names, culture, weapon type or the numeric troop tier.
    internal sealed class UpgradeTree55
    {
        private readonly Func<string,IEnumerable<string>> read;
        private readonly Dictionary<string,string[]> edges=new Dictionary<string,string[]>(StringComparer.Ordinal);
        private readonly Dictionary<string,Dictionary<string,int>> paths=
            new Dictionary<string,Dictionary<string,int>>(StringComparer.Ordinal);

        internal UpgradeTree55():this(NativeChildren){}
        internal UpgradeTree55(Func<string,IEnumerable<string>> children){read=children;}

        private static IEnumerable<string> NativeChildren(string id)
        {
            var unit=CharacterObject.Find(id);
            if(unit==null || unit.IsHero)yield break;
            var targets=unit.UpgradeTargets;
            if(targets==null)yield break;
            foreach(var child in targets)
                if(child!=null && !child.IsHero)yield return child.StringId;
        }

        private string[] Edges(string id)
        {
            if(String.IsNullOrWhiteSpace(id))return new string[0];
            string[] cached;
            if(edges.TryGetValue(id,out cached))return cached;
            var list=new List<string>();
            try
            {
                var found=read==null?null:read(id);
                if(found!=null)
                    foreach(var child in found)
                        if(!String.IsNullOrWhiteSpace(child) && child!=id && !list.Contains(child))
                            list.Add(child);
            }
            catch(Exception)
            {
                // A partial list could incorrectly make one branch look unique.
                list.Clear();
            }
            return edges[id]=list.ToArray();
        }

        internal string[] Children(string id){return (string[])Edges(id).Clone();}

        internal int Distance(string from,string target)
        {
            if(String.IsNullOrWhiteSpace(from) || String.IsNullOrWhiteSpace(target))return -1;
            if(from==target)return 0;
            Dictionary<string,int> distances;
            if(!paths.TryGetValue(from,out distances))
            {
                distances=new Dictionary<string,int>(StringComparer.Ordinal);
                distances.Add(from,0);
                var queue=new Queue<string>();
                queue.Enqueue(from);
                while(queue.Count>0)
                {
                    string id=queue.Dequeue();
                    foreach(string child in Edges(id))
                    {
                        if(distances.ContainsKey(child))continue;
                        distances.Add(child,distances[id]+1);
                        queue.Enqueue(child);
                    }
                }
                paths[from]=distances;
            }
            int steps;
            return distances.TryGetValue(target,out steps)?steps:-1;
        }
    }
}
