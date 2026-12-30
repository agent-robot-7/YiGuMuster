using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Incidents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Localization;
using YiGuMuster;

internal static partial class Scenarios
{
    // The local 0.3.1.0 file uses one record per line, with quoted province
    // lists and descriptions. Read the game's text only in the test process.
    private static IEnumerable<string[]> RoadRuntimeRows(string folder)
    {
        string file=Path.Combine(folder,"_CodeData","CSV","LZ201SideQuests","road_events.csv");
        foreach(string line in File.ReadLines(file).Skip(1))
        {
            if(String.IsNullOrWhiteSpace(line) || line.StartsWith("#"))continue;
            string[] fields=Regex.Split(line,@",(?=(?:[^""]*""[^""]*"")*[^""]*$)");
            Check(fields.Length==10,"road event CSV columns");
            for(int i=0;i<fields.Length;i++)
                if(fields[i].StartsWith("\"") && fields[i].EndsWith("\""))
                    fields[i]=fields[i].Substring(1,fields[i].Length-2).Replace("\"\"","\"");
            yield return fields;
        }
    }

    private static void CheckRoadRuntime(string folder,UnitKind kind)
    {
        const string id="yigu.muster.test.road.runtime";
        var hook=new Harmony(id);
        var current=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        var live=AccessTools.Field(typeof(MusterBehavior),"<Live>k__BackingField");
        object oldCampaign=current.GetValue(null),oldOwner=live.GetValue(null);
        try
        {
            var campaign=BattleObject<Campaign>();
            var dispatcher=AccessTools.Constructor(typeof(CampaignEventDispatcher),
                new[]{typeof(IEnumerable<CampaignEventReceiver>)}).Invoke(new object[]{new CampaignEventReceiver[0]});
            BattleSet(campaign,"<CampaignEventDispatcher>k__BackingField",dispatcher);
            var main=BattleObject<MobileParty>();
            var party=BattleObject<PartyBase>();
            var roster=TroopRoster.CreateDummyTroopRoster();
            BattleSet(campaign,"<MainParty>k__BackingField",main);
            BattleSet(main,"<Party>k__BackingField",party);
            BattleSet(party,"<MobileParty>k__BackingField",main);
            BattleSet(party,"<MemberRoster>k__BackingField",roster);
            var owner=new MusterBehavior();
            var unit=BattleObject<CharacterObject>();
            BattleSet(unit,"<StringId>k__BackingField",kind.Id);
            BattleSet(unit,"_basicName",new TextObject(kind.Label));
            var kinds=(Dictionary<string,UnitKind>)AccessTools.Field(typeof(MusterBehavior),"units").GetValue(owner);
            kinds.Add(kind.Id,kind);
            var roll=new Roll {Day=3,Date="第三日"};
            BattleSet(owner,"roll",roll);
            BattleSet(owner,"live",true);
            current.SetValue(null,campaign);
            live.SetValue(null,owner);
            Check(IncidentIntake.Install(hook),"install native incident observer");
            // Start with two veterans. Multiple receipts for this same troop
            // must retain their own stories until the next reconciliation.
            var group=roll.Get(kind);
            var book=new Book(264);
            roster.AddToCounts(unit,2);
            group.Count=2;
            book.Reconcile(roll);
            var expected=new List<string[]>();
            int grants=0,declines=0;
            foreach(string[] row in RoadRuntimeRows(folder))
            {
                var incident=new Incident("lz201_road_event_"+row[0]);
                incident.Initialize(row[2],row[3],0,0,default(CampaignTime),text=>true);
                var amounts=new int[3];
                for(int i=0;i<3;i++)
                {
                    var gain=Regex.Match(row[5+i*2],@"(?:^|;)(?:troop|elite):(\d+)(?:;|$)");
                    int n=amounts[i]=gain.Success?Int32.Parse(gain.Groups[1].Value):0;
                    // Simulate only the reward. As in the mod, the custom
                    // effect mutates the real roster and returns an empty list.
                    var effect=IncidentEffect.Custom(()=>true,()=>{
                        if(n>0)roster.AddToCounts(unit,n);
                        return new List<TextObject>();
                    },e=>new List<TextObject>());
                    incident.AddOption(row[4+i*2],new List<IncidentEffect>{effect},null,null);
                }
                for(int i=0;i<3;i++)
                {
                    int before=expected.Count;
                    var result=incident.InvokeOption(i);
                    int n=amounts[i];
                    Check(result.Count==0 && roster.GetTroopCount(unit)==before+n+2 &&
                        group.Received.Count==before+n,"native incident delta "+row[0]+" option "+(i+1));
                    if(n==0){declines++;continue;}
                    grants++;
                    Check(group.Received.Skip(before).All(s=>s.Contains(row[2]) && !s.Contains("随机事件") &&
                        !s.StartsWith("行路相逢") && s.Length>row[2].Length),"specific road encounter "+row[0]);
                    for(int j=0;j<n;j++)expected.Add(new[]{row[2],row[3],row[4+i*2],n.ToString()});
                }
            }
            Check(grants==7 && declines==71 && expected.Count==22,"all 78 road event choices in 0.3.1.0");
            group.Count=roster.GetTroopCount(unit);
            book.Reconcile(roll);
            Check(book.All.Count==24 && book.All.Take(2).All(p=>p.Source.Contains("初次")),
                "existing soldiers remain separate from incident arrivals");
            for(int i=0;i<expected.Count;i++)
            {
                var p=book.All[i+2];
                string[] row=expected[i];
                string history=String.Join("\n",p.History);
                var entry=new RosterChoiceVM("","",false,null);
                entry.TagHistory(p.History[0]);
                Check(!history.Contains("随机事件") && entry.HistoryOrigin,"keep encounter in enlistment category "+row[0]);
                Check(p.Source.Contains(row[0]) && history.Contains(row[1]) && history.Contains(row[2]) &&
                    history.Contains(kind.Label+" × "+row[3]),
                    "full incident and selected option follow each recruit "+row[0]);
            }
            // A conversion can raise a troop count without recruiting anyone.
            // Even a supported event must not attribute a new soldier to it.
            var replacement=BattleObject<CharacterObject>();
            BattleSet(replacement,"<StringId>k__BackingField","test_replacement");
            BattleSet(replacement,"_basicName",new TextObject("替换测试"));
            var swap=new Incident("lz201_road_event_test_conversion");
            swap.Initialize("测试","测试",0,0,default(CampaignTime),text=>true);
            swap.AddOption("换装",new List<IncidentEffect>(),null,()=>{
                roster.AddToCounts(unit,-1);
                roster.AddToCounts(replacement,1);
            });
            swap.InvokeOption(0);
            Check(roster.GetTroopCount(replacement)==1 && roll.Groups.Count==1 && group.Received.Count==expected.Count,
                "same event with roster conversion has no intake");
            Console.WriteLine("PASS native Incident.InvokeOption and TroopRoster, 78 choices, 7 grants, 22 recruits. Reward effects simulated.");
        }
        finally
        {
            live.SetValue(null,oldOwner);
            current.SetValue(null,oldCampaign);
            hook.UnpatchAll(id);
        }
    }
}
