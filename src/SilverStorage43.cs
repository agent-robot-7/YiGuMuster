using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TaleWorlds.CampaignSystem;
using Debug=TaleWorlds.Library.Debug;
using Colors=TaleWorlds.Library.Colors;

namespace YiGuMuster
{
    // Keep the 4.2 purse receipt, one-battle health flag and equipment escrow
    // untouched. The optional dates carry no authority to debit or refund gold.
    internal static class SilverStorage43
    {
        private const string Key="yg_muster_silver_43_";
        internal static void Save(IDataStore data,Book book)
        {
            try
            {
                var rows=book.All.Where(p=>p.Silver40>0 && p.SilverCost43>0 && Book.Regular40(p)).ToList();
                if(rows.Count==0)return;
                string encoded;
                using(var stream=new MemoryStream())
                using(var w=new BinaryWriter(stream,Encoding.UTF8))
                {
                    w.Write(1);w.Write(book.Seed);w.Write(book.All.Count);w.Write(book.Reports.Count);w.Write(rows.Count);
                    foreach(var p in rows)
                    {
                        w.Write(p.No);w.Write(p.Name);w.Write(p.Silver40);
                        w.Write(p.SilverCost43);w.Write(p.SilverDay43);
                    }
                    w.Write("Silver43");w.Flush();
                    encoded=Convert.ToBase64String(stream.ToArray());
                }
                int n=(encoded.Length+Storage.Size-1)/Storage.Size;
                if(!data.SyncData(Key+"count",ref n))throw new InvalidDataException("Silver count");
                for(int i=0;i<n;i++)
                {
                    string part=encoded.Substring(i*Storage.Size,Math.Min(Storage.Size,encoded.Length-i*Storage.Size));
                    if(!data.SyncData(Key+i,ref part))throw new InvalidDataException("Silver chunk");
                }
            }
            catch(Exception e)
            {
                Debug.Print("[YiGuMuster] Silver save: "+e.Message);
                MusterBehavior.Message("军赏士气未能保存，请保留原有存档。",Colors.Yellow);
            }
        }
        internal static void Load(IDataStore data,Book book)
        {
            try
            {
                int n=0;
                if(!data.SyncData(Key+"count",ref n) || n==0)return;
                if(n<0 || n>book.All.Count || n>8192)throw new InvalidDataException("Silver count");
                var encoded=new StringBuilder();
                for(int i=0;i<n;i++)
                {
                    string part=null;
                    if(!data.SyncData(Key+i,ref part) || String.IsNullOrEmpty(part) || part.Length>Storage.Size)
                        throw new InvalidDataException("Silver chunk");
                    encoded.Append(part);
                }
                Restore(book,Convert.FromBase64String(encoded.ToString()));
            }
            catch(Exception e)
            {
                Debug.Print("[YiGuMuster] Silver load: "+e.Message);
                MusterBehavior.Message("军赏士气记录不全，已保留原有赏金凭据。",Colors.Yellow);
            }
        }
        internal static void Restore(Book book,byte[] bytes)
        {
            var rows=new List<int[]>();
            using(var stream=new MemoryStream(bytes))
            using(var r=new BinaryReader(stream,new UTF8Encoding(false,true)))
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=book.Seed || r.ReadInt32()!=book.All.Count ||
                   r.ReadInt32()!=book.Reports.Count)throw new InvalidDataException("Silver roster");
                int count=r.ReadInt32(),prior=0;
                if(count<1 || count>book.All.Count)throw new InvalidDataException("Silver rows");
                for(int i=0;i<count;i++)
                {
                    int no=r.ReadInt32();
                    if(no<=prior || no>book.All.Count)throw new InvalidDataException("Silver number");
                    var p=book.All[no-1];
                    if(p.No!=no || p.Name!=r.ReadString() || p.Silver40!=r.ReadInt32() || p.Silver40<=0)
                        throw new InvalidDataException("Silver receipt");
                    int cost=r.ReadInt32(),day=r.ReadInt32();
                    if(SilverGrant43.For(cost)==null || day<0)throw new InvalidDataException("Silver terms");
                    rows.Add(new[]{no,cost,day});prior=no;
                }
                if(r.ReadString()!="Silver43" || stream.Position!=stream.Length)throw new InvalidDataException("Silver end");
            }
            foreach(var row in rows)
            {
                var p=book.All[row[0]-1];p.SilverCost43=row[1];p.SilverDay43=row[2];
            }
        }
    }
}
