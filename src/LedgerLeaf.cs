using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Projections live only while a tab is open. They never enter the save stream.
    internal sealed class LedgerLeaf
    {
        internal readonly string Title,Subtitle,Section,Footer;
        internal readonly List<Entry> Numbers=new List<Entry>(),Lines=new List<Entry>();
        internal string LongText="";
        internal sealed class Entry
        {
            internal string Label,Body,Value,Note;
            internal float Fraction;
            // Capture the exact people when the sheet is built. Display names
            // can be duplicated, abbreviated, changed or shared by four links.
            internal Person Target;
            internal Person[] Friends;
            internal int CohortLeaf;
        }
        internal LedgerLeaf(string title,string subtitle,string section,string footer="")
        {
            Title=title??"";Subtitle=subtitle??"";Section=section??"";Footer=footer??"";
        }
        internal void Stat(string label,object value)
        {
            Numbers.Add(new Entry{Label=label,Value=Convert.ToString(value)});
        }
        internal void Row(string label,string body,string value="",float ratio=-1,string note="",
            Person target=null,Person[] friends=null,int cohortLeaf=0)
        {
            Lines.Add(new Entry{Label=label??"",Body=body??"",Value=value??"",Fraction=ratio,Note=note??"",
                Target=target,Friends=friends,CohortLeaf=cohortLeaf});
        }
        internal void Detail(string text)
        {
            if(!String.IsNullOrWhiteSpace(text))LongText+=(LongText.Length>0?"\n\n":"")+text.Trim();
        }
        internal string Plain()
        {
            return String.Join("\n",new[]{Title,Subtitle,Section}
                .Concat(Numbers.Select(t=>t.Label+" "+t.Value))
                .Concat(Lines.Select(t=>t.Label+" "+t.Body+" "+t.Value+" "+t.Note))
                .Concat(new[]{Footer}));
        }
        internal List<string> ReadPages()
        {
            var pages=new List<string>();
            var lineBuffer=new List<string>();
            foreach(string field in (LongText.Length==0?Plain():LongText).Replace("\r","").Split('\n'))
            {
                int pos=0;
                do
                {
                    int n=Math.Min(30,field.Length-pos);
                    if(n==30 && Char.IsHighSurrogate(field[pos+n-1]))n--;
                    if(lineBuffer.Count>0 || n>0)lineBuffer.Add(field.Substring(pos,n));
                    if(lineBuffer.Count==14){pages.Add(String.Join("\n",lineBuffer));lineBuffer.Clear();}
                    pos+=n;
                }while(pos<field.Length);
            }
            if(lineBuffer.Count!=0)pages.Add(String.Join("\n",lineBuffer));
            return pages;
        }
    }

    public sealed partial class RosterChoiceVM
    {
        [DataSourceProperty] public float MeterWidth {get;internal set;}
        [DataSourceProperty] public bool Meter {get;internal set;}
        [DataSourceProperty] public bool Filled {get{return MeterWidth>0;}}
        [DataSourceProperty] public bool HasLineNote {get{return Status.Length!=0;}}
        [DataSourceProperty] public bool SimpleLine {get{return !HasLineNote;}}
        [DataSourceProperty] public bool Highlight {get;internal set;}
        [DataSourceProperty] public bool Somber {get;internal set;}
        [DataSourceProperty] public bool ActionArrow {get{return Count.Length==0;}}
        [DataSourceProperty] public bool Stem {get;internal set;}
        [DataSourceProperty] public bool PrevStem {get;internal set;}
        [DataSourceProperty] public bool LossMeter {get{return Somber && Filled;}}
        [DataSourceProperty] public int MetricSize {get{return Count.Length<=4?39:Count.Length<=6?30:24;}}
    }

    public sealed partial class RosterVM
    {
        private List<LedgerLeaf> ledger;
        private List<string> reading;
        private int readPage;
        private string illustration="";
        private readonly MBBindingList<RosterChoiceVM> metrics=new MBBindingList<RosterChoiceVM>();
        private readonly MBBindingList<RosterChoiceVM> stripes=new MBBindingList<RosterChoiceVM>();
        private LedgerLeaf ActiveSheet {get{return ledger!=null && leaf>=0 && leaf<ledger.Count?ledger[leaf]:null;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Metrics {get{return metrics;}}
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Stripes {get{return stripes;}}
        [DataSourceProperty] public bool Chronicle {get{return ActiveSheet!=null && AtAnnals && reading==null;}}
        [DataSourceProperty] public bool Illustrated {get{return ActiveSheet!=null && !AtAnnals && reading==null;}}
        [DataSourceProperty] public bool PlainPaper {get{return ActiveSheet==null || reading!=null;}}
        [DataSourceProperty] public bool CanRead {get{return ActiveSheet!=null && ActiveSheet.LongText.Length>0;}}
        [DataSourceProperty] public bool HasSheets {get{return reading!=null?reading.Count>1:leaves.Count>1;}}
        [DataSourceProperty] public string ReadLabel {get{return reading==null?"查看详文":"返回概览";}}
        [DataSourceProperty] public string LedgerName {get{return ActiveSheet==null?ArchiveTitle:Clip(ActiveSheet.Title,16);}}
        [DataSourceProperty] public string LedgerSub {get{return ActiveSheet==null?Date:Clip(ActiveSheet.Subtitle,30);}}
        [DataSourceProperty] public string LedgerTag {get{return ActiveSheet==null?"":Clip(ActiveSheet.Section,23);}}
        [DataSourceProperty] public string LedgerFoot {get{return ActiveSheet==null?"":Clip(ActiveSheet.Footer,34);}}
        [DataSourceProperty] public string FrontPortrait {get{return illustration;}}
        [DataSourceProperty] public bool WithPortrait {get{return illustration.Length!=0;}}
        [DataSourceProperty] public bool WithSeal {get{return !WithPortrait;}}
        [DataSourceProperty] public string TaskTitle {get{return AtAnnals?"按事迹筛选":AtCamp?"营中事务":AtShrine?"追思与寻访":"军籍查阅";}}
        [DataSourceProperty] public string PaperText {get{return reading==null?ArchiveText:FontText.Visible(reading[readPage]);}}
        [DataSourceProperty] public bool EmptyTimeline {get{return Chronicle && stripes.Count==0;}}
        private void ResetPaper()
        {
            ledger=null;reading=null;readPage=0;illustration="";
            metrics.Clear();stripes.Clear();
        }
        private void Sheets(string stamp,List<LedgerLeaf> source,Person person=null)
        {
            ResetPaper();
            ArchiveStamp=stamp;commands27.Clear();ledger=source;leaf=0;
            if(source.Count==0)source.Add(new LedgerLeaf("尚无记录",Date,""));
            leaves=source.Select(t=>t.Plain()).ToList();
            if(person!=null)illustration=art.Portrait(person.Kind,person.No);
            ArrangePage();
            Paint27();
        }
        private void ArrangePage()
        {
            var t=ActiveSheet;
            if(t==null)return;
            ArchiveTitle=Clip(t.Title,18);
            metrics.Clear();stripes.Clear();
            foreach(var x in t.Numbers.Take(4))
                metrics.Add(new RosterChoiceVM("",Clip(x.Label,7),false,null,count:Clip(x.Value,7)));
            foreach(var x in t.Lines.Take(AtAnnals?5:4))
            {
                bool meter=x.Fraction>=0f && x.Fraction<=1f;
                var row=PaperRow(x);
                row.Meter=meter;
                row.MeterWidth=meter?Math.Max(0f,Math.Min(764f,x.Fraction*764f)):0f;
                row.Somber=x.Label=="阵亡" || x.Body.Contains("阵亡") || x.Value.Contains("阵亡") || x.Value=="被俘";
                row.Highlight=x.Value=="军职" || x.Value=="入仕" || x.Value=="册封" || x.Value=="城池";
                row.Stem=t.Lines.Last()!=x;
                row.PrevStem=stripes.Count!=0;
                stripes.Add(row);
            }
        }
        public void ExecuteReadSheet()
        {
            if(!CanRead)return;
            reading=reading==null?ActiveSheet.ReadPages():null;
            if(reading!=null && reading.Count==0)reading=null;
            readPage=0;Paint27();
        }
        private void PaperNotify()
        {
            Notify("Chronicle","Illustrated","PlainPaper","CanRead","ReadLabel","HasSheets","LedgerName","LedgerSub",
                "LedgerTag","LedgerFoot","FrontPortrait","WithPortrait","WithSeal","TaskTitle","PaperText","EmptyTimeline");
        }
    }
}
