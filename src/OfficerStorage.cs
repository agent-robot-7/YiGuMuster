using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // Never change the v5 roster layout. The text of the feat is already in
    // History. This optional index powers the per-battle table and name search.
    internal static class OfficerStorage
    {
        private const string Key="yg_muster_officers_321_";
        internal static void Save(IDataStore data,Book book)
        {
            var parts=Pack(book);
            int count=parts.Length;
            data.SyncData(Key+"count",ref count);
            for(int i=0;i<count;i++)data.SyncData(Key+i,ref parts[i]);
        }
        internal static string[] Pack(Book book)
        {
            using(var buf=new MemoryStream())
            {
                int written=0;
                using(var zip=new GZipStream(buf,CompressionMode.Compress,true))
                using(var w=new BinaryWriter(zip,Encoding.UTF8))
                {
                    w.Write(1);w.Write(book.Seed);w.Write(book.Reports.Count);
                    for(int i=0;i<book.Reports.Count;i++)
                    {
                        var battle=book.Reports[i];
                        bool started=false;
                        for(int j=0;j<battle.Rows.Count;j++)
                        {
                            var row=battle.Rows[j];
                            if(row.Officers.Length==0)continue;
                            if(!started)
                            {
                                w.Write(i);w.Write(battle.Day);w.Write(battle.Title??"");w.Write(battle.Rows.Count);
                                started=true;written++;
                            }
                            w.Write(j);w.Write(row.No);w.Write(row.Officers.Length);
                            foreach(var name in row.Officers)w.Write(name);
                        }
                        if(started)w.Write(-1);
                    }
                    w.Write(-1);w.Write("EndOfficers321");
                }
                if(written==0)return new string[0];
                var content=Convert.ToBase64String(buf.ToArray());
                var parts=new List<string>();
                for(int i=0;i<content.Length;i+=Storage.Size)
                    parts.Add(content.Substring(i,Math.Min(Storage.Size,content.Length-i)));
                return parts.ToArray();
            }
        }
        internal static void Load(IDataStore data,Book book)
        {
            int count=0;
            if(!data.SyncData(Key+"count",ref count) || count==0)return;
            if(count<0 || count>65536)throw new InvalidDataException("Officer chunks");
            var parts=new string[count];
            for(int i=0;i<count;i++)
                if(!data.SyncData(Key+i,ref parts[i]) || String.IsNullOrEmpty(parts[i]) || parts[i].Length>Storage.Size)
                    throw new InvalidDataException("Missing officer chunk");
            Restore(book,parts);
        }
        internal static void Restore(Book book,string[] parts)
        {
            if(parts.Length==0)return;
            var pending=new Dictionary<WarRow,string[]>();
            using(var buf=new MemoryStream(Convert.FromBase64String(String.Concat(parts))))
            using(var zip=new GZipStream(buf,CompressionMode.Decompress))
            using(var r=new BinaryReader(zip,Encoding.UTF8))
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=book.Seed || r.ReadInt32()!=book.Reports.Count)
                    throw new InvalidDataException("Wrong officer index");
                int prior=-1;
                for(int i=r.ReadInt32();i!=-1;i=r.ReadInt32())
                {
                    if(i<=prior || i>=book.Reports.Count)throw new InvalidDataException("Officer battle");
                    prior=i;
                    var battle=book.Reports[i];
                    if(r.ReadInt32()!=battle.Day || r.ReadString()!=battle.Title || r.ReadInt32()!=battle.Rows.Count)
                        throw new InvalidDataException("Officer battle changed");
                    int previous=-1;
                    for(int j=r.ReadInt32();j!=-1;j=r.ReadInt32())
                    {
                        if(j<=previous || j>=battle.Rows.Count)throw new InvalidDataException("Officer row");
                        previous=j;
                        var row=battle.Rows[j];
                        if(r.ReadInt32()!=row.No || row.No<1 || row.No>book.All.Count ||
                            book.All[row.No-1].No!=row.No)throw new InvalidDataException("Officer credit");
                        int n=r.ReadInt32();
                        if(n<=0 || n>65536)throw new InvalidDataException("Officer count");
                        var names=new string[n];
                        for(int k=0;k<n;k++)
                        {
                            names[k]=r.ReadString();
                            if(String.IsNullOrWhiteSpace(names[k]))throw new InvalidDataException("No officer name");
                        }
                        pending.Add(row,names);
                    }
                }
                if(r.ReadString()!="EndOfficers321" || zip.ReadByte()!=-1)
                    throw new InvalidDataException("Incomplete officer index");
            }
            // Grant historical victories only after validating the entire index.
            // No new history lines or guessed dates for soldiers from older saves.
            foreach(var pair in pending)
            {
                pair.Key.Officers=pair.Value;
                book.All[pair.Key.No-1].OfficerVictory=true;
            }
        }
    }
}
