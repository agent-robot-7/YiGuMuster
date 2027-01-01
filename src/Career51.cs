using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;

namespace YiGuMuster
{
    internal static class Career51
    {
        internal static readonly int[] Field={16,9,17},Command={10,15,13};
        internal static readonly string[] Skills={"单手","双手","长杆","弓术","弩术","投掷","骑术","跑动","锻造",
            "侦察","战术","流氓习气","魅力","统御","交易","管理","医术","工程"};
        internal static readonly string[] Charges={"伤兵簿","敌情簿","城战簿","战例与阵法","整补军籍","举荐继任"};
        internal static string Label(int index){return index>=0 && index<18?Skills[index]:"待定";}
        internal static int Index(SkillObject skill)
        {
            if(skill==null)return -1;
            int i=Drill50.Index(skill);
            if(i>=0)return i;
            foreach(int slot in Field.Concat(Command))if(skill==Skill(slot))return slot;
            return -1;
        }
        internal static SkillObject Skill(int i)
        {
            switch(i)
            {
                case 9:return DefaultSkills.Scouting;
                case 10:return DefaultSkills.Tactics;
                case 13:return DefaultSkills.Leadership;
                case 15:return DefaultSkills.Steward;
                case 16:return DefaultSkills.Medicine;
                case 17:return DefaultSkills.Engineering;
                default:return Drill50.Skill(i);
            }
        }
        internal static int CombatGain(long size){return size<=0?1:(int)Math.Min(300,1+(size-1)/1000);}
        // An order is committed as one unit. Raw 0..7 are legacy single choices.
        internal const int FileOnly=8;
        internal static int Pack(int primary,int field,int command)
        {return 16+primary+8*(field+1)+32*(command+1);}
        internal static int Primary(int code){return code<16?code:(code-16)%8;}
        internal static int Secondary(int code){return code<16?-1:((code-16)/8)%4-1;}
        internal static int Third(int code){return code<16?-1:(code-16)/32-1;}
        internal static void Assign(Leader50 l,int level,int code,bool fill=false)
        {
            if(level<1 || code<0 || code==FileOnly)return;
            if(!fill || l.Spec<0)l.Spec=Primary(code);
            if(level>=2 && Secondary(code)>=0 && (!fill || l.Field51<0))l.Field51=Secondary(code);
            if(level>=3 && Third(code)>=0 && (!fill || l.Command51<0))l.Command51=Third(code);
        }
    }
    internal sealed partial class Person
    {
        internal int[] Merit51;
        internal int Earned51(int i){return Merit51==null || i<0 || i>=18?0:Merit51[i];}
        internal int Additional51(int i,int basis)
        {
            if(i<0 || i>=18 || Exit==Commission.Granted)return 0;
            int learned=i<8?Training50.Gain[i]:0;
            return learned+Math.Min(Earned51(i),Math.Max(0,300-Math.Max(0,basis)-learned));
        }
    }
    internal sealed partial class Book
    {
        internal int Rank51(CorpsUnit camp,int post,Leader50 l)
        {
            if(post>=0)return Level50(post);
            if(post==-2 && l!=null && l.No>0 && IsDeputy51(All[l.No-1]))return 3;
            return 1;
        }
        internal int Highest51(Leader50 l)
        {
            if(l==null || l.Death>=0)return -1;
            int rank=-1;
            foreach(var u in Corps)foreach(int key in Appointments50(u))
                if(At50(u,key)==l)rank=Math.Max(rank,Rank51(u,key,l));
            return rank;
        }
        internal IEnumerable<int> Served51(Leader50 l,int index)
        {
            if(l==null || index<0 || index>=Reports.Count)return Enumerable.Empty<int>();
            var row=Reports[index].Commanders50.FirstOrDefault(x=>x.Id==l.Id);
            return row==null || row.Served51==null?Enumerable.Empty<int>():row.Served51;
        }
        private int Study51(Person p,int skill,int amount)
        {
            if(skill<0 || skill>=18 || amount<=0)return 0;
            int basis=Basis50(p,skill);
            if(basis<0)return 0;
            int earned=Math.Min(amount,Math.Max(0,300-basis-p.Additional51(skill,basis)));
            if(earned==0)return 0;
            if(p.Merit51==null)p.Merit51=new int[18];
            p.Merit51[skill]+=earned;
            return earned;
        }
        private void Advance51(Detail50 g,WarReport r,After50 a)
        {
            var l=g.Leader;
            if(a.Dead || l.No<=0 || g.Captain==null || g.Level==0 || g.Acting51)return;
            var p=All[l.No-1];
            if(p.Exit==Commission.Granted || g.Key<0 && !IsDeputy51(p))return;
            int level=g.Key<0?3:g.Level;
            int[] skills={l.Spec,level>=2 && l.Field51>=0?Career51.Field[l.Field51]:-1,
                level>=3 && l.Command51>=0?Career51.Command[l.Command51]:-1};
            var gains=new List<string>();
            for(int i=0;i<3;i++)
            {
                int k=skills[i];
                int n=Study51(p,k,i==0?Career51.CombatGain(r.Strength43):3);
                if(n>0)gains.Add(Career51.Label(k)+" +"+n);
            }
            a.Progress51=String.Join("  ",gains);
        }
        internal void Attach51(Leader50 senior,Person pupil,string date,string office)
        {
            var newer=Officer50(pupil,true);
            if(senior==null || newer==null || newer==senior)return;
            if(newer.Patron51=="" && !WouldCycle51(senior,newer))
            {
                newer.Patron51=senior.Id;
                newer.PatronDate51=date;
            }
            pupil.Note(date,"举荐 · 经"+OfficerName50(senior)+"举荐，出任"+office);
            if(senior.No>0)All[senior.No-1].Note(date,"举荐 · "+pupil.Name+"出任"+office);
        }
        private bool WouldCycle51(Leader50 senior,Leader50 pupil)
        {
            var visited=new HashSet<string>();
            while(senior!=null)
            {
                if(senior==pupil || !visited.Add(senior.Id))return true;
                if(!Leaders50.TryGetValue(senior.Patron51,out senior))break;
            }
            return false;
        }
    }
}
