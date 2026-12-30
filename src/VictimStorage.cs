using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using TaleWorlds.CampaignSystem;

namespace YiGuMuster
{
    // The v5 roll already owns all scores and tier 6+ victims. Only store
    // identified lower tiers and slain heroes here, never fill unknown kills.
    internal static class VictimStorage
    {
        private const string Key="yg_muster_victims_340_";
        private const int MaxTypes=100000;

        internal static void Save(IDataStore data,Book book)
        {
            var parts=Pack(book);
            int count=parts.Length;
            data.SyncData(Key+"count",ref count);
            for(int i=0;i<count;i++)data.SyncData(Key+i,ref parts[i]);
        }
        internal static void Load(IDataStore data,Book book)
        {
            int count=0;
            if(!data.SyncData(Key+"count",ref count) || count==0)return;
            if(count<0 || count>65536)throw new InvalidDataException("Victim chunks");
            var parts=new string[count];
            for(int i=0;i<count;i++)
                if(!data.SyncData(Key+i,ref parts[i]) || String.IsNullOrEmpty(parts[i]) || parts[i].Length>Storage.Size)
                    throw new InvalidDataException("Missing victim chunk");
            Restore(book,parts);
        }

        private static void Validate(WarRow row,List<EliteKill> entries)
        {
            if(row.No<1 || entries.Count>MaxTypes)throw new InvalidDataException("Victim row");
            int kills=row.Kills, estimated=row.Estimated;
            foreach(var elite in row.Elites)
            {
                if(elite.Kills<0 || elite.Estimated<0 || elite.Kills>kills || elite.Estimated>estimated)
                    throw new InvalidDataException("Elite count");
                kills-=elite.Kills;
                estimated-=elite.Estimated;
            }
            var seen=entries.Count>1?new HashSet<Tuple<string,int>>():null;
            foreach(var entry in entries)
            {
                if(entry==null || entry.Tier< -1 || entry.Tier>=EliteKill.MinimumTier ||
                    String.IsNullOrWhiteSpace(entry.Id) || String.IsNullOrWhiteSpace(entry.Name) ||
                    (seen!=null && !seen.Add(Tuple.Create(entry.Id,entry.Tier))))
                    throw new InvalidDataException("Victim type");
                if(entry.Kills<0 || entry.Estimated<0 || (entry.Kills==0 && entry.Estimated==0) ||
                    entry.Kills>kills || entry.Estimated>estimated)
                    throw new InvalidDataException("Victim count");
                kills-=entry.Kills;
                estimated-=entry.Estimated;
            }
        }

        internal static string[] Pack(Book book)
        {
            // A troop can be renamed or rebalanced between encounters.
            var types=new Dictionary<Tuple<string,string,int>,int>();
            using(var buf=new MemoryStream())
            {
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
                            var entries=row.OtherVictims;
                            if(entries==null || entries.Count==0)continue;
                            Validate(row,entries);
                            if(!started)
                            {
                                w.Write(i);w.Write(battle.Day);w.Write(battle.Own);w.Write(battle.Title??"");
                                w.Write(battle.Date??"");w.Write(battle.Rows.Count);
                                started=true;
                            }
                            w.Write(j);w.Write(row.No);w.Write(row.Unit??"");
                            w.Write(row.Kills);w.Write(row.Estimated);w.Write(entries.Count);
                            foreach(var entry in entries)
                            {
                                var key=Tuple.Create(entry.Id,entry.Name,entry.Tier);
                                int index;
                                if(types.TryGetValue(key,out index))w.Write(index);
                                else
                                {
                                    types.Add(key,types.Count);
                                    w.Write(-1);w.Write(entry.Id);w.Write(entry.Name);w.Write(entry.Tier);
                                }
                                w.Write(entry.Kills);w.Write(entry.Estimated);
                            }
                        }
                        if(started)w.Write(-1);
                    }
                    w.Write(-1);w.Write("EndVictims340");
                }
                if(types.Count==0)return new string[0];
                var text=Convert.ToBase64String(buf.ToArray());
                var parts=new List<string>();
                for(int i=0;i<text.Length;i+=Storage.Size)
                    parts.Add(text.Substring(i,Math.Min(Storage.Size,text.Length-i)));
                return parts.ToArray();
            }
        }
        internal static void Restore(Book book,string[] parts)
        {
            if(parts.Length==0)return;
            var pending=new Dictionary<WarRow,List<EliteKill>>();
            var types=new List<Tuple<string,string,int>>();
            using(var buf=new MemoryStream(Convert.FromBase64String(String.Concat(parts))))
            using(var zip=new GZipStream(buf,CompressionMode.Decompress))
            using(var r=new BinaryReader(zip,new UTF8Encoding(false,true)))
            {
                if(r.ReadInt32()!=1 || r.ReadInt32()!=book.Seed || r.ReadInt32()!=book.Reports.Count)
                    throw new InvalidDataException("Wrong victim index");
                int prior=-1;
                for(int i=r.ReadInt32();i!=-1;i=r.ReadInt32())
                {
                    if(i<=prior || i>=book.Reports.Count)throw new InvalidDataException("Victim battle");
                    prior=i;
                    var battle=book.Reports[i];
                    if(r.ReadInt32()!=battle.Day || r.ReadByte()!=(battle.Own?1:0) || r.ReadString()!=(battle.Title??"") ||
                        r.ReadString()!=(battle.Date??"") || r.ReadInt32()!=battle.Rows.Count)
                        throw new InvalidDataException("Victim battle changed");
                    int previous=-1;
                    for(int j=r.ReadInt32();j!=-1;j=r.ReadInt32())
                    {
                        if(j<=previous || j>=battle.Rows.Count)throw new InvalidDataException("Victim row");
                        previous=j;
                        var row=battle.Rows[j];
                        if(r.ReadInt32()!=row.No || r.ReadString()!=(row.Unit??"") ||
                            r.ReadInt32()!=row.Kills || r.ReadInt32()!=row.Estimated)
                            throw new InvalidDataException("Victim credit changed");
                        int n=r.ReadInt32();
                        if(n<=0 || n>MaxTypes || n>(long)row.Kills+row.Estimated)
                            throw new InvalidDataException("Victim types");
                        var entries=new List<EliteKill>(n);
                        for(int k=0;k<n;k++)
                        {
                            int index=r.ReadInt32();
                            if(index==-1)
                            {
                                index=types.Count;
                                types.Add(Tuple.Create(r.ReadString(),r.ReadString(),r.ReadInt32()));
                            }
                            if(index<0 || index>=types.Count)throw new InvalidDataException("Victim reference");
                            var type=types[index];
                            entries.Add(new EliteKill{Id=type.Item1,Name=type.Item2,Tier=type.Item3,
                                Kills=r.ReadInt32(),Estimated=r.ReadInt32()});
                        }
                        Validate(row,entries);
                        pending.Add(row,entries);
                    }
                    if(previous<0)throw new InvalidDataException("Empty victim battle");
                }
                if(pending.Count==0 || r.ReadString()!="EndVictims340" || zip.ReadByte()!=-1)
                    throw new InvalidDataException("Incomplete victim index");
            }
            foreach(var pair in pending)pair.Key.OtherVictims=pair.Value;
        }
    }
}
