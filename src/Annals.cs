using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace YiGuMuster
{
    internal sealed class Annal
    {
        internal int Day;
        internal string Date,Text;
        internal Annal(int day,string date,string text)
        {
            Day=day;Date=Clean(date,64);Text=Clean(text,1200);
        }

        internal static string Clean(string s,int limit=180)
        {
            s=Intake.Clean(s);
            if(s.Length<=limit)return s;
            int n=limit-1;
            return s.Substring(0,Char.IsHighSurrogate(s[n-1])?n-1:n)+"…";
        }

        // Width is deliberately conservative for the Gauntlet detail area.
        internal static IEnumerable<string> Wrap(string text)
        {
            var line=new StringBuilder();
            for(int i=0;i<text.Length;)
            {
                int n=Char.IsSurrogatePair(text,i)?2:1;
                if(line.Length+n>23){yield return line.ToString();line.Length=0;}
                line.Append(text,i,n);i+=n;
            }
            if(line.Length>0)yield return line.ToString();
        }

        internal static List<string> Pages(IEnumerable<Annal> source,string search)
        {
            var result=new List<string>();
            string[] terms=Intake.Clean(search).Split(new[]{' ','　'},StringSplitOptions.RemoveEmptyEntries);
            var lines=new List<string>();
            foreach(var entry in source.Reverse().OrderByDescending(x=>x.Day))
            {
                if(terms.Any(q=>entry.Date.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0 &&
                    entry.Text.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0))continue;
                var block=Wrap(entry.Date.Length>0?entry.Date:"日期未详").Concat(Wrap(entry.Text)).ToList();
                if(lines.Count>0 && lines.Count+1+block.Count>13)
                {
                    result.Add(String.Join("\n",lines));lines.Clear();
                }
                if(lines.Count>0)lines.Add("");
                foreach(var line in block)
                {
                    if(lines.Count==13){result.Add(String.Join("\n",lines));lines.Clear();}
                    lines.Add(line);
                }
            }
            if(lines.Count>0)result.Add(String.Join("\n",lines));
            if(result.Count==0)result.Add(terms.Length==0?"尚无可核实的主角事迹。":"未找到相关事迹。清空搜索可查看全部。");
            return result;
        }
    }

    internal sealed partial class Book
    {
        // All references are primitive values. Report indexes are stable because the roll
        // only appends reports. Old battles are projected from the roll, never replayed.
        private readonly List<Annal> annals=new List<Annal>();
        private readonly Dictionary<string,string> annalLast=new Dictionary<string,string>(StringComparer.Ordinal);
        private readonly Dictionary<int,string> annalBattles=new Dictionary<int,string>();
        internal void NoteAnnal(int day,string date,string text)
        {
            if(String.IsNullOrWhiteSpace(text))return;
            annals.Add(new Annal(day,date,text));
        }

        internal bool HasAnnal(string id){return annalLast.ContainsKey(id);}
        internal void NoteAnnalOnce(string id,int day,string date,string text)
        {
            if(annalLast.ContainsKey(id))return;
            annalLast.Add(id,"");
            NoteAnnal(day,date,text);
        }

        internal void AnnalValue(string key,string label,string value,int day,string date)
        {
            if(value==null)return; // no observation, e.g. optional YiGu module not ready
            string old;
            value=Annal.Clean(value,320);
            bool known=annalLast.TryGetValue(key,out old);
            if(known && old==value)return;
            annalLast[key]=value;
            if(!known)
            {
                if(value!="")NoteAnnal(day,date,"初录 · "+label+"　"+value);
                return;
            }
            string change=old==""?value:value==""?old+" → 无":old+" → "+value;
            NoteAnnal(day,date,label+" · "+change);
        }

        internal void AnnalGroup(string prefix,string caption,Dictionary<string,string> current,int day,string date,
            Func<string,bool> skip=null)
        {
            bool baseline=!annalLast.ContainsKey(prefix);
            var removed=new List<string>();
            foreach(var pair in annalLast)
            {
                if(!pair.Key.StartsWith(prefix,StringComparison.Ordinal) || pair.Key==prefix)continue;
                if(!current.ContainsKey(pair.Key.Substring(prefix.Length)))removed.Add(pair.Key);
            }
            if(baseline)
            {
                annalLast[prefix]="";
                if(current.Count>0)NoteAnnal(day,date,"初录 · 家族"+caption+" "+current.Count+"　"+
                    String.Join("、",current.Values.Take(8))+(current.Count>8?" 等":""));
            }
            foreach(string key in removed)
            {
                NoteAnnal(day,date,caption=="城池"?"城池 · 家族不再领有"+annalLast[key]:
                    "同伴 · "+annalLast[key]+"已不在家族同伴名册");
                annalLast.Remove(key);
            }
            foreach(var pair in current)
            {
                if(!baseline && !annalLast.ContainsKey(prefix+pair.Key) && (skip==null || !skip(pair.Key)))
                    NoteAnnal(day,date,caption+(caption=="城池"?" · 家族领有":" · 迎来")+pair.Value);
                annalLast[prefix+pair.Key]=pair.Value;
            }
        }

        internal void AnnalBattle(int index,bool personal,string foeId,string victory)
        {
            if(index<0 || index>=Reports.Count || !Reports[index].Own || annalBattles.ContainsKey(index))return;
            string label=personal?"亲历":"主队";
            if(!String.IsNullOrEmpty(foeId) && !String.IsNullOrWhiteSpace(victory) && !annalLast.ContainsKey("win/"+foeId))
            {
                annalLast["win/"+foeId]="";
                label+=" · 初胜"+Annal.Clean(victory,32)+"所部";
            }
            annalBattles.Add(index,label);
        }

        private IEnumerable<Annal> GatherAnnals()
        {
            foreach(var entry in annals)yield return entry;
            foreach(var p in All)
            {
                if(p.Exit!=Commission.Granted || p.LeftDay<0)continue;
                string eventLine=p.History.FirstOrDefault(s=>s.Contains(" · 册封为同伴") &&
                    s.IndexOf(" · ",StringComparison.Ordinal)==s.IndexOf(" · 册封为同伴",StringComparison.Ordinal));
                string date=eventLine==null?"":eventLine.Substring(0,eventLine.IndexOf(" · 册封为同伴",StringComparison.Ordinal));
                yield return new Annal(p.LeftDay,date,"军籍 · 册封"+p.Name+"为同伴　"+p.Unit+" "+p.Number);
            }
            for(int i=0;i<Reports.Count;i++)
            {
                var r=Reports[i];
                if(!r.Own)continue;
                string label;
                if(!annalBattles.TryGetValue(i,out label))label="主队旧军报";
                yield return new Annal(r.Day,r.Date,label+" · "+(r.BattleName43.Length==0?"":r.Grade43+" · "+r.BattleName43+" · ")+r.Title+
                    ((r.Dead>0||r.Wounded>0)?"　主队阵亡 "+r.Dead+"，负伤 "+r.Wounded:""));
            }
        }

        internal List<string> AnnalPages(string query){return Annal.Pages(GatherAnnals(),query);}

        internal void WriteAnnals(BinaryWriter w)
        {
            w.Write((byte)1);
            w.Write(annals.Count);
            foreach(var item in annals){w.Write(item.Day);w.Write(item.Date);w.Write(item.Text);}
            w.Write(annalLast.Count);
            foreach(var pair in annalLast){w.Write(pair.Key);w.Write(pair.Value);}
            w.Write(annalBattles.Count);
            foreach(var pair in annalBattles){w.Write(pair.Key);w.Write(pair.Value);}
        }

        private static int AnnalCount(BinaryReader r,int max)
        {
            int n=r.ReadInt32();
            if(n<0 || n>max)throw new InvalidDataException("Invalid chronology size");
            return n;
        }
        private static string AnnalText(BinaryReader r,int max)
        {
            string s=r.ReadString();
            if(s.Length>max)throw new InvalidDataException("Invalid chronology text");
            return s;
        }
        internal void ReadAnnals(BinaryReader r)
        {
            if(r.ReadByte()!=1)throw new InvalidDataException("Unknown chronology format");
            int n=AnnalCount(r,2000000);
            for(int i=0;i<n;i++)annals.Add(new Annal(r.ReadInt32(),AnnalText(r,64),AnnalText(r,1200)));
            n=AnnalCount(r,2000000);
            for(int i=0;i<n;i++)
            {
                string k=AnnalText(r,4096),v=AnnalText(r,512);
                if(k=="" || annalLast.ContainsKey(k))throw new InvalidDataException("Invalid chronology key");
                annalLast.Add(k,v);
            }
            n=AnnalCount(r,Reports.Count);
            for(int i=0;i<n;i++)
            {
                int index=r.ReadInt32();
                if(index<0 || index>=Reports.Count || !Reports[index].Own || annalBattles.ContainsKey(index))
                    throw new InvalidDataException("Invalid chronology battle");
                annalBattles.Add(index,AnnalText(r,128));
            }
        }
    }
}
