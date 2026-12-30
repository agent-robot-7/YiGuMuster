using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace YiGuMuster
{
    // Compact versioned data. Store only built-in strings/integers in a campaign.
    internal static class Storage
    {
        internal const int Size = 15000;
        internal static string[] Pack(Book book)
        {
            using(var buffer=new MemoryStream())
            {
                using(var gzip=new GZipStream(buffer,CompressionMode.Compress,true))
                using(var writer=new BinaryWriter(gzip,Encoding.UTF8))
                {
                    writer.Write("YG-Muster-5");
                    // Identical campaign entries are shared across the whole roll.
                    var lines=new Dictionary<string,int>(StringComparer.Ordinal);
                    writer.Write(book.Seed);
                    writer.Write(book.Initialized);
                    writer.Write(book.All.Count);
                    foreach(var p in book.All)
                    {
                        writer.Write(p.No); writer.Write(p.Name); writer.Write(p.Origin); writer.Write(p.Bio);
                        writer.Write(p.Joined); writer.Write(p.JoinedDay); writer.Write(p.Source);
                        writer.Write(p.Initial); writer.Write(p.Kind); writer.Write(p.Unit); writer.Write(p.Wounded);
                        writer.Write(p.Exit); writer.Write(p.LeftDay); writer.Write(p.History.Count);
                        foreach(var h in p.History)
                        {
                            int index;
                            if(lines.TryGetValue(h,out index))writer.Write(index);
                            else {lines.Add(h,lines.Count);writer.Write(-1);writer.Write(h);}
                        }
                        p.WritePosting(writer);
                        writer.Write(p.Kills); writer.Write(p.EstimatedKills);
                        writer.Write(p.Battles);
                        if(p.Exit==Commission.Granted)
                        {
                            writer.Write(p.HeroId??"");
                            var c=p.Career;
                            writer.Write(c!=null);
                            if(c!=null)
                            {
                                writer.Write(c.Before);writer.Write(c.Auto);writer.Write(c.Level);
                                writer.Write(c.Captive);writer.Write(c.Family);writer.Write(c.Main);
                                writer.Write(c.End);writer.Write(c.Fate);
                            }
                        }
                        writer.Write(p.Favorite);writer.Write(p.Squad);writer.Write(p.Founder);
                        writer.Write(p.Memo??"");
                        writer.Write(p.Peak);writer.Write(p.CombatCount);writer.Write(p.Defenses);
                        writer.Write(p.Wounds);writer.Write(p.Streak);
                        writer.Write(CheckedTitle(p.CustomTitle??""));
                    }
                    writer.Write(book.VeteranBonus);
                    writer.Write(book.MuteReports);
                    WriteReports(writer,book);
                    writer.Write("EndRoll");
                    // v5 readers stop at EndRoll. A later save with an older
                    // version drops orders but leaves the soldiers in place.
                    book.WriteOrders(writer);
                    writer.Write((byte)2);
                    book.WriteCorps(writer);
                    book.WriteAnnals(writer);
                    writer.Write("EndArchives27");
                }
                string encoded=Convert.ToBase64String(buffer.ToArray());
                var parts=new List<string>();
                for(int i=0;i<encoded.Length;i+=Size)
                    parts.Add(encoded.Substring(i,Math.Min(Size,encoded.Length-i)));
                return parts.ToArray();
            }
        }
        private static string CheckedTitle(string title)
        {
            if(title.Length>8)throw new InvalidDataException("Custom title length");
            foreach(char c in title)
                if(Char.IsControl(c) || Char.IsSurrogate(c) || "{}<>".IndexOf(c)>=0)
                    throw new InvalidDataException("Custom title character");
            return title;
        }
        private static void ValidateElites(List<EliteKill> entries,int kills,int estimates)
        {
            if(entries.Count==0)return;
            var keys=entries.Count>1?new HashSet<Tuple<string,int>>():null;
            foreach(var entry in entries)
            {
                if(entry.Tier<EliteKill.MinimumTier || String.IsNullOrWhiteSpace(entry.Id) ||
                    String.IsNullOrWhiteSpace(entry.Name) || (keys!=null && !keys.Add(Tuple.Create(entry.Id,entry.Tier))))
                    throw new InvalidDataException("Elite victim");
                if(entry.Kills<0 || entry.Estimated<0 || (entry.Kills==0 && entry.Estimated==0)
                    || entry.Kills>kills || entry.Estimated>estimates)
                    throw new InvalidDataException("Elite count");
                kills-=entry.Kills;
                estimates-=entry.Estimated;
            }
        }
        // Unit labels repeat across battles. Keep a single string table and
        // omit the common all-zero pair of kill counters on reserve rows.
        private static void WriteReports(BinaryWriter writer,Book book)
        {
            var units=new Dictionary<string,int>(StringComparer.Ordinal);
            writer.Write(book.Reports.Count);
            foreach(var report in book.Reports)
            {
                writer.Write(report.Title??"");writer.Write(report.Date??"");
                writer.Write(report.Day);writer.Write(report.Year);writer.Write(report.Own);
                writer.Write(report.Dead);writer.Write(report.Wounded);
                writer.Write(report.EliteKnown);
                writer.Write(report.Rows.Count);
                foreach(var row in report.Rows)
                {
                    writer.Write(row.No);
                    string name=row.Unit??"";
                    int index;
                    if(units.TryGetValue(name,out index))writer.Write(index);
                    else {units.Add(name,units.Count);writer.Write(-1);writer.Write(name);}
                    bool scores=row.Kills!=0 || row.Estimated!=0;
                    writer.Write((byte)((row.Fought?1:0)|(row.Dead?2:0)|(row.Wounded?4:0)|
                        (row.First?8:0)|(row.Recommended?16:0)|(row.Away?32:0)|
                        (row.Inferred?64:0)|(scores?128:0)));
                    if(row.Elites.Count!=0)
                    {
                        if(!report.EliteKnown)throw new InvalidDataException("Elite data in legacy report");
                        ValidateElites(row.Elites,row.Kills,row.Estimated);
                    }
                    if(!scores)continue;
                    writer.Write(row.Kills);writer.Write(row.Estimated);
                    if(!report.EliteKnown)continue;
                    writer.Write(row.Elites.Count);
                    foreach(var entry in row.Elites)
                    {
                        writer.Write(entry.Id);writer.Write(entry.Name);writer.Write(entry.Tier);
                        writer.Write(entry.Kills);writer.Write(entry.Estimated);
                    }
                }
            }
        }
        private static void ReadReports(BinaryReader reader,Book book,bool v5)
        {
            var units=new List<string>();
            int reports=reader.ReadInt32();
            if(reports<0 || reports>2000000)throw new InvalidDataException("Report count");
            var seen=new HashSet<int>();
            for(int i=0;i<reports;i++)
            {
                var report=new WarReport {Title=reader.ReadString(),Date=reader.ReadString(),
                    Day=reader.ReadInt32(),Year=reader.ReadInt32(),Own=reader.ReadBoolean(),
                    Dead=reader.ReadInt32(),Wounded=reader.ReadInt32()};
                // A report predating victim tracking means "unknown", even
                // after a player saves it again under the new version.
                byte known=v5?reader.ReadByte():(byte)0;
                if(known>1)throw new InvalidDataException("Elite coverage");
                report.EliteKnown=known==1;
                int rows=reader.ReadInt32();
                if(report.Dead<0 || report.Wounded<0 || rows<0 || rows>book.All.Count)
                    throw new InvalidDataException("Report size");
                seen.Clear();
                for(int j=0;j<rows;j++)
                {
                    int number=reader.ReadInt32();
                    if(number<1 || number>book.All.Count || !seen.Add(number))
                        throw new InvalidDataException("Report service number");
                    int index=reader.ReadInt32();
                    if(index==-1){index=units.Count;units.Add(reader.ReadString());}
                    if(index<0 || index>=units.Count)throw new InvalidDataException("Report troop");
                    byte flags=reader.ReadByte();
                    var row=new WarRow {No=number,Unit=units[index],Fought=(flags&1)!=0,Dead=(flags&2)!=0,
                        Wounded=(flags&4)!=0,First=(flags&8)!=0,Recommended=(flags&16)!=0,
                        Away=(flags&32)!=0,Inferred=(flags&64)!=0};
                    if((flags&128)!=0){row.Kills=reader.ReadInt32();row.Estimated=reader.ReadInt32();}
                    if(row.Kills<0 || row.Estimated<0 || (row.Dead && row.Wounded))
                        throw new InvalidDataException("Report status");
                    if(report.EliteKnown && (flags&128)!=0)
                    {
                        int count=reader.ReadInt32();
                        if(count<0 || count>(long)row.Kills+row.Estimated || count>100000)
                            throw new InvalidDataException("Elite types");
                        for(int k=0;k<count;k++)
                            row.Elites.Add(new EliteKill {Id=reader.ReadString(),Name=reader.ReadString(),
                                Tier=reader.ReadInt32(),Kills=reader.ReadInt32(),Estimated=reader.ReadInt32()});
                        ValidateElites(row.Elites,row.Kills,row.Estimated);
                        // All reports are retained, so no duplicated aggregate
                        // can drift from these immutable per-battle snapshots.
                        foreach(var entry in row.Elites)entry.Accumulate(book.All[number-1].Elites);
                    }
                    report.Rows.Add(row);
                }
                book.Reports.Add(report);
            }
            foreach(var p in book.All)ValidateElites(p.Elites,p.Kills,p.EstimatedKills);
        }
        internal static Book Unpack(string[] parts)
        {
            using(var buffer=new MemoryStream(Convert.FromBase64String(String.Concat(parts))))
            using(var gzip=new GZipStream(buffer,CompressionMode.Decompress))
            using(var reader=new BinaryReader(gzip,Encoding.UTF8))
            {
                string format=reader.ReadString();
                bool v5=format=="YG-Muster-5";
                bool v4=v5 || format=="YG-Muster-4";
                bool v3=v4 || format=="YG-Muster-3";
                if(!v3 && format!="YG-Muster-1" && format!="YG-Muster-2") throw new InvalidDataException("Format");
                var lookup=new List<string>();
                var book=new Book(reader.ReadInt32());
                book.Initialized=reader.ReadBoolean();
                int count=reader.ReadInt32();
                if(count<0 || count>2000000) throw new InvalidDataException("Size");
                for(int i=0;i<count;i++)
                {
                    var p=new Person { No=reader.ReadInt32(), Name=reader.ReadString(), Origin=reader.ReadString(),
                        Bio=reader.ReadString(), Joined=reader.ReadString(), JoinedDay=reader.ReadInt32(),
                        Source=reader.ReadString(), Initial=reader.ReadString(), Kind=reader.ReadString(), Unit=reader.ReadString(),
                        Wounded=reader.ReadBoolean(), Exit=reader.ReadString(), LeftDay=reader.ReadInt32() };
                    int lines=reader.ReadInt32();
                    if(p.No!=i+1 || lines<0 || lines>100000 || String.IsNullOrEmpty(p.Kind)) throw new InvalidDataException("Entry");
                    for(int j=0;j<lines;j++)
                    {
                        if(!v3){p.History.Add(reader.ReadString());continue;}
                        int index=reader.ReadInt32();
                        if(index==-1) {index=lookup.Count;lookup.Add(reader.ReadString());}
                        if(index<0 || index>=lookup.Count)throw new InvalidDataException("History index");
                        p.History.Add(lookup[index]);
                    }
                    IncidentStory.UpdateOrigin(p);
                    if(v3||format=="YG-Muster-2")
                    {
                        p.Post=reader.ReadString(); p.PostName=reader.ReadString(); p.PostOwner=reader.ReadString();
                        p.ReadPosting();
                        p.Kills=reader.ReadInt32(); p.EstimatedKills=reader.ReadInt32();
                        if(p.Kills<0 || p.EstimatedKills<0 || (p.Post.Length!=0 && p.Exit.Length!=0))
                            throw new InvalidDataException("Invalid soldier record");
                    }
                    if(v3)
                    {
                        p.Battles=reader.ReadInt32();
                        if(p.Battles<0)throw new InvalidDataException("Battle count");
                        if(p.Exit==Commission.Granted)
                        {
                            p.HeroId=reader.ReadString();
                            if(reader.ReadBoolean())
                            {
                                var c=new Career {Before=reader.ReadInt32(),Auto=reader.ReadInt32(),Level=reader.ReadInt32(),
                                    Captive=reader.ReadBoolean(),Family=reader.ReadBoolean(),Main=reader.ReadBoolean(),
                                    End=reader.ReadInt32(),Fate=reader.ReadString()};
                                if(c.Auto<0||c.Before<0||c.Before>p.Kills||c.Auto>p.Kills-c.Before||c.End< -1)
                                    throw new InvalidDataException("Companion record");
                                p.Career=c;
                            }
                        }
                    }
                    if(v4)
                    {
                        p.Favorite=reader.ReadBoolean();p.Squad=reader.ReadBoolean();p.Founder=reader.ReadBoolean();
                        p.Memo=reader.ReadString();
                        p.Peak=reader.ReadInt32();p.CombatCount=reader.ReadInt32();p.Defenses=reader.ReadInt32();
                        p.Wounds=reader.ReadInt32();p.Streak=reader.ReadInt32();
                        if(p.Peak<0||p.CombatCount<0||p.Defenses<0||p.Wounds<0||p.Streak<0)
                            throw new InvalidDataException("Honor counters");
                    }
                    if(v5)p.CustomTitle=CheckedTitle(reader.ReadString());
                    book.Register(p);
                }
                if(v4)
                {
                    book.VeteranBonus=reader.ReadBoolean();
                    book.MuteReports=reader.ReadBoolean();
                    ReadReports(reader,book,v5);
                    KillText.RestoreRecords(book);
                }
                if(reader.ReadString()!="EndRoll") throw new InvalidDataException("Incomplete");
                if(v5)
                {
                    book.ReadOrders(reader);
                    // v2.6.0-4 end immediately after EndRoll or their recall block.
                    int extension=reader.BaseStream.ReadByte();
                    if(extension>=0)
                    {
                        if(extension!=2)throw new InvalidDataException("Unknown archive block");
                        book.ReadCorps(reader);
                        book.ReadAnnals(reader);
                        if(reader.ReadString()!="EndArchives27" || reader.BaseStream.ReadByte()!=-1)
                            throw new InvalidDataException("Incomplete or unrecognized archive");
                    }
                }
                return book;
            }
        }
    }
}
