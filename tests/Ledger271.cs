using System;
using System.Linq;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckSheets271(Book b)
    {
        int rendered=0;
        var v=new RosterVM(b,200,"五月初一","陈昭",x=>{},(k,n)=>{rendered++;return "face-"+n;});
        v.SearchText="0001";v.ExecuteComrades();
        Check(v.Illustrated && v.WithPortrait && v.ArchiveRows.All(x=>x.HasPortrait) && rendered<20,"paged portraits");
        Check(v.Metrics.Count==4 && v.Stripes.Count==4 && v.Metrics[0].Count=="11","overview counts");
        Check(v.Stripes.Any(x=>x.LossMeter && x.Count=="1 人"),"separate fallen meter");
        Command27(v,"共战名次");
        Check(v.Stripes.First().MeterWidth==764 && v.CanRead,"leader length and details");
        Command27(v,"同日入伍");Check(v.ArchiveText.Contains("含本人"),"cohort jump");
        Command27(v,"同袍去向");Check(!v.PriorLeaf,"return from cohort");
        v.ArchiveRows[0].ExecuteChoose();
        Check(v.LedgerName.Contains(b.All[1].Name)&&v.Metrics.Count==4,"pair title + two participants");
        string saved=v.LeafPage;
        v.ExecuteReadSheet();
        Check(v.PlainPaper && v.PaperText.Contains(b.All[1].Name) && !v.MoreLeaf,"open battle text");
        Check(v.DismissDetail() && v.Illustrated && v.LeafPage==saved,"Esc first returns to same page");
        v.ExecuteShrine();v.ArchiveRows[0].ExecuteChoose();
        Check(v.Stripes.Any(x=>x.Title=="碑文"&&x.Subtitle.Contains("少了一骑")) && v.WithPortrait,"show inscription immediately");
        v.ExecuteLeafNext();v.ExecuteReadSheet();
        Check(v.PaperText.Contains("归来时") && !v.PaperText.Contains("虚构"),"memorial detail");
        v.ExecuteCorps();Check(v.Illustrated && v.WithSeal && v.Metrics.Count==4,"switch while reading");
        Command27(v,"历代成员");
        int people=0;
        do{
            people+=v.Stripes.Count;
            Check(v.Stripes.Count<=4 && v.Stripes.All(s=>s.MeterWidth>=0 && s.MeterWidth<=764),"members bounds");
            if(!v.MoreLeaf)break;
            v.ExecuteLeafNext();
        }while(true);
        Check(people==10,"all generations visible");
        Command27(v,"变更番号");Check(v.Drafting && v.PlainPaper && !v.CanRead && !v.CanBrowseArchive,"edit sheet reset");
        v.ExecuteArchiveBack();v.ExecuteAnnals();
        Check(v.Chronicle && v.Stripes.Count==5 && !v.Stripes[0].PrevStem && !v.Stripes.Last().Stem,"timeline ends");
        Check(v.ArchiveActions[0].Active && v.ArchiveActions[0].Count=="8","all tally");
        Command27(v,"军职");
        Check(v.Stripes.Count==1 && v.Stripes[0].Highlight && !v.Stripes[0].Stem && !v.HasSheets,"single event");
        v.ArchiveQuery="无匹配";
        Check(v.EmptyTimeline && v.NoIndex && !v.CanRead && !v.HasSheets,"blank timeline");
        v.ExecuteArchiveClear();Check(!v.EmptyTimeline && v.MoreLeaf,"recover results");
        v.ExecuteReadSheet();v.ArchiveRows.Last().ExecuteChoose();Check(v.Chronicle && v.PriorLeaf,"volume changes reset details");
        v.ExecuteArchiveBack();v.OnFinalize();
        var blank=DemoArchiveVM(new Book(10));
        blank.ExecuteShrine();Check(blank.Illustrated && !blank.CanRead && blank.Stripes.Count==1,"empty memorial");
        blank.ExecuteCorps();Check(blank.PlainPaper && blank.Metrics.Count==0,"no corps");
        blank.ExecuteArchiveBack();blank.OnFinalize();
        var longText=new LedgerLeaf("长文","","");
        var raw=String.Concat(Enumerable.Repeat("城上守卒守望相助主将敬之，军中传为佳话。𠀀",64));
        longText.Detail(raw);
        var parts=longText.ReadPages();
        Check(parts.Count>1 && parts.All(x=>x.Split('\n').Length<=14) && String.Concat(parts).Replace("\n","")==raw &&
            parts.All(x=>x.Split('\n').All(z=>z.Length<=30 && !Char.IsHighSurrogate(z.Last()))),"Unicode and article boundaries");
    }
}
