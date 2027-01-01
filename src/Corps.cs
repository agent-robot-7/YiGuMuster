using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace YiGuMuster
{
    // Terms refer to the immutable, chronological index of the original reports.
    // [From,Until) avoids double credit even for two transfers on the same day.
    internal sealed class CorpsTerm
    {
        internal int No,From,Until=-1;
    }

    internal sealed class CorpsUnit
    {
        internal string Name,Date,ChiefId="",ChiefName="",DeputyId="",DeputyName="";
        internal int Founders;
        internal readonly List<CorpsTerm> Terms=new List<CorpsTerm>();
        internal readonly Dictionary<int,CorpsTerm> Last=new Dictionary<int,CorpsTerm>();
        internal void Add(CorpsTerm term)
        {
            Terms.Add(term);
            Last[term.No]=term;
        }
    }

    internal sealed partial class Book
    {
        internal readonly List<CorpsUnit> Corps=new List<CorpsUnit>();
        private readonly Dictionary<int,CorpsUnit> serving=new Dictionary<int,CorpsUnit>();

        private bool OwnSoldier(Person p)
        {
            return p!=null && p.No>0 && p.No<=All.Count && ReferenceEquals(p,All[p.No-1]);
        }

        internal static bool CorpsEligible(Person p)
        {
            return p!=null && (p.Active || p.Stationed || p.Detached ||
                (p.Exit==Commission.Granted && (p.Career==null || p.Career.End<0)));
        }

        internal CorpsUnit CorpsOf(Person p)
        {
            CorpsUnit u;
            return OwnSoldier(p) && CorpsEligible(p) && serving.TryGetValue(p.No,out u)?u:null;
        }

        internal bool AvailableForCorps(Person p)
        {
            return OwnSoldier(p) && CorpsEligible(p) && !serving.ContainsKey(p.No);
        }

        internal List<Person> CorpsMembers(CorpsUnit unit,bool history=false)
        {
            if(unit==null || !Corps.Contains(unit))return new List<Person>();
            return unit.Last.Keys.OrderBy(n=>n).Select(n=>All[n-1]).Where(p=>history || CorpsOf(p)==unit).ToList();
        }

        private static bool ValidCorpsName(string name)
        {
            return !String.IsNullOrWhiteSpace(name) && name.Length<=8 && name.Trim()==name &&
                !name.Any(c=>Char.IsControl(c) || Char.IsSurrogate(c) || "{}<>".Contains(c));
        }
        private string CorpsNameError(string name,CorpsUnit self)
        {
            if(!ValidCorpsName(name))return "营名限 1 至 8 字，不支持换行或特殊标记。";
            if(Corps.Any(u=>u!=self && String.Equals(u.Name,name,StringComparison.OrdinalIgnoreCase)))
                return "已有同名部曲，请换一个营名。";
            return null;
        }

        internal string NameCorps(CorpsUnit unit,string name)
        {
            if(unit==null || !Corps.Contains(unit))return "请先选择部曲。";
            name=(name??"").Trim();
            string error=CorpsNameError(name,unit);
            if(error==null)unit.Name=name;
            return error;
        }

        // Officers are captions on a muster record. No native hero references or
        // formation slots are saved or altered. Their stats require a real term.
        internal string OfficerCorps(CorpsUnit unit,bool deputy,string heroId,string name,string date="任免")
        {
            if(unit==null || !Corps.Contains(unit))return "请先选择部曲。";
            heroId=(heroId??"").Trim();name=(name??"").Trim();
            if(DeputyToken51(heroId) || (heroId.Length==0)!=(name.Length==0) || heroId.Length>512 || name.Length>256 ||
               heroId.Any(Char.IsControl) || name.Any(Char.IsControl))return "武将身份不完整。";
            if(heroId.Length>0)
            {
                foreach(var u in Corps)
                    if(((u!=unit || deputy) && u.ChiefId==heroId) || ((u!=unit || !deputy) && u.DeputyId==heroId))
                        return "该武将已在"+u.Name+"任职，请先卸任。";
                var soldier=All.FirstOrDefault(p=>p.Exit==Commission.Granted && p.HeroId==heroId);
                if(soldier!=null)
                {
                    if(!CorpsEligible(soldier))return "该武将已故。";
                    var previous=CorpsOf(soldier);
                    if(previous!=null && previous!=unit)return "该武将隶属"+previous.Name+"，请先从原营调离。";
                }
            }
            if(deputy)
            {
                var prior=SoldierDeputy51(unit);
                if(prior!=null)prior.Note(date,"卸任 · "+unit.Name+"副将");
                unit.DeputyId=heroId;unit.DeputyName=name;
            }
            else {unit.ChiefId=heroId;unit.ChiefName=name;}
            return null;
        }

        // Older callers may pass transfer. Only LeaveCorps can close an active term.
        internal string CreateCorps(string name,string date,IEnumerable<Person> people,bool transfer=false)
        {
            name=(name??"").Trim();
            string error=CorpsNameError(name,null);
            if(error!=null)return error;
            var unit=new CorpsUnit{Name=name,Date=date??""};
            error=JoinCorps(unit,date,people,true);
            if(error!=null)return error;
            unit.Founders=unit.Terms.Count;
            Corps.Add(unit);
            return null;
        }

        internal string EnlistCorps(CorpsUnit unit,string date,IEnumerable<Person> people,bool transfer=false)
        {
            if(unit==null || !Corps.Contains(unit))return "请先选择部曲。";
            return JoinCorps(unit,date,people,false);
        }

        private string JoinCorps(CorpsUnit unit,string date,IEnumerable<Person> people,bool founding)
        {
            if(people==null)return "请先选人。";
            var group=people.Distinct().ToList();
            if(group.Count==0)return "请先选人。";
            if(group.Any(p=>!OwnSoldier(p) || !CorpsEligible(p)))return "选中者有已故、离队或无效军籍，请重新选人。";
            group.RemoveAll(p=>!AvailableForCorps(p));
            if(group.Count==0)return "所选人员均已有营籍，请先从原营调离。";
            // All validation precedes edits, including the check for existing officer duties.
            foreach(var p in group)
                if(p.Exit==Commission.Granted && !String.IsNullOrEmpty(p.HeroId))
                {
                    var assigned=Corps.FirstOrDefault(u=>u!=unit && (u.ChiefId==p.HeroId || u.DeputyId==p.HeroId));
                    if(assigned!=null)return p.Name+"在"+assigned.Name+"任职，请先卸任。";
                }
            foreach(var p in group)
            {
                unit.Add(new CorpsTerm{No=p.No,From=Reports.Count});
                serving.Add(p.No,unit);
                p.Note(date,(founding?"参与组建":"编入")+unit.Name+
                    (founding?" · 开营元老":""));
            }
            return null;
        }

        internal string LeaveCorps(CorpsUnit unit,string date,IEnumerable<Person> people)
        {
            if(unit==null || !Corps.Contains(unit))return "请先选择部曲。";
            var group=people==null?new List<Person>():people.Distinct().ToList();
            if(group.Count==0)return "请先选人。";
            if(group.Any(p=>CorpsOf(p)!=unit))return "选中者有非本营成员，请重新选人。";
            if(group.Any(IsDeputy51))return "选中者仍任本营副将，请先卸任。";
            if(group.Any(p=>p.Exit==Commission.Granted && !String.IsNullOrEmpty(p.HeroId) &&
                (p.HeroId==unit.ChiefId || p.HeroId==unit.DeputyId)))return "选中者仍在本营任职，请先卸任。";
            foreach(var p in group)
            {
                unit.Last[p.No].Until=Reports.Count;
                serving.Remove(p.No);
                p.Note(date,"调离"+unit.Name);
            }
            return null;
        }

        internal void WriteCorps(BinaryWriter w)
        {
            w.Write(Corps.Count);
            foreach(var u in Corps)
            {
                w.Write(u.Name);w.Write(u.Date);
                w.Write(u.ChiefId);w.Write(u.ChiefName);
                w.Write(u.DeputyId);w.Write(DeputyName51(u));
                w.Write(u.Founders);w.Write(u.Terms.Count);
                foreach(var t in u.Terms){w.Write(t.No);w.Write(t.From);w.Write(t.Until);}
            }
        }

        private static bool ReadOfficer(string id,string name,HashSet<string> assigned)
        {
            if(id.Length==0)return name.Length==0;
            return id.Length<=512 && name.Length<=256 && !String.IsNullOrWhiteSpace(id) &&
                !String.IsNullOrWhiteSpace(name) && !id.Any(Char.IsControl) && !name.Any(Char.IsControl) &&
                assigned.Add(id);
        }

        // Load into a temporary list first. Reject overlapping service periods
        // across corps, but allow zero-length terms (joined and left between battles).
        internal void ReadCorps(BinaryReader r)
        {
            if(Corps.Count!=0)throw new InvalidDataException("Duplicate corps section");
            int count=r.ReadInt32();
            if(count<0 || count>2000000)throw new InvalidDataException("Corps count");
            var incoming=new List<CorpsUnit>();
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var officers=new HashSet<string>(StringComparer.Ordinal);
            var byNumber=new Dictionary<int,List<CorpsTerm>>();
            for(int i=0;i<count;i++)
            {
                var u=new CorpsUnit{Name=r.ReadString(),Date=r.ReadString(),
                    ChiefId=r.ReadString(),ChiefName=r.ReadString(),DeputyId=r.ReadString(),DeputyName=r.ReadString(),
                    Founders=r.ReadInt32()};
                int terms=r.ReadInt32();
                if(!ValidCorpsName(u.Name) || !names.Add(u.Name) || !ReadOfficer(u.ChiefId,u.ChiefName,officers)
                    || !ReadOfficer(u.DeputyId,u.DeputyName,officers) || terms<1 || terms>2000000 ||
                    u.Founders<1 || u.Founders>terms || u.Founders>All.Count)
                    throw new InvalidDataException("Invalid corps entry");
                int last=-1;
                for(int j=0;j<terms;j++)
                {
                    var t=new CorpsTerm{No=r.ReadInt32(),From=r.ReadInt32(),Until=r.ReadInt32()};
                    if(t.No<1 || t.No>All.Count || t.From<0 || t.From>Reports.Count || t.From<last ||
                       (t.Until!=-1 && (t.Until<t.From || t.Until>Reports.Count)) ||
                       (j<u.Founders && (u.Last.ContainsKey(t.No) || (j>0 && t.From!=last))))
                        throw new InvalidDataException("Invalid corps term");
                    CorpsTerm prev;
                    if(u.Last.TryGetValue(t.No,out prev) && (prev.Until<0 || prev.Until>t.From))
                        throw new InvalidDataException("Overlapping terms");
                    List<CorpsTerm> history;
                    if(!byNumber.TryGetValue(t.No,out history))byNumber.Add(t.No,history=new List<CorpsTerm>());
                    history.Add(t);
                    u.Add(t);last=t.From;
                }
                ValidateDeputy51(u);
                incoming.Add(u);
            }
            foreach(var terms in byNumber.Values)
            {
                int until=-1;
                foreach(var t in terms.OrderBy(t=>t.From).ThenBy(t=>t.Until<0?Int32.MaxValue:t.Until))
                {
                    if(t.From<until)throw new InvalidDataException("Overlapping corps service");
                    until=t.Until<0?Int32.MaxValue:t.Until;
                }
            }
            Corps.AddRange(incoming);
            foreach(var u in Corps)foreach(var t in u.Last.Values)if(t.Until<0)serving.Add(t.No,u);
        }
    }
}
