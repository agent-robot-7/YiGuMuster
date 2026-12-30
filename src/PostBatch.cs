using System;

namespace YiGuMuster
{
    // Current postings are separate from March.Batch (an order), the party's
    // composition, and the permanent history of a soldier's former postings.
    internal sealed class PostBatch
    {
        internal int Id,Count;
        internal string Date,From;
    }

    internal sealed partial class Person
    {
        internal PostBatch Posting;
    }

    internal sealed partial class Book
    {
        internal int LastPosting;
        private void EnlistPost(ref PostBatch batch,Person p,string date,string from,string detail)
        {
            // Allocate on the first real transfer, not when the screen opens.
            if(batch==null)
            {
                if(LastPosting==Int32.MaxValue)
                {
                    p.Posting=null;p.Note(date,"调防"+p.PostName+" · "+detail);return;
                }
                batch=new PostBatch{Id=++LastPosting,Date=date??"",From=from};
            }
            p.Posting=batch;batch.Count++;
            p.Note(date,"调防"+p.PostName+" · 第"+batch.Id+"批 · "+detail);
        }

        // A downgrade and re-save can discard the optional side block. Only
        // recover the counter from explicit tags, never infer a current group.
        internal void RecoverPostingCounter()
        {
            foreach(var p in All)
                foreach(string line in p.History)
                {
                    int tag=line.IndexOf(" · 调防",StringComparison.Ordinal);
                    if(tag<0)continue;
                    int index=line.IndexOf(" · 第",tag+5,StringComparison.Ordinal);
                    if(index<0)continue;
                    int end=line.IndexOf("批 · ",index+4,StringComparison.Ordinal);
                    int n;
                    if(end>index+4 && Int32.TryParse(line.Substring(index+4,end-index-4),out n) &&
                        n>LastPosting && n<Int32.MaxValue)LastPosting=n;
                }
        }
    }
}
