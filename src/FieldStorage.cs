using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // One optional snapshot per encounter. No Hero, Party, face code or
    // texture is serialized. -1 is unavailable, distinct from zero losses.
    internal sealed class FieldRecord
    {
        internal string FoeId="", Foe="", Leader="";
        internal int Ours=-1, Enemy=-1, OurParties=-1, EnemyParties=-1, OurLoss=-1, EnemyLoss=-1;
        internal int OurDead=-1, EnemyDead=-1;
    }

    internal static class FieldStorage
    {
        const string Key="yg_muster_field_330_";
        internal static void Save(IDataStore data,Book book)
        {
            string[] parts=Pack(book);
            int n=parts.Length;
            data.SyncData(Key+"count",ref n);
            for(int i=0;i<n;i++)data.SyncData(Key+i,ref parts[i]);
        }
        internal static void Load(IDataStore data,Book book)
        {
            int n=0;
            if(!data.SyncData(Key+"count",ref n)||n==0)return;
            if(n<0||n>65536)throw new InvalidDataException("Invalid field chunks");
            var parts=new string[n];
            for(int i=0;i<n;i++)
                if(!data.SyncData(Key+i,ref parts[i]) || String.IsNullOrEmpty(parts[i]) || parts[i].Length>Storage.Size)
                    throw new InvalidDataException("Missing field chunk");
            Restore(book,parts);
        }
        internal static string[] Pack(Book book)
        {
            if(!book.Reports.Exists(r=>r.Field!=null))return new string[0];
            using(var buf=new MemoryStream())
            {
                using(var zip=new GZipStream(buf,CompressionMode.Compress,true))
                using(var w=new BinaryWriter(zip,Encoding.UTF8))
                {
                    w.Write(1);w.Write(book.Seed);w.Write(book.Reports.Count);
                    for(int i=0;i<book.Reports.Count;i++)
                    {
                        var r=book.Reports[i];var f=r.Field;
                        if(f==null)continue;
                        w.Write(i);w.Write(r.Day);w.Write(r.Own);w.Write(r.Title??"");w.Write(r.Rows.Count);
                        w.Write(f.FoeId??"");w.Write(f.Foe??"");w.Write(f.Leader??"");
                        w.Write(f.Ours);w.Write(f.Enemy);w.Write(f.OurParties);w.Write(f.EnemyParties);
                        w.Write(f.OurLoss);w.Write(f.EnemyLoss);
                        w.Write(f.OurDead);w.Write(f.EnemyDead);
                    }
                    w.Write(-1);w.Write("EndField330");
                }
                var text=Convert.ToBase64String(buf.ToArray());
                var chunks=new List<string>();
                for(int k=0;k<text.Length;k+=Storage.Size)
                    chunks.Add(text.Substring(k,Math.Min(text.Length-k,Storage.Size)));
                return chunks.ToArray();
            }
        }
        private static int Number(BinaryReader r)
        {
            int n=r.ReadInt32();
            if(n< -1)throw new InvalidDataException("Field count");
            return n;
        }
        internal static void Restore(Book book,string[] parts)
        {
            if(parts.Length==0)return;
            var loaded=new Dictionary<WarReport,FieldRecord>();
            using(var buf=new MemoryStream(Convert.FromBase64String(String.Concat(parts))))
            using(var zip=new GZipStream(buf,CompressionMode.Decompress))
            using(var r=new BinaryReader(zip,Encoding.UTF8))
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=book.Seed || r.ReadInt32()!=book.Reports.Count)
                    throw new InvalidDataException("Field index");
                int prior=-1;
                for(int i=r.ReadInt32();i!=-1;i=r.ReadInt32())
                {
                    if(i<=prior || i>=book.Reports.Count)throw new InvalidDataException("Field order");
                    prior=i;
                    var report=book.Reports[i];
                    if(r.ReadInt32()!=report.Day || r.ReadBoolean()!=report.Own || r.ReadString()!=report.Title ||
                        r.ReadInt32()!=report.Rows.Count)throw new InvalidDataException("Field mismatch");
                    loaded.Add(report,new FieldRecord{FoeId=r.ReadString(),Foe=r.ReadString(),Leader=r.ReadString(),
                        Ours=Number(r),Enemy=Number(r),OurParties=Number(r),EnemyParties=Number(r),
                        OurLoss=Number(r),EnemyLoss=Number(r),OurDead=Number(r),EnemyDead=Number(r)});
                }
                if(r.ReadString()!="EndField330" || zip.ReadByte()!=-1)throw new InvalidDataException("Incomplete field data");
            }
            foreach(var row in loaded)row.Key.Field=row.Value;
        }
    }
}
