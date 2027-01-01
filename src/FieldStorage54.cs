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
    internal sealed partial class Courier53
    {
        internal Dispatch54 Field=new Dispatch54();
    }
    internal sealed partial class Dispatch54
    {
        internal bool Locked,Manual;
        internal readonly Dictionary<int,Source54> Sources=new Dictionary<int,Source54>();
        internal readonly Dictionary<string,March54> Orders=new Dictionary<string,March54>(StringComparer.Ordinal);
        internal readonly Dictionary<string,int> Cooldown=new Dictionary<string,int>(StringComparer.Ordinal);
    }
    internal sealed partial class Source54
    {
        internal int Number,Kind;
        internal string Party="",Trail="",Battle="";
    }
    internal sealed partial class March54
    {
        internal int Number,Action,Hour,Until,Own;
        internal string Party="",From="",Area="",Target="",Destination="",Subject="";
    }

    internal sealed partial class Book
    {
        internal int FieldCount54;
        internal string[] FieldRaw54=new string[0];
    }

    // Keep the 5.3 inbox byte-compatible. The sidecar records intent, not
    // native objects, and reading it must never issue a movement command.
    internal static class FieldStorage54
    {
        internal const string Prefix="yg_muster_field_54_";
        private const int MaxParts=2048,MaxSources=65536,MaxParties=512;
        private static readonly Encoding Utf8=new UTF8Encoding(false,true);
        private static void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException("Invalid field dispatch archive");
        }
        private static int Count(BinaryReader r,int limit)
        {
            int n=r.ReadInt32();Require(n>=0 && n<=limit);return n;
        }
        private static void CheckOrder(string key,March54 o)
        {
            Require(o!=null && !String.IsNullOrWhiteSpace(o.Party) && key==o.Party &&
                o.Number>=0 && o.Action>=1 && o.Action<=8 && o.Hour>=0 && o.Until>o.Hour && o.Own>=0);
        }
        private static void CheckSource(int key,Source54 s)
        {
            Require(s!=null && s.Number>0 && key==s.Number && s.Kind>=1 && s.Kind<=12 &&
                !String.IsNullOrWhiteSpace(s.Party) && !String.IsNullOrWhiteSpace(s.Trail) &&
                s.Battle!=null && s.Battle.Length<=1024);
        }
        private static Dictionary<int,string> ScoutLetters(Courier53 mail)
        {
            return mail.Letters.Where(l=>l.Kind==0 && !String.IsNullOrWhiteSpace(l.Trail))
                .ToDictionary(l=>l.Number,l=>l.Trail);
        }
        private static string Pack(Book book)
        {
            var field=book.Mail53.Field;
            Require(field.Orders.Count<=MaxParties && field.Cooldown.Count<=MaxParties);
            // Inbox retention can remove a letter while its party is still en route.
            // Expire its source link only. Orders and cooldowns have their own lifetime.
            var letters=ScoutLetters(book.Mail53);
            var sources=new List<Source54>();
            foreach(var pair in field.Sources.OrderBy(x=>x.Key))
            {
                string trail;if(!letters.TryGetValue(pair.Key,out trail))continue;
                CheckSource(pair.Key,pair.Value);
                if(trail==pair.Value.Trail)sources.Add(pair.Value);
            }
            Require(sources.Count<=MaxSources);
            if(!field.Manual && sources.Count==0 && field.Orders.Count==0 && field.Cooldown.Count==0)return "";
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream,Utf8))
            {
                w.Write(1);w.Write(book.Seed);w.Write(field.Manual);
                w.Write(sources.Count);
                foreach(var s in sources)
                {
                    w.Write(s.Number);w.Write(s.Kind);w.Write(s.Party);w.Write(s.Trail);w.Write(s.Battle);
                }
                w.Write(field.Orders.Count);
                foreach(var pair in field.Orders.OrderBy(x=>x.Key,StringComparer.Ordinal))
                {
                    var o=pair.Value;CheckOrder(pair.Key,o);
                    w.Write(o.Number);w.Write(o.Action);w.Write(o.Hour);w.Write(o.Until);w.Write(o.Own);
                    w.Write(o.Party);w.Write(o.From);w.Write(o.Area);w.Write(o.Target);w.Write(o.Destination);w.Write(o.Subject);
                }
                w.Write(field.Cooldown.Count);
                foreach(var pair in field.Cooldown.OrderBy(x=>x.Key,StringComparer.Ordinal))
                {
                    Require(!String.IsNullOrWhiteSpace(pair.Key) && pair.Value>=0);
                    w.Write(pair.Key);w.Write(pair.Value);
                }
                w.Write("EndField54");w.Flush();
                Require(stream.Length<(long)MaxParts*Storage.Size*3/4);
                var bytes=stream.ToArray();
                using(var sha=SHA256.Create())
                    return Convert.ToBase64String(sha.ComputeHash(bytes))+Convert.ToBase64String(bytes);
            }
        }
        private static Dispatch54 Unpack(Book book,string[] parts)
        {
            Require(parts.All(x=>!String.IsNullOrEmpty(x) && x.Length<=Storage.Size));
            var text=String.Concat(parts);
            Require(text.Length>44);
            byte[] bytes=Convert.FromBase64String(text.Substring(44));
            using(var sha=SHA256.Create())
                Require(Convert.ToBase64String(sha.ComputeHash(bytes))==text.Substring(0,44));
            var letters=ScoutLetters(book.Mail53);
            var field=new Dispatch54();
            using(var stream=new MemoryStream(bytes))
            using(var r=new BinaryReader(stream,Utf8))
            {
                Require(r.ReadInt32()==1 && r.ReadInt32()==book.Seed);
                field.Manual=ReadFlag(r);
                var seen=new HashSet<int>();
                int n=Count(r,MaxSources);
                for(int i=0;i<n;i++)
                {
                    var s=new Source54{Number=r.ReadInt32(),Kind=r.ReadInt32(),Party=r.ReadString(),Trail=r.ReadString(),
                        Battle=r.ReadString()};
                    CheckSource(s.Number,s);Require(seen.Add(s.Number));
                    string trail;
                    if(letters.TryGetValue(s.Number,out trail) && trail==s.Trail)field.Sources.Add(s.Number,s);
                }
                n=Count(r,MaxParties);
                for(int i=0;i<n;i++)
                {
                    var o=new March54{Number=r.ReadInt32(),Action=r.ReadInt32(),Hour=r.ReadInt32(),Until=r.ReadInt32(),
                        Own=r.ReadInt32(),Party=r.ReadString(),From=r.ReadString(),Area=r.ReadString(),Target=r.ReadString(),
                        Destination=r.ReadString(),Subject=r.ReadString()};
                    CheckOrder(o.Party,o);field.Orders.Add(o.Party,o);
                }
                n=Count(r,MaxParties);
                for(int i=0;i<n;i++)
                {
                    string id=r.ReadString();int until=r.ReadInt32();
                    Require(!String.IsNullOrWhiteSpace(id) && until>=0);
                    field.Cooldown.Add(id,until);
                }
                Require(r.ReadString()=="EndField54" && stream.Position==stream.Length);
            }
            return field;
        }
        private static bool ReadFlag(BinaryReader r)
        {
            byte flag=r.ReadByte();Require(flag<=1);return flag==1;
        }

        internal static void Load(IDataStore data,Book book)
        {
            int n=0,frozen=0;
            book.FieldCount54=0;book.FieldRaw54=new string[0];
            try
            {
                data.SyncData(Prefix+"frozen",ref frozen);
                data.SyncData(Prefix+"count",ref n);
                book.FieldCount54=n;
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
                    book.FieldRaw54=found.ToArray();
                    Require(n==0 && found.Count==0 && frozen==0);
                    book.Mail53.Field=new Dispatch54{Locked=book.Mail53.Locked};
                    return;
                }
                var parts=book.FieldRaw54=new string[n];
                for(int i=0;i<n;i++)data.SyncData(Prefix+i,ref parts[i]);
                Require(frozen==0 && !book.Mail53.Locked);
                book.Mail53.Field=Unpack(book,parts);
            }
            catch(Exception e)
            {
                book.Mail53.Field=new Dispatch54{Locked=true};
                Debug.Print("[YiGuMuster] Field orders paused: "+e.Message);
            }
        }

        private static void WarnSave(Exception e)
        {
            Debug.Print("[YiGuMuster] Field dispatch save: "+e.Message);
            try
            {
                if(Campaign.Current!=null)
                    MusterBehavior.Message("分队军令保存异常，已暂停传令。请保留旧档。",TaleWorlds.Library.Colors.Yellow);
            }
            catch(Exception error){Debug.Print("[YiGuMuster] Field dispatch warning: "+error.Message);}
        }
        internal static void Save(IDataStore data,Book book)
        {
            var field=book.Mail53.Field;
            if(book.Mail53.Locked)field.Locked=true;
            if(!field.Locked)
            {
                try
                {
                    string text=Pack(book);
                    int n=(text.Length+Storage.Size-1)/Storage.Size;
                    Require(n<=MaxParts);
                    var parts=new string[n];
                    for(int i=0;i<n;i++)parts[i]=text.Substring(i*Storage.Size,Math.Min(Storage.Size,text.Length-i*Storage.Size));
                    book.FieldRaw54=parts;book.FieldCount54=n;
                }
                catch(Exception e){field.Locked=true;WarnSave(e);}
            }
            try
            {
                int n=book.FieldCount54;
                bool ok=data.SyncData(Prefix+"count",ref n);
                for(int i=0;i<book.FieldRaw54.Length;i++)
                {
                    string part=book.FieldRaw54[i];
                    if(part!=null)ok=data.SyncData(Prefix+i,ref part) && ok;
                }
                int frozen=ok && !field.Locked?0:1;
                Require(data.SyncData(Prefix+"frozen",ref frozen) && ok);
            }
            catch(Exception e){field.Locked=true;WarnSave(e);}
        }
    }
}
