using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using Debug=TaleWorlds.Library.Debug;
using Colors=TaleWorlds.Library.Colors;

namespace YiGuMuster
{
    internal sealed partial class Book
    {
        // Only positive evidence from the main party can add a former follower.
        // This is deliberately not a Person and carries no inferred career.
        internal readonly Dictionary<string,string> SeenGenerals42=new Dictionary<string,string>(StringComparer.Ordinal);
        internal static bool ValidSeen42(string key,string name)
        {
            if(String.IsNullOrWhiteSpace(key) || key.Length>512 || key.Any(Char.IsControl) ||
               String.IsNullOrWhiteSpace(name) || name.Length>256 || name.Any(Char.IsControl))return false;
            int pos=key.IndexOf('@'),id;
            return pos>0 && pos<key.Length-1 && Int32.TryParse(key.Substring(0,pos),out id) && id>0;
        }
        internal void RememberGeneral42(string key,string name)
        {
            if(!ValidSeen42(key,name) || SeenGenerals42.Count>=GeneralStorage42.MaxCount)return;
            SeenGenerals42[key]=name;
        }
    }

    internal static class GeneralStorage42
    {
        private const string Prefix="yg_muster_generals_420_";
        internal const int MaxCount=32768;
        private const int MaxParts=8192;
        internal static void Save(IDataStore data,Book book)
        {
            int count=0;
            if(book.SeenGenerals42.Count==0)return;
            string raw;
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream,Encoding.UTF8))
            {
                w.Write(1);w.Write(book.Seed);w.Write(book.SeenGenerals42.Count);
                foreach(var pair in book.SeenGenerals42.OrderBy(x=>x.Key,StringComparer.Ordinal))
                {w.Write(pair.Key);w.Write(pair.Value);}
                w.Write("EndGenerals420");w.Flush();
                raw=Convert.ToBase64String(stream.ToArray());
            }
            count=(raw.Length+Storage.Size-1)/Storage.Size;
            if(count>MaxParts || !data.SyncData(Prefix+"count",ref count))throw new InvalidDataException("General count");
            for(int i=0;i<count;i++)
            {
                string chunk=raw.Substring(i*Storage.Size,Math.Min(Storage.Size,raw.Length-i*Storage.Size));
                if(!data.SyncData(Prefix+i,ref chunk))throw new InvalidDataException("General chunk");
            }
        }
        internal static void Load(IDataStore data,Book book)
        {
            int count=0;
            if(!data.SyncData(Prefix+"count",ref count) || count==0)return;
            if(count<0 || count>MaxParts)throw new InvalidDataException("General count");
            var text=new StringBuilder();
            for(int i=0;i<count;i++)
            {
                string chunk=null;
                if(!data.SyncData(Prefix+i,ref chunk) || String.IsNullOrEmpty(chunk) || chunk.Length>Storage.Size)
                    throw new InvalidDataException("General chunk");
                text.Append(chunk);
            }
            // Reject mismatches atomically. The core roster and all other
            // optional ledgers remain readable even if this section is damaged.
            var clean=new Dictionary<string,string>(StringComparer.Ordinal);
            using(var stream=new MemoryStream(Convert.FromBase64String(text.ToString())))
            using(var r=new BinaryReader(stream,new UTF8Encoding(false,true)))
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=book.Seed)throw new InvalidDataException("General header");
                int n=r.ReadInt32();
                if(n<0 || n>MaxCount)throw new InvalidDataException("General rows");
                for(int j=0;j<n;j++)
                {
                    var id=r.ReadString();var name=r.ReadString();
                    if(!Book.ValidSeen42(id,name) || clean.ContainsKey(id))throw new InvalidDataException("General identity");
                    clean.Add(id,name);
                }
                if(r.ReadString()!="EndGenerals420" || stream.Position!=stream.Length)
                    throw new InvalidDataException("General tail");
            }
            book.SeenGenerals42.Clear();
            foreach(var pair in clean)book.SeenGenerals42.Add(pair.Key,pair.Value);
        }
    }

    public sealed partial class MusterBehavior
    {
        // Called by the existing joined-party event and by the settled roster
        // snapshot. Do not rely on the event alone: transfers can be cancelled.
        private void RememberMain42(Hero h,MobileParty party)
        {
            if(!live || failed || commissioning || h==null || party==null)return;
            try
            {
                if(Campaign.Current==null || party!=MobileParty.MainParty || h.PartyBelongedTo!=party ||
                    !h.IsAlive || h.IsDisabled || h.IsPrisoner || h.CharacterObject==null)return;
                string key=HeroBinding.Key(h);
                if(key==null || book.SeenGenerals42.ContainsKey(key))return;
                if(party.MemberRoster!=null && party.MemberRoster.GetTroopCount(h.CharacterObject)>0)
                    book.RememberGeneral42(key,Intake.Text(h.Name));
            }
            catch(Exception e){Debug.Print("[YiGuMuster] Main-party hero: "+e.Message);}
        }
        private void LoadGenerals42(IDataStore data)
        {
            try{GeneralStorage42.Load(data,book);}
            catch(Exception e){Debug.Print("[YiGuMuster] Former generals load: "+e.Message);}
        }
        private void SaveGenerals42(IDataStore data)
        {
            try{GeneralStorage42.Save(data,book);}
            catch(Exception e)
            {
                Debug.Print("[YiGuMuster] Former generals save: "+e.Message);
                Message("旧部名录未能完整保存，请保留原有存档。",Colors.Yellow);
            }
        }
    }
}
