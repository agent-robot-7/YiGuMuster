using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace YiGuMuster
{
    // Domain 4 + 5 uses the same generation, checksum and mirror policy as the
    // inventory and command ledger. All references below are IDs or indices.
    internal sealed partial class Book
    {
        private void WriteSchool50(BinaryWriter w)
        {
            bool rewarded=Reports.Any(x=>x.Rows.Any(y=>y.Prizes52!=null && y.Prizes52.Count!=0));
            w.Write(rewarded?6:5);w.Write(Settled50);w.Write(Corps.Count);
            w.Write(Skills50);w.Write(Presence50);w.Write(Morale50);w.Write(Uniform50);w.Write(Signal50);
            foreach(var p in All)
            {
                var t=p.Training50;
                if(p.Merit51==null && !t.Gain.Any(x=>x>0) && !t.Credit.Any(x=>x>0))continue;
                w.Write(p.No);
                for(int i=0;i<8;i++){w.Write(t.Gain[i]);w.Write(t.Credit[i]);}
                w.Write(p.Merit51!=null);
                if(p.Merit51!=null)foreach(int n in p.Merit51)w.Write((ushort)n);
            }
            w.Write(0);
            w.Write(Leaders50.Count);
            foreach(var l in Leaders50.Values.OrderBy(x=>x.Id,StringComparer.Ordinal))
            {
                w.Write(l.Id);w.Write(l.Name);w.Write(l.No);w.Write(l.Spec);
                foreach(int n in new[]{l.Led,l.Won,l.Steady,l.Streak,l.First,l.Siege,l.Defense,l.Riders,l.Archers,
                    l.Hard,l.Retreat,l.Points,l.Struck,l.Death,l.LastCamp,l.LastPost})w.Write(n);
                w.Write(l.Men);w.Write(l.Lost);w.Write(l.Kills);w.Write(l.EarlierLoss);w.Write(l.PersonalKills);
                w.Write(l.LastKills);w.Write(l.PosthumousRank);w.Write(l.PosthumousHonor);
                w.Write(l.Field51);w.Write(l.Command51);w.Write(l.Case51);
                w.Write(l.Heir51);w.Write(l.HeirCamp51);w.Write(l.HeirPost51);w.Write(l.HeirDate51);
                w.Write(l.Patron51);w.Write(l.PatronDate51);
                w.Write(l.KillerId);w.Write(l.Killer);w.Write(l.Followers.Count);
                foreach(var b in l.Followers.Values.OrderBy(x=>x.No))
                {
                    w.Write(b.No);w.Write(b.Shared);w.Write(b.Direct);w.Write(b.First);w.Write(b.Last);
                    w.Write(b.Avenged);
                    foreach(int n in b.Taught)w.Write(n);
                }
            }
            w.Write(Posts50.Count);
            foreach(var x in Posts50)
            {
                w.Write(x.Camp);w.Write(x.Post);w.Write(x.Since);w.Write(x.Id);
                w.Write(x.Name);w.Write(x.Date);w.Write(x.Former);
            }
            foreach(var u in Corps)
            {
                var b=Colours50(u);
                foreach(int n in new[]{b.Battles,b.Victories,b.Streak,b.Sacked,b.Defended,b.Heroes,b.Rebuild})w.Write(n);
                w.Write(b.Kills);w.Write(b.Chosen);w.Write(b.Cloak);w.Write(b.CloakName);
                w.Write(b.Honors.Count);
                foreach(var c in b.Honors)
                {w.Write(c.Title);w.Write(c.Date);w.Write(c.Reason);w.Write(c.Battle);w.Write(c.Custom);}
            }
            for(int i=0;i<Reports.Count;i++)
            {
                var report=Reports[i];
                if(report.Commanders50.Count==0 && report.Standards50.Count==0)continue;
                w.Write(i);w.Write(report.Commanders50.Count);
                foreach(var row in report.Commanders50)
                {
                    w.Write(row.Id);w.Write(row.Camp);w.Write(row.Post);w.Write(row.Men);w.Write(row.Loss);
                    w.Write(row.Points);w.Write(row.Best);w.Write(row.Kills);w.Write(row.Dead);
                    w.Write(row.Progress51);
                    w.Write(row.Served51!=null);
                    if(row.Served51!=null)
                    {
                        if(row.Served51.Length!=row.Men)throw new InvalidDataException("Service count");
                        int previous=0;
                        foreach(int number in row.Served51)
                        {
                            uint delta=checked((uint)(number-previous));previous=number;
                            while(delta>=128){w.Write((byte)((delta&127)|128));delta>>=7;}
                            w.Write((byte)delta);
                        }
                    }
                }
                w.Write(report.Standards50.Count);
                foreach(var name in report.Standards50)w.Write(name);
            }
            w.Write(-1);
            if(rewarded)WritePrizes52(w);
            w.Write(5050);
        }
        private static int Num50(BinaryReader r,int max=Int32.MaxValue,int min=0)
        {
            int v=r.ReadInt32();
            if(v<min || v>max)throw new InvalidDataException("Out of range in officer records");
            return v;
        }
        private static long Long50(BinaryReader r,long max=Int64.MaxValue)
        {
            long v=r.ReadInt64();
            if(v<0 || v>max)throw new InvalidDataException("Negative or inconsistent command tally");
            return v;
        }
        private static string Text50(BinaryReader r,int limit=1024)
        {
            var s=r.ReadString();
            if(s.Length>limit)throw new InvalidDataException("Long roster field");
            return s;
        }
        private void ReadSchool50(BinaryReader r)
        {
            int format=Num50(r,6,1);
            Settled50=Num50(r,Reports.Count);
            if(Settled50!=settledHall40 || r.ReadInt32()!=Corps.Count)
                throw new InvalidDataException("Desynchronised command archive");
            Skills50=r.ReadBoolean();Presence50=r.ReadBoolean();Morale50=r.ReadBoolean();
            Uniform50=r.ReadBoolean();Signal50=Text50(r,64);
            int last=0,no;
            while((no=Num50(r,All.Count))!=0)
            {
                if(no<=last)throw new InvalidDataException("Duplicate training account");
                last=no;var t=All[no-1].Training50;
                for(int i=0;i<8;i++)
                {
                    t.Gain[i]=Num50(r,Drill50.Limit);
                    t.Credit[i]=Num50(r,t.Gain[i]==Drill50.Limit?0:Drill50.Need(t.Gain[i])-1);
                }
                if(format>=5 && r.ReadBoolean())
                {
                    var award=All[no-1].Merit51=new int[18];
                    for(int i=0;i<18;i++)
                    {
                        award[i]=r.ReadUInt16();
                        if(award[i]>300 || (award[i]>0 && i>=8 && !Career51.Field.Contains(i) && !Career51.Command.Contains(i)))
                            throw new InvalidDataException("Officer career skill");
                    }
                }
            }
            int officers=Num50(r,All.Count+250000);
            for(int i=0;i<officers;i++)
            {
                var l=new Leader50{Id=Text50(r),Name=Text50(r),No=Num50(r,All.Count),Spec=Num50(r,7,-1)};
                if(l.No>0?l.Id!="s"+l.No:l.Id.Length<2 || !l.Id.StartsWith("h",StringComparison.Ordinal))
                    throw new InvalidDataException("Unknown leader");
                l.Led=Num50(r,Reports.Count);l.Won=Num50(r,l.Led);l.Steady=Num50(r,l.Led);
                l.Streak=Num50(r,l.Steady);l.First=Num50(r,l.Led);
                l.Siege=Num50(r,l.Led);l.Defense=Num50(r,l.Led);l.Riders=Num50(r,l.Led);l.Archers=Num50(r,l.Led);
                l.Hard=Num50(r,l.Led);l.Retreat=Num50(r,l.Led);l.Points=Num50(r);l.Struck=Num50(r);
                l.Death=Num50(r,Reports.Count-1,-1);l.LastCamp=Num50(r,Corps.Count-1,-1);
                l.LastPost=Num50(r,Int32.MaxValue,-2);
                if(l.Death>=0 && (l.LastCamp<0 || (l.No==0 && (format<4 || l.LastPost>=0))))throw new InvalidDataException("Invalid officer loss");
                l.Men=Long50(r);l.Lost=Long50(r,l.Men);l.Kills=Long50(r);
                if(format>=2)l.EarlierLoss=Long50(r,Int64.MaxValue-l.Lost);
                if(format>=3)l.PersonalKills=Long50(r);
                if(format>=4)
                {
                    l.LastKills=Num50(r);l.PosthumousRank=r.ReadBoolean();l.PosthumousHonor=r.ReadBoolean();
                    if((l.PosthumousRank || l.PosthumousHonor) && (l.No!=0 || l.Death<0))
                        throw new InvalidDataException("Invalid general memorial");
                }
                if(format>=5)
                {
                    l.Field51=Num50(r,2,-1);l.Command51=Num50(r,2,-1);l.Case51=Num50(r,Reports.Count-1,-1);
                    l.Heir51=Num50(r,All.Count);l.HeirCamp51=Num50(r,Corps.Count-1,-1);
                    l.HeirPost51=Num50(r,Int32.MaxValue,-1);l.HeirDate51=Text50(r);
                    l.Patron51=Text50(r);l.PatronDate51=Text50(r);
                    if(l.Heir51>0 && (l.Heir51==l.No || l.HeirCamp51<0 || l.HeirPost51%4!=3))
                        throw new InvalidDataException("Officer successor");
                }
                l.KillerId=Text50(r);l.Killer=Text50(r);
                int size=Num50(r,All.Count);
                for(int j=0;j<size;j++)
                {
                    var b=new Attachment50{No=Num50(r,All.Count,1),Shared=Num50(r,l.Led)};
                    b.Direct=Num50(r,b.Shared);b.First=Num50(r,Reports.Count);b.Last=Num50(r,Reports.Count,b.First);
                    b.Avenged=r.ReadBoolean();
                    if(b.No==l.No)throw new InvalidDataException("Own commander");
                    for(int k=0;k<8;k++)b.Taught[k]=Num50(r,All[b.No-1].Training50.Gain[k]);
                    l.Followers.Add(b.No,b);
                }
                Leaders50.Add(l.Id,l);
            }
            foreach(var l in Leaders50.Values)
                if(l.Patron51!="" && (l.Id==l.Patron51 || !Leaders50.ContainsKey(l.Patron51)))
                    throw new InvalidDataException("Unknown patron");
            int positions=Num50(r,4000000);
            for(int i=0;i<positions;i++)
            {
                var x=new Succession50{Camp=Num50(r,Corps.Count-1),Post=Num50(r,Int32.MaxValue,-2),Since=Num50(r,Reports.Count),
                    Id=Text50(r),Name=Text50(r),Date=Text50(r),Former=Text50(r)};
                if(!Leaders50.ContainsKey(x.Id) || (x.Former!="" && !Leaders50.ContainsKey(x.Former)))
                    throw new InvalidDataException("Unrecorded officer");
                Posts50.Add(x);
            }
            foreach(var u in Corps)
            {
                var b=Colours50(u);
                b.Battles=Num50(r,Reports.Count);b.Victories=Num50(r,b.Battles);b.Streak=Num50(r,b.Victories);
                b.Sacked=Num50(r,b.Victories);b.Defended=Num50(r,b.Victories);
                b.Heroes=Num50(r);b.Rebuild=Num50(r,All.Count);b.Kills=Long50(r);
                b.Chosen=Text50(r,8);b.Cloak=Text50(r);b.CloakName=Text50(r);
                int size=Num50(r,BannersList50.Length+64);
                for(int j=0;j<size;j++)
                {
                    var c=new Citation50{Title=Text50(r,8),Date=Text50(r),Reason=Text50(r),
                        Battle=Num50(r,Reports.Count-1,-1),Custom=r.ReadBoolean()};
                    if(String.IsNullOrWhiteSpace(c.Title) || b.Honors.Any(x=>x.Title==c.Title) ||
                        (!c.Custom && !BannersList50.Contains(c.Title)))throw new InvalidDataException("Invalid company honour");
                    b.Honors.Add(c);
                }
                if(b.Chosen!="" && !b.Honors.Any(x=>x.Title==b.Chosen))throw new InvalidDataException("Unknown colours");
            }
            last=-1;
            int battle;
            while((battle=Num50(r,Reports.Count-1,-1))!=-1)
            {
                if(battle<=last)throw new InvalidDataException("Duplicate command report");
                last=battle;
                var report=Reports[battle];
                int n=Num50(r,All.Count+Corps.Count*2);
                for(int i=0;i<n;i++)
                {
                    var row=new After50{Id=Text50(r),Camp=Num50(r,Corps.Count-1),Post=Num50(r,Int32.MaxValue,-2),Men=Num50(r,All.Count)};
                    row.Loss=Num50(r,row.Men);row.Points=Num50(r,row.Men);row.Best=Num50(r,All.Count);
                    row.Kills=Long50(r);row.Dead=r.ReadBoolean();
                    if(!Leaders50.ContainsKey(row.Id))throw new InvalidDataException("No such leader");
                    if(format>=5)
                    {
                        row.Progress51=Text50(r,96);
                        if(r.ReadBoolean())
                        {
                            if(row.Men>report.Rows.Count)throw new InvalidDataException("Muster exceeds army");
                            var men=row.Served51=new int[row.Men];int previous=0;
                            for(int j=0;j<men.Length;j++)
                            {
                                long delta=0;int shift=0;byte b;
                                do{
                                    if(shift>28)throw new InvalidDataException("Long number");
                                    b=r.ReadByte();delta|=(long)(b&127)<<shift;shift+=7;
                                }while((b&128)!=0);
                                if(delta<1 || previous+delta>All.Count)throw new InvalidDataException("Service number");
                                previous+=(int)delta;men[j]=previous;
                            }
                        }
                    }
                    report.Commanders50.Add(row);
                }
                int flags=Num50(r,Corps.Count*BannersList50.Length);
                for(int j=0;j<flags;j++)report.Standards50.Add(Text50(r));
            }
            if(format>=6)ReadPrizes52(r);
            if(r.ReadInt32()!=5050)throw new InvalidDataException("Truncated command records");
        }
    }
}
