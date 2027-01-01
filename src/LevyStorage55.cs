using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using TaleWorlds.CampaignSystem;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        internal int LevyCount55;
        internal string[] LevyRaw55=new string[0];
    }

    // Pure sidecar. Loading or saving a levy never issues orders, moves a soldier
    // or settles money; the campaign roster already contains all committed hires.
    internal static class LevyStorage55
    {
        internal const string Prefix="yg_muster_levy_55_";
        private const int MaxParts=2048,MaxOrders=512,MaxGuard=4096,MaxHires=500,MaxSites=12;
        private static readonly Encoding Utf8=new UTF8Encoding(false,true);

        private static void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException("Invalid levy archive");
        }
        private static int Count(BinaryReader r,int max)
        {
            int n=r.ReadInt32();Require(n>=0 && n<=max);return n;
        }
        private static bool Flag(BinaryReader r)
        {
            byte value=r.ReadByte();Require(value<=1);return value==1;
        }
        private static bool Identifier(string id)
        {
            return !String.IsNullOrWhiteSpace(id) && id.Length<=1024 && !id.Any(Char.IsControl);
        }
        private static void Validate(Book book,LevyState55 state)
        {
            Require(state.Next>0 && state.Orders.Count<=MaxOrders && state.Filled.Count<=book.All.Count);
            Func<int,bool> known=n=>n>0 && n<=book.All.Count && book.All[n-1].No==n;
            Require(state.Filled.All(known));
            var batches=new HashSet<int>();
            var camps=new HashSet<int>();
            var parties=new HashSet<string>(StringComparer.Ordinal);
            var gaps=new HashSet<int>();
            foreach(var o in state.Orders)
            {
                Require(o!=null && o.Batch>0 && o.Batch<state.Next && batches.Add(o.Batch) &&
                    o.Camp>=0 && o.Camp<book.Corps.Count && camps.Add(o.Camp) &&
                    Identifier(o.Party) && parties.Add(o.Party) && Identifier(o.Chief) &&
                    Identifier(o.Site) && Identifier(o.Kind) && o.ChiefName.Length<=1024 &&
                    o.Name.Length<=1024 && o.Place.Length<=1024 && o.Unit.Length<=1024 && o.Note.Length<=8192);
                Require(o.Count>=1 && o.Count<=MaxHires && o.Days>=1 && o.Days<=90 &&
                    o.Budget>=1 && o.Budget<=99999999 && o.Spent>=0 && o.Spent<=o.Budget &&
                    o.Until>0 && o.Next>=0 && o.Pending>=0 && o.Handed>=0 && o.Hold>=0);
                Require(o.Route.Count>=1 && o.Route.Count<=MaxSites && o.Route.All(Identifier) &&
                    o.Route.Distinct(StringComparer.Ordinal).Count()==o.Route.Count &&
                    o.Cursor>=0 && o.Cursor<o.Route.Count);
                Require(o.Guards.Count<=MaxGuard && o.Hired.Count<=o.Count &&
                    o.Gaps.Count==(o.Refill?o.Count:0));
                var troops=new HashSet<int>();
                foreach(int n in o.Guards.Concat(o.Hired))Require(known(n) && troops.Add(n));
                Require(o.Handed<=troops.Count && o.Waiting.Count<=troops.Count &&
                    o.Waiting.All(n=>troops.Remove(n)));
                // A dead recruit can also be a historical gap in a later batch.
                // Check only this order's receipts, not current rank or assignment.
                for(int i=0;i<o.Gaps.Count;i++)
                {
                    int n=o.Gaps[i];
                    Require(known(n) && gaps.Add(n) && state.Filled.Contains(n)==(i<o.Hired.Count));
                }
            }
        }
        private static void WriteList(BinaryWriter w,List<int> members)
        {
            w.Write(members.Count);foreach(int n in members)w.Write(n);
        }
        private static List<int> ReadList(BinaryReader r,int max)
        {
            int count=Count(r,max);
            var members=new List<int>(count);
            for(int i=0;i<count;i++)members.Add(r.ReadInt32());
            return members;
        }
        private static string Pack(Book book)
        {
            var s=book.Mail53.Levy;
            Validate(book,s);
            if(s.Next==1 && s.Orders.Count==0 && s.Filled.Count==0)return "";
            using(var buffer=new MemoryStream())
            using(var w=new BinaryWriter(buffer,Utf8))
            {
                w.Write(1);w.Write(book.Seed);w.Write(s.Next);
                w.Write(s.Filled.Count);foreach(int n in s.Filled.OrderBy(x=>x))w.Write(n);
                w.Write(s.Orders.Count);
                foreach(var o in s.Orders)
                {
                    w.Write(o.Batch);w.Write(o.Camp);w.Write(o.Count);w.Write(o.Budget);w.Write(o.Spent);
                    w.Write(o.Days);w.Write(o.Until);w.Write(o.Next);w.Write(o.Pending);w.Write(o.Cursor);
                    w.Write(o.Handed);w.Write(o.Hold);
                    w.Write(o.Temporary);w.Write(o.Back);w.Write(o.Roving);w.Write(o.Similar);w.Write(o.Refill);
                    w.Write(o.Party);w.Write(o.Chief);w.Write(o.ChiefName);w.Write(o.Name);w.Write(o.Site);
                    w.Write(o.Place);w.Write(o.Kind);w.Write(o.Unit);w.Write(o.Note);
                    WriteList(w,o.Guards);WriteList(w,o.Hired);WriteList(w,o.Gaps);WriteList(w,o.Waiting);
                    w.Write(o.Route.Count);foreach(string site in o.Route)w.Write(site);
                    Require(buffer.Length<(long)MaxParts*Storage.Size*3/4);
                }
                w.Write("EndLevy55");w.Flush();
                var bytes=buffer.ToArray();
                using(var sha=SHA256.Create())
                    return Convert.ToBase64String(sha.ComputeHash(bytes))+Convert.ToBase64String(bytes);
            }
        }
        private static LevyState55 Unpack(Book book,string[] parts)
        {
            Require(parts.All(x=>!String.IsNullOrEmpty(x) && x.Length<=Storage.Size));
            var text=String.Concat(parts);Require(text.Length>44);
            byte[] bytes=Convert.FromBase64String(text.Substring(44));
            using(var sha=SHA256.Create())Require(Convert.ToBase64String(sha.ComputeHash(bytes))==text.Substring(0,44));
            var state=new LevyState55();
            using(var stream=new MemoryStream(bytes))
            using(var r=new BinaryReader(stream,Utf8))
            {
                Require(r.ReadInt32()==1 && r.ReadInt32()==book.Seed);
                state.Next=r.ReadInt32();
                int n=Count(r,book.All.Count);
                for(int i=0;i<n;i++)Require(state.Filled.Add(r.ReadInt32()));
                n=Count(r,MaxOrders);
                for(int i=0;i<n;i++)
                {
                    var o=new Levy55{
                        Batch=r.ReadInt32(),Camp=r.ReadInt32(),Count=r.ReadInt32(),Budget=r.ReadInt32(),Spent=r.ReadInt32(),
                        Days=r.ReadInt32(),Until=r.ReadInt32(),Next=r.ReadInt32(),Pending=r.ReadInt32(),Cursor=r.ReadInt32(),
                        Handed=r.ReadInt32(),Hold=r.ReadInt32(),
                        Temporary=Flag(r),Back=Flag(r),Roving=Flag(r),Similar=Flag(r),Refill=Flag(r),
                        Party=r.ReadString(),Chief=r.ReadString(),ChiefName=r.ReadString(),Name=r.ReadString(),Site=r.ReadString(),
                        Place=r.ReadString(),Kind=r.ReadString(),Unit=r.ReadString(),Note=r.ReadString(),
                        Guards=ReadList(r,MaxGuard),Hired=ReadList(r,MaxHires),Gaps=ReadList(r,MaxHires),
                        Waiting=ReadList(r,MaxGuard+MaxHires)};
                    int m=Count(r,MaxSites);for(int j=0;j<m;j++)o.Route.Add(r.ReadString());
                    state.Orders.Add(o);
                }
                Require(r.ReadString()=="EndLevy55" && stream.Position==stream.Length);
            }
            Validate(book,state);return state;
        }

        internal static void Load(IDataStore data,Book book)
        {
            int n=0,frozen=0;
            book.LevyCount55=0;book.LevyRaw55=new string[0];
            try
            {
                data.SyncData(Prefix+"frozen",ref frozen);
                data.SyncData(Prefix+"count",ref n);
                book.LevyCount55=n;
                // An old save has no header and no payload. Preserve orphaned
                // chunks if a damaged header would otherwise hide live orders.
                if(n<1 || n>MaxParts)
                {
                    var found=new List<string>();
                    for(int i=0;i<MaxParts;i++)
                    {
                        string chunk=null;
                        if(!data.SyncData(Prefix+i,ref chunk) || chunk==null)break;
                        found.Add(chunk);
                    }
                    book.LevyRaw55=found.ToArray();
                    Require(n==0 && found.Count==0 && frozen==0);
                    book.Mail53.Levy=new LevyState55{Locked=book.Mail53.Locked};
                    return;
                }
                var parts=book.LevyRaw55=new string[n];
                for(int i=0;i<n;i++)data.SyncData(Prefix+i,ref parts[i]);
                Require(frozen==0 && !book.Mail53.Locked);
                book.Mail53.Levy=Unpack(book,parts);
            }
            catch(Exception e)
            {
                book.Mail53.Levy=new LevyState55{Locked=true};
                Debug.Print("[YiGuMuster] Levy orders paused: "+e.Message);
            }
        }

        private static void WarnSave(Exception e)
        {
            Debug.Print("[YiGuMuster] Levy orders paused on save: "+e.Message);
        }
        internal static void Save(IDataStore data,Book book)
        {
            var levy=book.Mail53.Levy;
            if(book.Mail53.Locked)levy.Locked=true;
            if(!levy.Locked)
            {
                try
                {
                    string text=Pack(book);
                    int n=(text.Length+Storage.Size-1)/Storage.Size;
                    Require(n<=MaxParts);
                    var parts=new string[n];
                    for(int i=0;i<n;i++)parts[i]=text.Substring(i*Storage.Size,Math.Min(Storage.Size,text.Length-i*Storage.Size));
                    book.LevyRaw55=parts;book.LevyCount55=n;
                }
                catch(Exception e){levy.Locked=true;WarnSave(e);}
            }
            try
            {
                int n=book.LevyCount55;
                bool ok=data.SyncData(Prefix+"count",ref n);
                for(int i=0;i<book.LevyRaw55.Length;i++)
                {
                    string part=book.LevyRaw55[i];
                    if(part!=null)ok=data.SyncData(Prefix+i,ref part) && ok;
                }
                int frozen=ok && !levy.Locked?0:1;
                Require(data.SyncData(Prefix+"frozen",ref frozen) && ok);
            }
            catch(Exception e){levy.Locked=true;WarnSave(e);}
        }
    }
}
