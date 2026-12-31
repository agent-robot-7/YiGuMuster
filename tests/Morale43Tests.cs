using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using TaleWorlds.MountAndBlade;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void MoraleView43(Dictionary<string,object> views)
    {
        var b=new Book(437);
        b.Reconcile(Stock(new UnitKind{Id="s43",Label="白马义从"},1));
        var p=b.All[0];p.Name="吕阳";p.Kills=14;p.CombatCount=8;
        var vm=new RosterVM(b,45,"建安七年七月初四","徐凤年",_=>{},(k,n)=>"");
        vm.RewardPurse40=()=>new Purse40{Balance=()=>3520};
        vm.ExecuteDossierReward();CommandClick40(vm,"赏赐军资");vm.ExecuteSilverMedium43();
        Check(vm.HallSilver43 && vm.SilverMedium43 && vm.HallHint.Contains("3220"),"preview silver with live remainder");
        views["silver-morale"]=CaptureDesk(vm);
        vm.ExecuteHallBack();vm.ExecuteHallClose();vm.OnFinalize();
    }

    private static void CheckMorale43()
    {
        var b=new Book(430);
        b.Reconcile(Stock(new UnitKind{Id="troop_43",Label="长枪兵"},4));
        var p=b.All[0];var q=b.All[1];var s=b.All[2];var unawarded=b.All[3];
        int gold=550,times=0;
        var purse=new Purse40{Balance=()=>gold,Take=n=>{gold-=n;times++;},Restore=n=>gold=n};
        var vm=new RosterVM(b,100,"建安七年二月初六","徐凤年",_=>{},(k,n)=>"");
        vm.SearchText="#"+p.Number;
        vm.RewardPurse40=()=>purse;
        vm.ExecuteDossierReward();CommandClick40(vm,"赏赐军资");
        Check(vm.SilverSmall43 && vm.HallInfo.Contains(p.Number) && vm.HallHint.Contains("450"),"100 is the default price");
        vm.ExecuteSilverLarge43();vm.ExecuteHallYes();
        Check(vm.SilverLarge43 && !vm.SilverReady43 && vm.HallHint.Contains("尚缺 50") && gold==550 &&
            p.MoraleBonus43(100)==0,"unaffordable grant remains an unspent preview");
        vm.ExecuteHallBack();
        Check(!vm.HallSilver43 && vm.SilverReady43 && !vm.HallAsk,"cancelling restores normal confirmation");
        CommandClick40(vm,"赏赐军资");vm.ExecuteSilverMedium43();vm.ExecuteSilverSmall43();vm.ExecuteSilverMedium43();
        Check(vm.SilverMedium43 && !vm.SilverSmall43 && vm.SilverReady43 && vm.HallHint.Contains("余 250") && times==0,
            "switching costs nothing and shows the projected remainder");
        vm.ExecuteHallYes();vm.ExecuteHallYes();
        Check(gold==250 && times==1 && p.Silver40==1 && p.Inspired40 && p.History.Last().Contains("300 钱") &&
            vm.HallRows.Any(x=>x.Title=="士气正盛" && x.Subtitle.Contains("+5") && x.Count.Contains("7 日")) &&
            !vm.HallRows.Any(x=>x.Title=="赏赐军资"),"display actual price and remaining days, no double charge");
        vm.ExecuteHallClose();vm.OnFinalize();
        Check(p.MoraleDays43(99)==0 && p.MoraleDays43(100)==7 && p.MoraleDays43(106)==1 &&
            p.MoraleBonus43(106)==5 && p.MoraleBonus43(107)==0,"campaign days include the first day and expire exactly");
        Check(new[]{-100,0,99,101,599,601,int.MaxValue}.All(n=>b.QuoteReward40(q,Grant40.Silver,n,100)==null),
            "reject invalid denominations");
        gold=1000;
        b.PayReward40(b.QuoteReward40(q,Grant40.Silver,100,100),purse,"今日");
        b.PayReward40(b.QuoteReward40(s,Grant40.Silver,600,100),purse,"今日");
        Check(gold==300 && q.MoraleDays43(100)==3 && q.MoraleBonus43(102)==3 && q.MoraleBonus43(103)==0 &&
            s.MoraleDays43(100)==12 && s.MoraleBonus43(111)==7 && s.MoraleBonus43(112)==0,
            "small and large price, strength and duration");
        var ai=(CommonAIComponent)FormatterServices.GetUninitializedObject(typeof(CommonAIComponent));
        ai.Morale=65;
        CombatHooks.ApplySilver43(ai,p,103);
        Check(ai.Morale==70 && ai.InitialMorale==0 && ai.RecoveryMorale==0,
            "actual Bannerlord agent morale changes without modifying recovery");
        CombatHooks.ApplySilver43(ai,unawarded,103);CombatHooks.ApplySilver43(ai,p,107);
        CombatHooks.ApplySilver43(null,p,103);CombatHooks.ApplySilver43(ai,null,103);
        Check(ai.Morale==70,"no bonus for unidentified soldiers, peers or expired awards");
        ai.Morale=98;CombatHooks.ApplySilver43(ai,s,101);
        Check(ai.Morale==100,"respect engine maximum");
        ai.Morale=54;p.Post="city";CombatHooks.ApplySilver43(ai,p,101);
        Check(ai.Morale==54,"do not apply to unbound garrison soldiers");
        p.Post="";p.ColumnId="detached";CombatHooks.ApplySilver43(ai,p,101);
        Check(ai.Morale==59,"an identified detachment soldier in the same battle receives his award");
        p.ColumnId="";
        var saved=ViaSave(b);var restored=saved.All[0];
        Check(!saved.Lock40 && restored.MoraleDays43(103)==4 && restored.MoraleBonus43(103)==5 && restored.Inspired40 &&
            saved.All[1].MoraleBonus43(103)==0 && saved.All[2].MoraleBonus43(103)==7 && times==3,
            "campaign save restores separate morale without replaying payment");
        var old=Storage.Unpack(Storage.Pack(b));
        RestoreRewards40(old,RewardArchive40(b));
        SilverStorage43.Load(new MemoryStore(),old);
        Check(old.All[0].Silver40==1 && old.All[0].Inspired40 && old.All[0].MoraleDays43(100)==0,
            "old receipts keep health but never invent an award date");
        var store=new MemoryStore{IsSaving=true};SilverStorage43.Save(store,b);
        var block=Convert.FromBase64String(store.Values.Values.OfType<string>().Single());
        block[block.Length-1]^=1;
        bool refused=false;
        try{SilverStorage43.Restore(old,block);}catch(InvalidDataException){refused=true;}
        Check(refused && old.All.All(x=>x.MoraleBonus43(100)==0) && !old.Lock40 && old.All[0].Inspired40,
            "invalid optional morale never mutates the purse or seals other ledgers");
        var report=new WarReport{Own=true,Day=101,Title="官渡"};
        report.Rows.Add(new WarRow{No=p.No,Fought=true});p.Bolstered40=true;
        b.Reports.Add(report);b.SettleRewards40(report);
        Check(!p.Inspired40 && p.MoraleBonus43(101)==5 && b.QuoteReward40(p,Grant40.Silver,300,99)==null &&
            b.QuoteReward40(p,Grant40.Silver,300,101)==null &&
            b.QuoteReward40(p,Grant40.Silver,300,107)!=null,"one-battle health is independent of non-stacking timed morale");
        var bad=new Purse40{Balance=()=>gold,Take=n=>gold-=n-1,Restore=n=>gold=n};
        b.PayReward40(b.QuoteReward40(p,Grant40.Silver,100,107),bad,"今日");
        Check(gold==300 && !p.Inspired40 && p.Silver40==1 && p.SilverDay43==100 && p.MoraleDays43(107)==0,
            "failed renewal cannot change the old receipt or start a new morale term");
        b.PayReward40(b.QuoteReward40(p,Grant40.Silver,100,107),purse,"今日");
        Check(gold==200 && p.Silver40==2 && p.MoraleBonus43(107)==3 && p.MoraleDays43(107)==3,
            "a later grant replaces the expired amount without carrying excess days");
    }
}
