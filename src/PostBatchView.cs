using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private const string PostHelp="点「批次」按调防记录整批调回，也可全选当前筛选的所有页。";
        // Keep old, unnumbered postings apart by fort. They are never treated
        // as a single historical transfer, even if their dates happen to match.
        private static string PostingKey(Person p)
        {
            return (p.Posting==null?"old/":"batch/"+p.Posting.Id+"/")+p.Post;
        }
        private static string PostedOn(PostBatch batch)
        {
            return Clip((batch.Date??"").Replace(" ","").Replace("　",""),12);
        }
        private void AddPostingRows(List<IGrouping<string,Person>> sets,string prior)
        {
            foreach(var set in sets.OrderByDescending(g=>g.First().Posting==null?0:g.First().Posting.Id)
                .ThenBy(g=>g.Key,StringComparer.Ordinal))
            {
                var p=set.First();
                var batch=p.Posting;
                string mark=batch==null?"旧":batch.Id<=9999?batch.Id.ToString("D2"):"批";
                string place=Place(p);
                if(place.Length>7 && place.Contains("-"))place=place.Substring(place.LastIndexOf('-')+1);
                string count=set.Count()+" 人";
                string caption=Clip(place,7)+" · "+count;
                string info=batch==null?"未分批":PostedOn(batch);
                if(batch!=null && batch.Id>9999)info="第"+batch.Id+"批";
                groups.Add(new RosterChoiceVM(set.Key,caption,set.Key==prior,ChooseGroup,info,"",mark));
            }
        }
        private PostBatch SelectedPosting
        {
            get
            {
                if(!GroupPosting || group=="" || visible==null || visible.Count==0)return null;
                var p=visible[0];
                return p.Stationed && PostingKey(p)==group?p.Posting:null;
            }
        }
        private string PostingHeading()
        {
            if(group=="")return "全部驻军";
            if(visible.Count==0)return "本组";
            var batch=SelectedPosting;
            return batch==null?"未分批":"第"+batch.Id+"批";
        }
        private string PostingHelp()
        {
            if(group=="")return "每次调防单独编号，最近的在上方。选定一批后可整批调回。";
            if(visible.Count==0)return "当前批次没有匹配的士兵。";
            var batch=SelectedPosting;
            if(batch==null)return "旧军籍没有批号，按驻地列出。请点姓名或全选后调回。";
            if(search.Trim().Length>0)return "仅显示搜索结果。可全选当前结果，清空搜索后可整批调回。";
            return "第"+batch.Id+"批  ·  "+PostedOn(batch)+"  ·  "+Clip(batch.From,10)+"调入 "+batch.Count+
                " 人  ·  现驻 "+visible.Count+" 人  ·  已有调令 "+visible.Count(p=>p.Ordered || p.OnMarch)+" 人";
        }
        // A whole-batch preview is an explicit action. A filtered list, a
        // partial selection, or unchecking the last soldier cannot expand it.
        private bool WholePosting
        {
            get{return !recallPicking && recallPicked.Count==0 && search.Trim().Length==0 && SelectedPosting!=null;}
        }
        [DataSourceProperty] public bool CanRecallHere
        {
            get{return CanCallGroup || (ShowCard && WholePosting &&
                visible.Any(p=>p.Stationed && !p.Ordered && !p.OnMarch));}
        }
        private PostBatch reviewedPosting;
        private string reviewedSite;
        [DataSourceProperty] public bool PostingPreview {get{return RecallSheet && reviewedPosting!=null;}}
        [DataSourceProperty] public string PostingSummary
        {
            get{return !PostingPreview?"":PostedOn(reviewedPosting)+"  ·  "+Clip(reviewedPosting.From,9)+
                "调入 "+reviewedPosting.Count+" 人";}
        }
        private IEnumerable<Person> RecallCandidates()
        {
            if(reviewedPosting==null)return recallPicked;
            List<Person> stationed;
            if(!book.Posts.TryGetValue(reviewedSite,out stationed))return Enumerable.Empty<Person>();
            return stationed.Where(p=>p.Stationed && p.Post==reviewedSite && p.Posting==reviewedPosting);
        }
    }
}
