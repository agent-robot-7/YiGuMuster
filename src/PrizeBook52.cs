using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace YiGuMuster
{
    internal sealed class Prize52
    {
        internal const int Base=50,Maximum=9999;
        internal string Key="",Name="";
        internal int Total;
        internal bool Ordinary;
        internal static bool Read(string text,out int n)
        {
            n=0;
            if(String.IsNullOrWhiteSpace(text) || text.Length>32)return false;
            var digits=text.Trim().ToCharArray();
            for(int i=0;i<digits.Length;i++)
            {
                if(digits[i]>='０' && digits[i]<='９')digits[i]=(char)(digits[i]-'０'+'0');
                if(digits[i]<'0' || digits[i]>'9')return false;
            }
            return Int32.TryParse(new string(digits),NumberStyles.None,CultureInfo.InvariantCulture,out n) && n>=Base && n<=Maximum;
        }
        internal bool Valid
        {
            get{return Total>=Base && Total<=Maximum && (!Ordinary || Total==Base) &&
                !String.IsNullOrWhiteSpace(Key) && Key.Length<=512 &&
                !String.IsNullOrWhiteSpace(Name) && Name.Length<=256;}
        }
    }
    internal sealed partial class WarRow
    {
        internal List<Prize52> Prizes52;
    }
    // Pending orders live only in the current encounter. A signed award is
    // attributed by both hero ID and the actual service number of the attacker.
    internal sealed class PrizeBook52
    {
        private readonly Dictionary<string,Prize52> wanted=new Dictionary<string,Prize52>(StringComparer.Ordinal);
        private readonly HashSet<string> finished=new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<int,List<Prize52>> defeated=new Dictionary<int,List<Prize52>>();
        internal bool Closed(string key){return finished.Contains(key);}
        internal Prize52 Current(string key)
        {
            Prize52 x;
            return !String.IsNullOrEmpty(key) && wanted.TryGetValue(key,out x)?x:null;
        }
        internal bool Order(string key,string name,int total)
        {
            var award=new Prize52{Key=key,Name=name,Total=total};
            if(!award.Valid || finished.Contains(key))return false;
            wanted[key]=award;return true;
        }
        internal bool Cancel(string key){return !String.IsNullOrEmpty(key) && wanted.Remove(key);}
        internal void ClearOrders(){wanted.Clear();}
        internal Prize52 Resolve(string key,int no,string name)
        {
            if(String.IsNullOrEmpty(key) || !finished.Add(key))return null;
            var award=Current(key);wanted.Remove(key);
            if(no<1 || key.Length>512 || String.IsNullOrWhiteSpace(name) || name.Length>256)return null;
            if(award==null)award=new Prize52{Key=key,Total=Prize52.Base,Ordinary=true};
            // Use the name recorded in the officer-victory row at impact.
            award.Name=name;
            List<Prize52> row;
            if(!defeated.TryGetValue(no,out row))defeated.Add(no,row=new List<Prize52>());
            row.Add(award);
            return award.Ordinary?null:award;
        }
        internal void CopyTo(WarRow row)
        {
            List<Prize52> won;
            if(!Book.Actual50(row) || !defeated.TryGetValue(row.No,out won) || row.Prizes52!=null)return;
            var tally=row.Officers.ToList();
            // Preserve an ordinary ID only when it distinguishes an actual order
            // from an unrelated namesake. No paid orders means the 5.1 format.
            foreach(var award in won.OrderBy(x=>x.Ordinary))
            {
                if(award.Ordinary && (row.Prizes52==null || !row.Prizes52.Any(x=>x.Name==award.Name)))continue;
                if(!tally.Remove(award.Name))continue;
                if(row.Prizes52==null)row.Prizes52=new List<Prize52>();
                row.Prizes52.Add(award);
            }
        }
    }

    internal sealed partial class WarMerit51
    {
        private static long OfficerPoints52(WarRow row,WarMerit51 item,ref long victories)
        {
            long points=0,paid=0;
            if(row.Prizes52!=null && Book.Actual50(row))
            {
                var seen=new HashSet<string>(StringComparer.Ordinal);
                var evidence=row.Officers.ToList();
                var counts=new Dictionary<string,int>(StringComparer.Ordinal);
                foreach(var prize in row.Prizes52)
                {
                    if(prize==null || !prize.Valid || !seen.Add(prize.Key) || !evidence.Remove(prize.Name))continue;
                    int n;counts.TryGetValue(prize.Name,out n);counts[prize.Name]=n+1;
                    if(prize.Ordinary)continue;
                    points+=Line(item,item==null?null:"奉令破将 · "+prize.Name,prize.Total);paid++;
                }
                foreach(var group in counts)
                {
                    if(group.Value<2)continue;
                    int namedDeaths=row.OtherVictims==null?0:row.OtherVictims.Where(x=>x.Tier==-1 &&
                        x.TotalKills>0 && x.Name==group.Key && !String.IsNullOrWhiteSpace(x.Id)).Select(x=>x.Id).Distinct().Count();
                    victories+=Math.Max(0,group.Value-Math.Max(1,namedDeaths));
                }
            }
            // Distinct signed IDs can disambiguate two names in old kill data.
            victories=Math.Max(victories,paid);
            long simple=victories-paid;
            if(simple>0)points+=Line(item,item==null?null:"击破敌将 "+simple+" 人",Prize52.Base*simple);
            return points;
        }
    }

    internal sealed partial class Book
    {
        // The optional tail uses the same checksummed mirrors as service history.
        private void WritePrizes52(BinaryWriter w)
        {
            for(int i=0;i<Reports.Count;i++)
            {
                var r=Reports[i];
                var ids=new HashSet<string>(StringComparer.Ordinal);
                for(int j=0;j<r.Rows.Count;j++)
                {
                    var row=r.Rows[j];if(row.Prizes52==null || row.Prizes52.Count==0)continue;
                    w.Write(i);w.Write(r.Day);w.Write(j);w.Write(row.No);w.Write(row.Prizes52.Count);
                    foreach(var x in row.Prizes52)
                    {
                        if(!x.Valid || !ids.Add(x.Key) || !Actual50(row))throw new InvalidDataException("Invalid merit record");
                        w.Write(x.Key);w.Write(x.Name);w.Write(x.Total);w.Write(x.Ordinary);
                    }
                }
            }
            w.Write(-1);
        }
        private void ReadPrizes52(BinaryReader r)
        {
            int index,last=-1,prev=-1;
            var ids=new HashSet<string>(StringComparer.Ordinal);
            while((index=Num50(r,Reports.Count-1,-1))!=-1)
            {
                var report=Reports[index];
                if(index<last || r.ReadInt32()!=report.Day)throw new InvalidDataException("Unknown battle for merit");
                if(index!=last){last=index;prev=-1;ids.Clear();}
                int j=Num50(r,report.Rows.Count-1);
                var row=report.Rows[j];
                if(j<=prev || row.No!=r.ReadInt32() || !Actual50(row))throw new InvalidDataException("Unknown award recipient");
                prev=j;
                var earned=new List<Prize52>();
                int n=Num50(r,65536,1);
                for(int k=0;k<n;k++)
                {
                    var x=new Prize52{Key=Text50(r,512),Name=Text50(r,256),
                        Total=Num50(r,Prize52.Maximum,Prize52.Base),Ordinary=r.ReadBoolean()};
                    if(!x.Valid || !ids.Add(x.Key))throw new InvalidDataException("Duplicate enemy award");
                    earned.Add(x);
                }
                row.Prizes52=earned;
            }
        }
    }
}
