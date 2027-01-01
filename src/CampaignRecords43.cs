using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.IO.Compression;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using Debug=TaleWorlds.Library.Debug;

namespace YiGuMuster
{
    // Original report titles also key the casualty ledger and other optional blocks.
    // Treat names and rank decisions as annotations. Never rewrite a snapshot.
    internal sealed partial class WarReport
    {
        internal int Decision43=-1;
        internal string Name43="";
        internal float East43,North43;
        internal bool Located43 {get{return ValidLocation43(East43,North43);}}
        internal static bool ValidLocation43(float x,float y){return x>0 && y>0 && x<100000 && y<100000;}
        internal long Strength43 {get{return Field==null || Field.Ours<0 || Field.Enemy<0?-1:(long)Field.Ours+Field.Enemy;}}
        internal const int MajorTotal43=2000,MajorEnemy43=750;
        internal int Rank43
        {
            get
            {
                if(Decision43>=0)return Decision43;
                // Unknown counts produce Strength43 == -1, even when only one side is missing.
                return Strength43>MajorTotal43 && Field.Enemy>MajorEnemy43?1:0;
            }
        }
        internal string Grade43 {get{return Rank43==2?"关键战役":Rank43==1?"重大战役":"普通战役";}}
        internal bool Pending43 {get{return Rank43>0 && Decision43<0 && Name43.Length==0;}}
        internal string BattleName43 {get{return Name43.Length!=0?Name43:Rank43>0?Proposed43:"";}}
        internal string Proposed43
        {
            get
            {
                var heading=new ReportHeading(this);
                string place=Place43(heading.Site);
                if(place.Length==0)place=heading.Foe.Length>0?"讨"+heading.Foe:"无名";
                return RosterVM.Clip(place,10)+"之战";
            }
        }
        internal static string Place43(string site)
        {
            string place=(site??"").Trim();
            if(place.EndsWith("附近",StringComparison.Ordinal))place=place.Substring(0,place.Length-2);
            int at=place.LastIndexOf('-');
            return at>=0 && at<place.Length-1?place.Substring(at+1):place;
        }
        internal void Capture43(MapEvent battle)
        {
            if(battle==null)return;
            try
            {
                var at=battle.Position.ToVec2();
                if(ValidLocation43(at.X,at.Y)){East43=at.X;North43=at.Y;}
            }
            catch(Exception ex){Debug.Print("[YiGuMuster] Map position: "+ex.Message);}
        }
        internal static bool GoodName43(string s)
        {
            return s!=null && s.Length<=12 && s==s.Trim() &&
                !s.Any(c=>Char.IsControl(c)||Char.IsSurrogate(c)||"<>{}\u2028\u2029".Contains(c));
        }
    }

    internal static class CampaignStorage43
    {
        const string Key="yg_muster_campaign_430_";
        private static bool Annotated(WarReport r){return r.Located43 || r.Decision43>=0 || r.Name43.Length>0;}
        internal static string[] Pack(Book book)
        {
            if(!book.Reports.Exists(Annotated))return new string[0];
            using(var buf=new MemoryStream())
            {
                using(var zip=new GZipStream(buf,CompressionMode.Compress,true))
                using(var w=new BinaryWriter(zip,Encoding.UTF8))
                {
                    w.Write(1);w.Write(book.Seed);w.Write(book.Reports.Count);
                    for(int i=0;i<book.Reports.Count;i++)
                    {
                        var r=book.Reports[i];
                        if(!Annotated(r))continue;
                        w.Write(i);w.Write(r.Day);w.Write(r.Own);w.Write(r.Title);w.Write(r.Rows.Count);
                        w.Write(r.Decision43);w.Write(r.Name43);w.Write(r.East43);w.Write(r.North43);
                    }
                    w.Write(-1);w.Write("EndCampaign430");
                }
                string raw=Convert.ToBase64String(buf.ToArray());
                var chunks=new List<string>();
                for(int k=0;k<raw.Length;k+=Storage.Size)chunks.Add(raw.Substring(k,Math.Min(Storage.Size,raw.Length-k)));
                return chunks.ToArray();
            }
        }
        internal static void Restore(Book book,string[] chunks)
        {
            if(chunks.Length==0)return;
            var changes=new Dictionary<WarReport,WarReport>();
            using(var buf=new MemoryStream(Convert.FromBase64String(String.Concat(chunks))))
            using(var zip=new GZipStream(buf,CompressionMode.Decompress))
            using(var reader=new BinaryReader(zip,new UTF8Encoding(false,true)))
            {
                if(reader.ReadInt32()!=1 || reader.ReadInt32()!=book.Seed || reader.ReadInt32()!=book.Reports.Count)
                    throw new InvalidDataException("Campaign header");
                int prior=-1;
                for(int i=reader.ReadInt32();i!=-1;i=reader.ReadInt32())
                {
                    if(i<=prior || i>=book.Reports.Count)throw new InvalidDataException("Campaign order");
                    prior=i;
                    var r=book.Reports[i];
                    if(reader.ReadInt32()!=r.Day || reader.ReadBoolean()!=r.Own || reader.ReadString()!=r.Title ||
                        reader.ReadInt32()!=r.Rows.Count)throw new InvalidDataException("Campaign identity");
                    var a=new WarReport{Decision43=reader.ReadInt32(),Name43=reader.ReadString(),
                        East43=reader.ReadSingle(),North43=reader.ReadSingle()};
                    if(a.Decision43< -1 || a.Decision43>2 || !WarReport.GoodName43(a.Name43) ||
                        (!a.Located43 && (a.East43!=0 || a.North43!=0)))throw new InvalidDataException("Campaign data");
                    changes.Add(r,a);
                }
                if(reader.ReadString()!="EndCampaign430" || zip.ReadByte()!=-1)throw new InvalidDataException("Campaign tail");
            }
            foreach(var pair in changes)
            {
                var r=pair.Key;var a=pair.Value;
                r.Decision43=a.Decision43;r.Name43=a.Name43;r.East43=a.East43;r.North43=a.North43;
            }
        }
        internal static void Load(IDataStore store,Book book)
        {
            int n=0;
            if(!store.SyncData(Key+"count",ref n) || n==0)return;
            if(n<0 || n>65536)throw new InvalidDataException("Campaign chunks");
            var chunks=new string[n];
            for(int i=0;i<n;i++)
                if(!store.SyncData(Key+i,ref chunks[i]) || String.IsNullOrEmpty(chunks[i]) || chunks[i].Length>Storage.Size)
                    throw new InvalidDataException("Campaign chunk");
            Restore(book,chunks);
        }
        internal static void Save(IDataStore store,Book book)
        {
            var chunks=Pack(book);int n=chunks.Length;
            if(n==0)return;
            if(n>65536 || !store.SyncData(Key+"count",ref n))throw new InvalidDataException("Campaign count");
            for(int i=0;i<n;i++)if(!store.SyncData(Key+i,ref chunks[i]))throw new InvalidDataException("Campaign chunk");
        }
    }
}
