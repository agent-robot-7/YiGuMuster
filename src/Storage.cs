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
                    writer.Write("YG-Muster-3");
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
                        writer.Write(p.Post); writer.Write(p.PostName); writer.Write(p.PostOwner);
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
                    }
                    writer.Write("EndRoll");
                }
                string encoded=Convert.ToBase64String(buffer.ToArray());
                var parts=new List<string>();
                for(int i=0;i<encoded.Length;i+=Size)
                    parts.Add(encoded.Substring(i,Math.Min(Size,encoded.Length-i)));
                return parts.ToArray();
            }
        }
        internal static Book Unpack(string[] parts)
        {
            using(var buffer=new MemoryStream(Convert.FromBase64String(String.Concat(parts))))
            using(var gzip=new GZipStream(buffer,CompressionMode.Decompress))
            using(var reader=new BinaryReader(gzip,Encoding.UTF8))
            {
                string format=reader.ReadString();
                bool v3=format=="YG-Muster-3";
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
                    if(v3||format=="YG-Muster-2")
                    {
                        p.Post=reader.ReadString(); p.PostName=reader.ReadString(); p.PostOwner=reader.ReadString();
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
                    book.Register(p);
                }
                if(reader.ReadString()!="EndRoll") throw new InvalidDataException("Incomplete");
                return book;
            }
        }
    }
}
