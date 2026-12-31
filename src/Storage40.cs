using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using TaleWorlds.CampaignSystem;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    internal sealed partial class Person
    {
        internal readonly List<string> Extra40=new List<string>();
    }

    internal sealed partial class Book
    {
        internal bool Lock40, Training40=true;
        internal int HeraldMode40=1;
        private int settledHall40;
        internal void Award40(Person p,string name,string date)
        {
            if(p==null || String.IsNullOrWhiteSpace(name) || p.Extra40.Count>=100 || p.Extra40.Contains(name))return;
            p.Extra40.Add(name);
            p.Note(date,"授勋 · "+name);
        }
        internal void Audit40(string date)
        {
            if(Lock40)return;
            try
            {
                while(settledHall40<Reports.Count)
                {
                    WarReport r=Reports[settledHall40];
                    if(settledHall40==0 || Posts50.Count==0)ObservePosts50("在任");
                    Settle50(r,settledHall40);
                    SettleCommand40(r);SettleRewards40(r);
                    SettleGear40(r);
                    settledHall40++;
                }
                AuditCommand40(date);
                ObservePosts50(date);
            }
            catch(Exception ex)
            {
                Lock40=true;
                Debug.Print("[YiGuMuster] Hall frozen: "+ex);
            }
        }
        private void WriteHall40(BinaryWriter w)
        {
            w.Write(settledHall40);w.Write(HeraldMode40);w.Write(Training40);
            foreach(var p in All.Where(p=>p.Extra40.Count!=0))
            {
                w.Write(p.No);w.Write(p.Extra40.Count);
                foreach(var award in p.Extra40)w.Write(award);
            }
            w.Write(0);
            WriteCommand40(w);WriteMentor40(w);WriteRewards40(w);
        }
        private void ReadHall40(BinaryReader r)
        {
            settledHall40=r.ReadInt32();HeraldMode40=r.ReadInt32();Training40=r.ReadBoolean();
            if(settledHall40<0 || settledHall40>Reports.Count || HeraldMode40<0 || HeraldMode40>2)
                throw new InvalidDataException("Invalid hall");
            int no;
            while((no=r.ReadInt32())!=0)
            {
                int count=r.ReadInt32();
                if(no<1 || no>All.Count || count<1 || count>100 || All[no-1].Extra40.Count!=0)
                    throw new InvalidDataException("Invalid awards");
                for(int j=0;j<count;j++)All[no-1].Extra40.Add(r.ReadString());
            }
            ReadCommand40(r);ReadMentor40(r);ReadRewards40(r);
        }

        // Two mirrors per domain, in the same campaign save as the bag. A unique
        // generation binds them to one save. Never replay inventory operations.
        private const string Prefix40="yg_muster_40_";
        private string generation40;
        private readonly string[][] raw40=new string[6][];
        private bool preserve40;
        private string[] Pack40(int domain,Action<BinaryWriter> write)
        {
            using(var stream=new MemoryStream())
            {
                using(var zip=new GZipStream(stream,CompressionMode.Compress,true))
                using(var w=new BinaryWriter(zip,Encoding.UTF8))
                {
                    w.Write(1);w.Write(generation40);w.Write(domain);w.Write(Seed);
                    w.Write(All.Count);w.Write(Reports.Count);write(w);w.Write("end40");
                }
                byte[] bytes=stream.ToArray();
                string encoded;
                using(var sha=System.Security.Cryptography.SHA256.Create())
                    encoded=Convert.ToBase64String(sha.ComputeHash(bytes))+Convert.ToBase64String(bytes);
                var parts=new List<string>();
                // Reserve a marker so TaleWorlds' global string deduplication
                // cannot collapse a primary chunk and its mirror to one string.
                int limit=Storage.Size-1;
                for(int i=0;i<encoded.Length;i+=limit)
                    parts.Add(encoded.Substring(i,Math.Min(limit,encoded.Length-i)));
                return parts.ToArray();
            }
        }
        private static byte[] Checked40(string[] parts)
        {
            if(parts==null || parts.Any(String.IsNullOrEmpty))return null;
            try
            {
                string blob=String.Concat(parts);
                if(blob.Length<45)return null;
                byte[] bytes=Convert.FromBase64String(blob.Substring(44));
                using(var sha=System.Security.Cryptography.SHA256.Create())
                    return Convert.ToBase64String(sha.ComputeHash(bytes))==blob.Substring(0,44)?bytes:null;
            }
            catch(FormatException){return null;}
        }
        private void Unpack40(int domain,Action<BinaryReader> read)
        {
            byte[] a=Checked40(raw40[domain]),b=Checked40(raw40[domain+1]);
            if((a==null && b==null) || (a!=null && b!=null && !a.SequenceEqual(b)))
                throw new InvalidDataException("Damaged or conflicting mirrors");
            using(var zip=new GZipStream(new MemoryStream(a??b),CompressionMode.Decompress))
            using(var r=new BinaryReader(zip,Encoding.UTF8))
            {
                if(r.ReadInt32()!=1 || r.ReadString()!=generation40 || r.ReadInt32()!=domain ||
                    r.ReadInt32()!=Seed || r.ReadInt32()!=All.Count || r.ReadInt32()!=Reports.Count)
                    throw new InvalidDataException("Wrong roster or generation");
                read(r);
                if(r.ReadString()!="end40" || zip.ReadByte()!=-1)throw new InvalidDataException("Trailing data");
            }
        }
        internal void Load40(IDataStore data,bool failed)
        {
            settledHall40=Reports.Count;
            try
            {
                int frozen=0;
                bool exists=data.SyncData(Prefix40+"id",ref generation40);
                data.SyncData(Prefix40+"frozen",ref frozen);
                for(int i=0;i<raw40.Length;i++)
                {
                    string key=Prefix40+i+"_";
                    int n=0;
                    if(!data.SyncData(key+"n",ref n) || n<1 || n>65536)continue;
                    raw40[i]=new string[n];
                    for(int j=0;j<n;j++)
                    {
                        string s="";
                        if(data.SyncData(key+j,ref s) && s!=null && s.Length<=Storage.Size)
                            raw40[i][j]=(i%2==1 && s.StartsWith("!",StringComparison.Ordinal))?s.Substring(1):s;
                    }
                }
                if(!exists && frozen==0 && raw40.All(x=>x==null) && !failed){Legacy50();return;} // legacy
                if(failed || !exists || String.IsNullOrEmpty(generation40) || frozen!=0)
                    throw new InvalidDataException("Incomplete save");
                Unpack40(0,ReadGear40);
                Unpack40(2,ReadHall40);
                if(generation40.StartsWith("5-",StringComparison.Ordinal))Unpack40(4,ReadSchool50);
                else if(raw40[4]!=null || raw40[5]!=null)throw new InvalidDataException("Mismatched training records");
                else Legacy50();
            }
            catch(Exception ex)
            {
                preserve40=Lock40=true;
                Debug.Print("[YiGuMuster] Hall load: "+ex);
            }
        }
        internal bool Save40(IDataStore data,bool stored)
        {
            // Even if another section cannot serialize, persist the current escrow.
            // An earlier, already redeemed receipt must never become live again.
            bool ok=stored && !Lock40 && !moving40 && !paying40;
            if(!preserve40)
            {
                generation40="5-"+Guid.NewGuid().ToString("N");
                for(int i=0;i<raw40.Length;i++)raw40[i]=null;
                try
                {
                    raw40[0]=raw40[1]=Pack40(0,WriteGear40);
                    raw40[2]=raw40[3]=Pack40(2,WriteHall40);
                    raw40[4]=raw40[5]=Pack40(4,WriteSchool50);
                }
                catch(Exception ex){ok=false;Debug.Print("[YiGuMuster] Hall pack: "+ex);}
            }
            string id=generation40??"";
            try
            {
                ok=data.SyncData(Prefix40+"id",ref id) && ok;
                for(int i=0;i<raw40.Length;i++)
                {
                    if(raw40[i]==null)continue;
                    string key=Prefix40+i+"_";
                    int n=raw40[i].Length;
                    ok=data.SyncData(key+"n",ref n) && ok;
                    for(int j=0;j<n;j++)
                    {
                        string part=raw40[i][j]??"";
                        if(i%2==1 && part.Length<Storage.Size)part="!"+part;
                        ok=data.SyncData(key+j,ref part) && ok;
                    }
                }
                int frozen=ok?0:1;
                return data.SyncData(Prefix40+"frozen",ref frozen) && ok;
            }
            catch(Exception ex){Debug.Print("[YiGuMuster] Hall save: "+ex);return false;}
        }
    }
}
