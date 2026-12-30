using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // The entire 3.0 archive (including garrison orders) remains byte compatible.
    // A 3.0 save has no additional keys. Older readers simply ignore this block.
    internal static class MarchStorage
    {
        private const string Key="yg_muster_dispatch_31_";
        internal static string[] Pack(Book b)
        {
            var active=b.Marching.Where(p=>p.OnMarch).OrderBy(p=>p.No).ToArray();
            if(active.Length==0)return new string[0];
            using(var buffer=new MemoryStream())
            {
                using(var gzip=new GZipStream(buffer,CompressionMode.Compress,true))
                using(var w=new BinaryWriter(gzip,Encoding.UTF8))
                {
                    w.Write(1);w.Write(b.Seed);w.Write(b.All.Count);w.Write(active.Length);
                    foreach(var p in active)
                    {
                        var o=p.Marching;
                        w.Write(p.No);w.Write(p.Name);w.Write(p.Kind);w.Write(o.Batch);
                        w.Write(o.From);w.Write(o.FromOwner);w.Write(o.FromName);
                        w.Write(o.To);w.Write(o.Leader);w.Write(o.Name);
                        w.Write(o.Start);w.Write(o.Due);w.Write(o.Wait??"");
                    }
                    w.Write("EndMarch31");
                }
                var data=Convert.ToBase64String(buffer.ToArray());
                var parts=new List<string>();
                for(int i=0;i<data.Length;i+=12000)parts.Add(data.Substring(i,Math.Min(12000,data.Length-i)));
                return parts.ToArray();
            }
        }
        internal static void Save(IDataStore data,string[] parts)
        {
            int n=parts.Length;
            data.SyncData(Key+"count",ref n);
            for(int i=0;i<n;i++)data.SyncData(Key+i,ref parts[i]);
        }
        internal static void Load(IDataStore data,Book b)
        {
            int n=0;
            if(!data.SyncData(Key+"count",ref n) || n==0)return;
            if(n<1 || n>65536 || n>b.All.Count+1)throw new InvalidDataException("Dispatch length");
            var parts=new string[n];
            for(int i=0;i<n;i++)
                if(!data.SyncData(Key+i,ref parts[i]) || String.IsNullOrEmpty(parts[i]) || parts[i].Length>12000)
                    throw new InvalidDataException("Missing dispatch chunk");
            Restore(b,parts);
        }
        internal static void Restore(Book b,string[] parts)
        {
            if(parts.Length==0)return;
            var pending=new Dictionary<Person,March>();
            using(var buf=new MemoryStream(Convert.FromBase64String(String.Concat(parts))))
            using(var gzip=new GZipStream(buf,CompressionMode.Decompress))
            using(var r=new BinaryReader(gzip,Encoding.UTF8))
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=b.Seed || r.ReadInt32()!=b.All.Count ||
                    b.Marching.Count!=0)throw new InvalidDataException("Wrong dispatch roster");
                int count=r.ReadInt32();
                if(count<=0 || count>b.All.Count)throw new InvalidDataException("Dispatch count");
                for(int i=0;i<count;i++)
                {
                    int id=r.ReadInt32();
                    if(id<=0 || id>b.All.Count)throw new InvalidDataException("Unknown soldier");
                    var p=b.All[id-1];
                    if(p.No!=id || p.Name!=r.ReadString() || p.Kind!=r.ReadString() ||
                        p.Marching!=null || pending.ContainsKey(p))throw new InvalidDataException("Dispatch identity");
                    var o=new March{Batch=r.ReadInt32(),From=r.ReadString(),FromOwner=r.ReadString(),
                        FromName=r.ReadString(),To=r.ReadString(),Leader=r.ReadString(),Name=r.ReadString(),
                        Start=r.ReadInt64(),Due=r.ReadInt64(),Wait=r.ReadString()};
                    if(!o.Current(p) || !March.Destination(o.To,o.Leader) || o.Batch<1 || o.Start<0 ||
                        o.Due<=o.Start || o.Due>int.MaxValue || o.Due-o.Start>24000 ||
                        o.Name.Length==0 || o.FromName.Length==0)throw new InvalidDataException("Dispatch route");
                    pending.Add(p,o);
                }
                if(r.ReadString()!="EndMarch31" || gzip.ReadByte()!=-1)throw new InvalidDataException("Dispatch trailer");
            }
            foreach(var x in pending){x.Key.Marching=x.Value;b.Marching.Add(x.Key);}
        }
    }
}
