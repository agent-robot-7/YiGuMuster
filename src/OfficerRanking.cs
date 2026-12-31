using System.Collections.Generic;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        // Reports stay fixed while the roster is open. Build once on demand, across
        // all commands and both sides of a commission, independent of the current filter.
        private Dictionary<int,long> officerTotals;
        private long OfficerDefeats(Person person)
        {
            long count;
            if(officerTotals==null)
            {
                officerTotals=new Dictionary<int,long>();
                foreach(var report in book.Reports)
                    foreach(var row in report.Rows)
                    {
                        if(row.Officers.Length==0)continue;
                        officerTotals.TryGetValue(row.No,out count);
                        officerTotals[row.No]=count+row.Officers.Length;
                    }
            }
            return officerTotals.TryGetValue(person.No,out count)?count:0;
        }
    }
}
