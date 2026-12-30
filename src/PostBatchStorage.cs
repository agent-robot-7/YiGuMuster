using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // Versioned independently of the campaign roster and pending orders.
    // Only current members need a link. Earlier postings live in History.
    internal static class PostBatchStorage
    {
        private const string Key="yg_muster_post_32_";
        internal static string[] Pack(Book book)
        {
            if(book.LastPosting==0)return new string[0];
            var groups=book.All.Where(p=>p.Stationed && p.Posting!=null)
                .GroupBy(p=>p.Posting).OrderBy(g=>g.Key.Id).ToList();
            using(var buf=new MemoryStream())
            {
                using(var zip=new GZipStream(buf,CompressionMode.Compress,true))
                using(var w=new BinaryWriter(zip,Encoding.UTF8))
                {
                    w.Write(1);w.Write(book.Seed);w.Write(book.All.Count);
                    w.Write(book.LastPosting);w.Write(groups.Count);
                    int previous=0;
                    foreach(var group in groups)
                    {
                        var batch=group.Key;
                        string site=group.First().Post;
                        if(batch.Id<=previous || batch.Id>book.LastPosting || group.Count()>batch.Count ||
                           batch.Count>book.All.Count || group.Any(p=>p.Post!=site))
                            throw new InvalidDataException("Invalid posting membership");
                        previous=batch.Id;
                        w.Write(batch.Id);w.Write(site);w.Write(batch.Date);w.Write(batch.From);
                        w.Write(batch.Count);w.Write(group.Count());
                        foreach(var p in group){w.Write(p.No);w.Write(p.Kind);w.Write(p.Name);}
                    }
                    w.Write("EndPost32");
                }
                string data=Convert.ToBase64String(buf.ToArray());
                var parts=new List<string>();
                for(int i=0;i<data.Length;i+=Storage.Size)
                    parts.Add(data.Substring(i,Math.Min(Storage.Size,data.Length-i)));
                return parts.ToArray();
            }
        }
        internal static void Save(IDataStore data,string[] parts)
        {
            int n=parts.Length;
            data.SyncData(Key+"count",ref n);
            for(int i=0;i<n;i++)data.SyncData(Key+i,ref parts[i]);
        }
        internal static void Load(IDataStore data,Book book)
        {
            int n=0;
            if(!data.SyncData(Key+"count",ref n) || n==0){book.RecoverPostingCounter();return;}
            if(n<0 || n>65536 || n>book.All.Count+1)throw new InvalidDataException("Posting chunks");
            var parts=new string[n];
            for(int i=0;i<n;i++)
                if(!data.SyncData(Key+i,ref parts[i]) || String.IsNullOrEmpty(parts[i]) || parts[i].Length>Storage.Size)
                    throw new InvalidDataException("Missing posting chunk");
            Restore(book,parts);
        }
        internal static void Restore(Book book,string[] parts)
        {
            if(parts.Length==0){book.RecoverPostingCounter();return;}
            // Read every row first. A missing chunk or stale identity must not
            // make a partial group available to the whole-batch action.
            var pending=new Dictionary<Person,PostBatch>();
            int last;
            using(var buf=new MemoryStream(Convert.FromBase64String(String.Concat(parts))))
            using(var zip=new GZipStream(buf,CompressionMode.Decompress))
            using(var r=new BinaryReader(zip,Encoding.UTF8))
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=book.Seed || r.ReadInt32()!=book.All.Count)
                    throw new InvalidDataException("Wrong posting roster");
                last=r.ReadInt32();
                int count=r.ReadInt32(),previous=0;
                if(last<1 || count<0 || count>book.All.Count || count>last)
                    throw new InvalidDataException("Posting count");
                for(int i=0;i<count;i++)
                {
                    int id=r.ReadInt32();
                    string site=r.ReadString();
                    var batch=new PostBatch{Id=id,Date=r.ReadString(),From=r.ReadString(),Count=r.ReadInt32()};
                    int n=r.ReadInt32();
                    if(id<=previous || id>last || n<1 || n>batch.Count || batch.Count>book.All.Count ||
                        n>book.All.Count-pending.Count || site.Length==0 || batch.From.Length==0)
                        throw new InvalidDataException("Invalid posting");
                    previous=id;
                    for(int j=0;j<n;j++)
                    {
                        int member=r.ReadInt32();
                        if(member<1 || member>book.All.Count)throw new InvalidDataException("Posting soldier");
                        var p=book.All[member-1];
                        if(p.No!=member || !p.Stationed || p.Post!=site || p.Kind!=r.ReadString() ||
                            p.Name!=r.ReadString() || p.Posting!=null || pending.ContainsKey(p))
                            throw new InvalidDataException("Posting mismatch");
                        pending.Add(p,batch);
                    }
                }
                if(r.ReadString()!="EndPost32" || zip.ReadByte()!=-1)throw new InvalidDataException("Posting trailer");
            }
            book.LastPosting=last;
            foreach(var item in pending)item.Key.Posting=item.Value;
        }
    }
}
