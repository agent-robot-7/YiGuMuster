using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Hero BindingHero(string id,int token,string text,Hero.CharacterStates state=Hero.CharacterStates.Active)
    {
        var h=(Hero)FormatterServices.GetUninitializedObject(typeof(Hero));
        h.StringId=id;
        const BindingFlags fields=BindingFlags.NonPublic|BindingFlags.Instance;
        typeof(Hero).GetField("<RandomValue>k__BackingField",fields).SetValue(h,token);
        typeof(Hero).GetField("_heroState",fields).SetValue(h,state);
        h.SetName(new TextObject("李明"),new TextObject("李明"));
        h.EncyclopediaText=text==null?null:new TextObject(text);
        return h;
    }
    private static Person BindingSoldier(int no)
    {
        return new Person {No=no,Name="李明",Origin="平原",Bio="曾是铁匠。",Kind="pike",Initial="乡勇",
            Unit="长枪兵",Joined="建安三年",Source="招募",LeftDay=30,Exit=Commission.Granted,Kills=6,EstimatedKills=2};
    }
    private static void CheckBindings()
    {
        var index=new HeroBinding();
        var book=new Book(22);
        var a=BindingSoldier(1);var b=BindingSoldier(2);var soldier=BindingSoldier(3);
        soldier.Exit="";
        book.Register(a);book.Register(b);book.Register(soldier);
        const string literal="李明，平原人，原为长枪兵。曾是铁匠。\n军籍 0001　建安三年入册。册封前实战击杀 6，估算击杀 2。";
        var hero=BindingHero("hero_42",31,literal);
        var other=BindingHero("hero_12",28,Commission.Biography(b));
        var unknown=BindingHero("hero_7",9,null);
        var failed=BindingHero("hero_19",99,literal,Hero.CharacterStates.Disabled);
        var decoy=BindingHero("hero_22",15,literal.Replace("实战击杀 6","实战击杀 60"));
        index.Rebuild(book,new[]{unknown,failed,decoy,null});
        Check(!index.Entries.Any() && a.HeroId=="" && b.HeroId=="","no guess from name, number, or rolled back hero");
        var clone=BindingHero("hero_3",71,literal);
        index.Rebuild(book,new[]{hero,clone});
        Check(index.Find(a)==null && a.HeroId=="","ambiguous v2.3 biography rejected");
        index.Rebuild(book,new[]{other,hero,unknown,failed,decoy,hero});
        Check(index.Find(a)==hero && index.Find(b)==other && index.Find(hero)==a && index.Find(other)==b &&
            index.Entries.Count()==2 && a.HeroId!="" && b.HeroId!=a.HeroId,"same-name v2.3 heroes linked by exact literal");
        index.Attach(soldier,unknown);
        index.Attach(a,unknown);
        Check(index.Find(unknown)==null && index.Find(a)==hero && soldier.HeroId=="","never steal a soldier or existing link");
        soldier.Exit=Commission.Granted;
        index.Attach(soldier,unknown);
        Check(index.Find(soldier)==unknown && index.Find(unknown)==soldier,"direct commission needs no biography guess");
        a.Kills+=10;
        var saved=Storage.Unpack(Storage.Pack(book));
        var restored=saved.All[0];
        Check(restored.HeroId==a.HeroId && restored.HeroId!="" && restored.Kills==16,"bound hero identity persisted");
        var reused=BindingHero("hero_42",32,literal);
        index.Rebuild(saved,new[]{reused,clone});
        Check(!index.Entries.Any() && index.Find(hero)==null && index.Find(a)==null &&
            restored.HeroId==a.HeroId,"no stale reference or guessing for absent hero and reused StringId");
        var dead=BindingHero("hero_42",31,"卒于建安六年。",Hero.CharacterStates.Dead);
        var renamed=BindingHero("hero_12",28,null,Hero.CharacterStates.Prisoner);
        renamed.SetName(new TextObject("新名"),new TextObject("新名"));
        index.Rebuild(saved,new[]{reused,dead,renamed,clone});
        Check(index.Find(dead)==restored && index.Find(renamed)==saved.All[1] && index.Find(reused)==null &&
            index.Find(clone)==null,"saved identity survives death, rewritten biography, rename and captivity");
        var duplicate=BindingHero("hero_42",31,literal);
        index.Rebuild(saved,new[]{duplicate,dead});
        Check(!index.Entries.Any(),"duplicate live identity rejected");
        saved.All[1].HeroId=restored.HeroId;
        index.Rebuild(saved,new[]{dead});
        Check(!index.Entries.Any(),"duplicate archive claims rejected");
    }
}
