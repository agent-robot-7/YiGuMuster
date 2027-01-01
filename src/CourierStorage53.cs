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
        internal bool Locked,Quiet53;
        internal int Next=1;
        internal readonly Dictionary<string,FortOrder53> Orders=new Dictionary<string,FortOrder53>(StringComparer.Ordinal);
        internal readonly Dictionary<string,Sighting53> Scouts=new Dictionary<string,Sighting53>(StringComparer.Ordinal);
        internal readonly List<Letter53> Letters=new List<Letter53>();
    }

    internal sealed partial class Sighting53
    {
        internal string Id="",From="",Area="",Summary="";
        internal int Hour,Seen,Size,Rank,Kind,Focus;
    }

    internal sealed partial class FortOrder53
    {
        internal string Id="",Name="",Chief="",Deputy="",Camp="",Enemy="",Relief="",ReliefName="",Commander="";
        internal int Policy,Limit=500,Food=7,Mode,Serial,Started,ReliefAt,Alarm;
        internal bool Low,InBattle;
    }

    internal sealed partial class Letter53
    {
        internal int Number,Serial,Hour,Kind,Policy,Own,Foes,Grain,Report;
        internal string Place="",Name="",From="",Date="",Subject="",Body="",Reply="",Trail="";
        internal bool Read,Closed;
    }

    internal sealed partial class Book
    {
        internal Courier53 Mail53=new Courier53();
        internal int MailCount53;
        internal string[] MailRaw53=new string[0];
    }

    // This optional ledger never owns troops or inventory. A broken or newer
    // edition is retained verbatim, never replayed or merged into the base roster.
    internal static class CourierStorage53
    {
        internal const string Prefix="yg_muster_courier_53_";
        private const int MaxParts=2048,MaxOrders=8192,MaxLetters=65536,MaxScouts=8192;
        private static readonly Encoding Utf8=new UTF8Encoding(false,true);

        private static void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException("Invalid courier ledger");
        }
        private static void Validate(Courier53 mail,int reports)
        {
            Require(mail.Next>0 && mail.Orders.Count<=MaxOrders && mail.Letters.Count<=MaxLetters &&
                mail.Scouts.Count<=MaxScouts);
            foreach(var pair in mail.Scouts)
            {
                var s=pair.Value;
                Require(s!=null && !String.IsNullOrWhiteSpace(s.Id) && pair.Key==s.Id &&
                    s.Hour>=0 && s.Seen>=0 && s.Size>=0 && s.Rank>=0 && s.Rank<=3 &&
                    s.Kind>=0 && s.Kind<=12 && s.Focus>=0);
            }
            foreach(var pair in mail.Orders)
            {
                var o=pair.Value;
                Require(o!=null && !String.IsNullOrWhiteSpace(o.Id) && pair.Key==o.Id &&
                    o.Policy>=0 && o.Policy<=3 && o.Mode>=0 && o.Mode<=2 &&
                    o.Serial>=0 && o.Serial<mail.Next && o.Limit>=1 && o.Limit<=99999 && o.Food>=1 && o.Food<=90 &&
                    o.Started>=-1 && o.ReliefAt>=-1 && o.Alarm>=0 && o.Alarm<=2);
            }
            var seen=new HashSet<int>();
            foreach(var l in mail.Letters)
                Require(l!=null && l.Number>0 && l.Number<mail.Next && seen.Add(l.Number) &&
                    l.Serial>=0 && l.Serial<mail.Next && l.Hour>=-1 && l.Policy>=0 && l.Policy<=3 &&
                    l.Kind>=0 && l.Kind<=12 && l.Own>=-1 && l.Foes>=-1 && l.Grain>=-1 &&
                    l.Report>=0 && l.Report<=reports);
        }
        private static string Pack(Book book)
        {
            var mail=book.Mail53;
            Validate(mail,book.Reports.Count);
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream,Utf8))
            {
                w.Write(1);w.Write(book.Seed);w.Write(book.All.Count);w.Write(book.Reports.Count);
                w.Write(mail.Next);w.Write(mail.Orders.Count);
                foreach(var o in mail.Orders.Values.OrderBy(x=>x.Id,StringComparer.Ordinal))
                {
                    w.Write(o.Id);w.Write(o.Name);w.Write(o.Chief);w.Write(o.Deputy);w.Write(o.Camp);
                    w.Write(o.Enemy);w.Write(o.Relief);w.Write(o.ReliefName);w.Write(o.Commander);
                    w.Write(o.Policy);w.Write(o.Limit);w.Write(o.Food);w.Write(o.Mode);
                    w.Write(o.Serial);w.Write(o.Started);w.Write(o.ReliefAt);w.Write(o.Alarm);
                    w.Write(o.Low);w.Write(o.InBattle);
                }
                w.Write(mail.Letters.Count);
                foreach(var l in mail.Letters)
                {
                    w.Write(l.Number);w.Write(l.Serial);w.Write(l.Hour);w.Write(l.Kind);w.Write(l.Policy);
                    w.Write(l.Own);w.Write(l.Foes);w.Write(l.Grain);w.Write(l.Report);
                    w.Write(l.Place);w.Write(l.Name);w.Write(l.From);w.Write(l.Date);w.Write(l.Subject);
                    w.Write(l.Body);w.Write(l.Reply);w.Write(l.Read);w.Write(l.Closed);w.Write(l.Trail);
                }
                // The letter may survive expiry of its scout report.
                w.Write(mail.Quiet53);w.Write(mail.Scouts.Count);
                foreach(var s in mail.Scouts.Values.OrderBy(x=>x.Id,StringComparer.Ordinal))
                {
                    w.Write(s.Id);w.Write(s.From);w.Write(s.Area);w.Write(s.Summary);
                    w.Write(s.Hour);w.Write(s.Seen);w.Write(s.Size);w.Write(s.Rank);w.Write(s.Kind);w.Write(s.Focus);
                }
                w.Write("EndCourier53");w.Flush();
                Require(stream.Length<(long)MaxParts*Storage.Size*3/4);
                var bytes=stream.ToArray();
                using(var sha=SHA256.Create())
                    return Convert.ToBase64String(sha.ComputeHash(bytes))+Convert.ToBase64String(bytes);
            }
        }
        private static Courier53 Unpack(Book book,string[] parts)
        {
            Require(parts.All(s=>!String.IsNullOrEmpty(s) && s.Length<=Storage.Size));
            var text=String.Concat(parts);
            Require(text.Length>44);
            var bytes=Convert.FromBase64String(text.Substring(44));
            using(var sha=SHA256.Create())
                Require(Convert.ToBase64String(sha.ComputeHash(bytes))==text.Substring(0,44));
            using(var stream=new MemoryStream(bytes))
            using(var r=new BinaryReader(stream,Utf8))
            {
                Require(r.ReadInt32()==1 && r.ReadInt32()==book.Seed &&
                    r.ReadInt32()==book.All.Count && r.ReadInt32()==book.Reports.Count);
                var mail=new Courier53{Next=r.ReadInt32()};
                int orders=r.ReadInt32();
                Require(orders>=0 && orders<=MaxOrders);
                for(int i=0;i<orders;i++)
                {
                    var o=new FortOrder53{
                        Id=r.ReadString(),Name=r.ReadString(),Chief=r.ReadString(),Deputy=r.ReadString(),Camp=r.ReadString(),
                        Enemy=r.ReadString(),Relief=r.ReadString(),ReliefName=r.ReadString(),Commander=r.ReadString(),
                        Policy=r.ReadInt32(),Limit=r.ReadInt32(),Food=r.ReadInt32(),Mode=r.ReadInt32(),
                        Serial=r.ReadInt32(),Started=r.ReadInt32(),ReliefAt=r.ReadInt32(),Alarm=r.ReadInt32(),
                        Low=r.ReadBoolean(),InBattle=r.ReadBoolean()};
                    mail.Orders.Add(o.Id,o);
                }
                int letters=r.ReadInt32();
                Require(letters>=0 && letters<=MaxLetters);
                for(int i=0;i<letters;i++)mail.Letters.Add(new Letter53{
                    Number=r.ReadInt32(),Serial=r.ReadInt32(),Hour=r.ReadInt32(),Kind=r.ReadInt32(),Policy=r.ReadInt32(),
                    Own=r.ReadInt32(),Foes=r.ReadInt32(),Grain=r.ReadInt32(),Report=r.ReadInt32(),
                    Place=r.ReadString(),Name=r.ReadString(),From=r.ReadString(),Date=r.ReadString(),Subject=r.ReadString(),
                    Body=r.ReadString(),Reply=r.ReadString(),Read=r.ReadBoolean(),Closed=r.ReadBoolean(),Trail=r.ReadString()});
                mail.Quiet53=r.ReadBoolean();
                int scouts=r.ReadInt32();
                Require(scouts>=0 && scouts<=MaxScouts);
                for(int i=0;i<scouts;i++)
                {
                    var s=new Sighting53{
                        Id=r.ReadString(),From=r.ReadString(),Area=r.ReadString(),Summary=r.ReadString(),
                        Hour=r.ReadInt32(),Seen=r.ReadInt32(),Size=r.ReadInt32(),Rank=r.ReadInt32(),
                        Kind=r.ReadInt32(),Focus=r.ReadInt32()};
                    mail.Scouts.Add(s.Id,s);
                }
                Require(r.ReadString()=="EndCourier53" && stream.Position==stream.Length);
                Validate(mail,book.Reports.Count);
                return mail;
            }
        }
        private static void WarnSave(Exception e)
        {
            Debug.Print("[YiGuMuster] Courier archive: "+e.Message);
            try
            {
                if(Campaign.Current!=null)
                    MusterBehavior.Message("军书保存异常，密令已暂停。请保留旧档。",TaleWorlds.Library.Colors.Yellow);
            }
            catch(Exception error){Debug.Print("[YiGuMuster] Courier warning: "+error.Message);}
        }
        internal static void Load(IDataStore data,Book book)
        {
            int n=0,frozen=0;
            book.MailRaw53=new string[0];book.MailCount53=0;
            try
            {
                data.SyncData(Prefix+"frozen",ref frozen);
                data.SyncData(Prefix+"count",ref n);
                book.MailCount53=n;
                if(n<1 || n>MaxParts)
                {
                    // A missing count alone is normal for old saves. A surviving
                    // payload means a damaged header: preserve it and fail closed.
                    var found=new List<string>();
                    for(int i=0;i<MaxParts;i++)
                    {
                        string chunk=null;
                        if(!data.SyncData(Prefix+i,ref chunk) || chunk==null)break;
                        found.Add(chunk);
                    }
                    book.MailRaw53=found.ToArray();
                    Require(n==0 && found.Count==0 && frozen==0);
                    book.Mail53=new Courier53();
                    return;
                }
                var parts=book.MailRaw53=new string[n];
                // Read every surviving chunk before validating any single chunk.
                for(int i=0;i<n;i++)data.SyncData(Prefix+i,ref parts[i]);
                Require(frozen==0);
                book.Mail53=Unpack(book,parts);
            }
            catch(Exception e)
            {
                book.Mail53=new Courier53{Locked=true};
                // Campaign welcome displays one notice after leaving the loading screen.
                Debug.Print("[YiGuMuster] Courier load: "+e.Message);
            }
        }
        internal static void Save(IDataStore data,Book book)
        {
            if(!book.Mail53.Locked)
            {
                try
                {
                    string text=book.Mail53.Orders.Count==0 && book.Mail53.Letters.Count==0 &&
                        book.Mail53.Scouts.Count==0 && !book.Mail53.Quiet53 && book.Mail53.Next==1?"":Pack(book);
                    int n=(text.Length+Storage.Size-1)/Storage.Size;
                    Require(n<=MaxParts);
                    var parts=new string[n];
                    for(int i=0;i<n;i++)parts[i]=text.Substring(i*Storage.Size,Math.Min(Storage.Size,text.Length-i*Storage.Size));
                    book.MailRaw53=parts;book.MailCount53=n;
                }
                catch(Exception e){book.Mail53.Locked=true;WarnSave(e);}
            }
            try
            {
                int n=book.MailCount53;
                bool ok=data.SyncData(Prefix+"count",ref n);
                for(int i=0;i<book.MailRaw53.Length;i++)
                {
                    string part=book.MailRaw53[i];
                    if(part!=null)ok=data.SyncData(Prefix+i,ref part) && ok;
                }
                int frozen=ok && !book.Mail53.Locked?0:1;
                Require(data.SyncData(Prefix+"frozen",ref frozen) && ok);
            }
            catch(Exception e){book.Mail53.Locked=true;WarnSave(e);}
        }
    }
}
