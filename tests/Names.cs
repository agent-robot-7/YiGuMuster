using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using YiGuMuster;

internal static partial class Scenarios
{
    private static Person speaking;
    private static bool SkipExternalContext() {return false;}
    private static bool CurrentSoldier(ref Person __result) {__result=speaking; return false;}
    private static bool DateOfTest(ref int __result) {__result=65;return false;}

    private static void CheckNames(string folder,UnitKind horse,UnitKind infantry)
    {
        var b=new Book(624);
        var r=Stock(horse,9,2);r.Get(infantry).Count=4;
        b.Reconcile(r);
        var r2=Stock(horse,6,2);r2.Get(infantry).Count=3;
        b.Reconcile(r2,Move("蓟",Stock(horse,0),Stock(horse,3)));
        var order=new ParadeRoll(b);var used=new List<Person>();
        foreach(var k in new[]{horse,infantry})
        {
            var expected=b.All.Where(p=>p.Kind==k.Id&&p.Active&&!p.Wounded).OrderBy(p=>p.No).ToList();
            foreach(var p in expected)
            {
                Person next=order.Next(k.Id);
                Check(next==p && !used.Contains(next),"parade unique member by military number");
                used.Add(p);
            }
            Check(order.Next(k.Id)==null,"no borrowing across unit types");
        }
        Check(used.Count==7 && used.All(p=>p.Active&&!p.Wounded) && order.Next("missing")==null,
            "exclude wounded, missing, garrison, discharged");
        var again=new ParadeRoll(ViaSave(b));
        Check(again.Next(horse.Id).No==used[0].No,"deterministic parade order after reload");
        var agent=new object();
        var ledger=new BattleLedger(b,7);
        var person=ledger.Bind(agent,horse.Id);
        var heading=LabelRules.Title(person,false);
        Check(ledger.LiveKills(person)==0 && LabelRules.BattleTitle(person,0)==heading+"   本场 0 杀","zero on entry");
        ledger.Tally(agent,horse.Id);
        Check(ledger.LiveKills(person)==1 && person.Kills==0 && LabelRules.BattleTitle(person,ledger.LiveKills(person)).Contains("本场 1 杀"),
             "live tally before campaign settlement");
        ledger.Commit(r2,"五月","试战");
        Check(person.Kills==1&&person.Name==heading&&b.All.Single(p=>p.Kills==1)==person,"label and battle record share identity");
        Check(ledger.LiveKills(person)==0,"finished score closed");
        CheckReentry(horse);

        Check(LabelRules.Show(true,false,false,false)&&LabelRules.Show(false,true,true,false),"parade and alt");
        Check(!LabelRules.Show(false,false,true,false)&&!LabelRules.Show(true,true,true,true)&&
              !LabelRules.Show(false,true,false,false),"release, conversations and non-battle modes");
        Check(LabelRules.InRange(true,196)&&!LabelRules.InRange(true,197)&&
              LabelRules.InRange(false,625)&&!LabelRules.InRange(false,626),"caps in metres");
        Check(LabelRules.Priority(500,206,1280,720,14,false,true)<LabelRules.Priority(640,310,1280,720,2,true,false),
            "current F target precedes closer neighbours");
        Check(!LabelRules.InFront(300,200,-1,1024,768)&&!LabelRules.InFront(float.NaN,4,1,100,100)&&
              !LabelRules.InFront(1,1,0,999,999),"clip invalid projections");
        foreach(int[] size in new[]{new[]{1280,720},new[]{1920,1080},new[]{2560,1080},new[]{3840,2160},new[]{1024,768}})
        {
            float w=size[0],h=size[1],scale=Math.Min(w/1920,h/1080);
            var boxes=new LabelBox[LabelRules.MaxBattle];LabelBox box;
            Check(LabelRules.Place(w*.5f,h*.44f,w,h,scale,true,true,3,boxes,0,out box),"expanded on screen");
            boxes[0]=box;
            Check(!LabelRules.Place(w*.5f,h*.44f,w,h,scale,true,false,3,boxes,1,out box),"collision");
            Check(!LabelRules.Place(w*.5f,h*.51f,w,h,scale,false,false,3,boxes,0,out box),"reticle gap");
            Check(!LabelRules.Place(0,h/2,w,h,scale,true,false,2,boxes,0,out box),"edge clip");
            Check(!LabelRules.Place(w/2,h*.08f,w,h,scale,true,false,2,boxes,0,out box),"parade toolbar gap");
            var rand=new Random(121);
            int count=0;
            for(int i=0;i<160&&count<boxes.Length;i++)
            {
                float x=(float)rand.NextDouble()*w,y=(float)rand.NextDouble()*h;
                if(!LabelRules.Place(x,y,w,h,scale,false,false,3,boxes,count,out box)) continue;
                Check(box.X>=0&&box.Y>=0&&box.X+box.W<=w&&box.Y+box.H<=h&&
                    !boxes.Take(count).Any(other=>box.Near(other,0)),"safe layout "+size[0]);
                boxes[count++]=box;
            }
            Check(count==LabelRules.MaxBattle,"bounded dense layout");
        }
        person.EstimatedKills=3;
        for(int i=0;i<5;i++)person.Note("六月","行伍记录"+i);
        Check(LabelRules.Title(person,true).Contains(person.Unit)&&LabelRules.Caption(person,65).Contains("估算 3"),"expanded record");
        Check(ParadeDialog.Summary(person,65).Contains(person.Number)&&ParadeDialog.Summary(person,65).Contains(person.Name),"summary");
        Check(ParadeDialog.History(person,0).Contains("行伍记录4")&&ParadeDialog.History(person,0).Contains("行伍记录3")&&
              !ParadeDialog.History(person,0).Contains("行伍记录2"),"history newest two first");
        Check(ParadeDialog.PageCount(person)==4 && ParadeDialog.History(person,100)==ParadeDialog.History(person,3)
            && ParadeDialog.History(null,0).Length>0,"history and unavailable record");
        CheckDialogue(folder,person);
    }

    private static void CheckReentry(UnitKind kind)
    {
        var book=new Book(495);
        book.Reconcile(Stock(kind,3));
        var ledger=new BattleLedger(book,24);
        var a=new object();var b=new object();var c=new object();
        var first=ledger.Bind(a,kind.Id);var second=ledger.Bind(b,kind.Id);var third=ledger.Bind(c,kind.Id);
        first.Kills=4;
        ledger.Tally(a,kind.Id);ledger.Tally(a,kind.Id);ledger.Tally(b,kind.Id);
        ledger.Lost(b,kind.Id,true);ledger.Lost(c,kind.Id,false);
        ledger.Tally(null,kind.Id);
        Check(ledger.LiveKills(first)==2 && ledger.LiveKills(second)==1 && ledger.LiveKills(third)==0 &&
              first.Kills==4 && first.EstimatedKills==0,"ignore estimates and previous career during mission");
        for(int i=0;i<500;i++) ledger.LiveKills(first);
        ledger.BeginMission();
        var returning=new object();
        Check(ledger.Bind(returning,kind.Id)==first && ledger.Bind(new object(),kind.Id)==null &&
            ledger.LiveKills(first)==0,"re-entry excludes dead and wounded, resets HUD only");
        ledger.Tally(returning,kind.Id);
        Check(ledger.LiveKills(first)==1,"new scene, new count");
        var after=Stock(kind,2,1);after.Get(kind).Deaths=1;
        ledger.Commit(after,"六月","再战");
        ledger.Commit(after,"六月","再战");
        book.Reconcile(after);
        var saved=ViaSave(book).All.Single(p=>p.No==first.No);
        Check(saved.Kills==7 && saved.EstimatedKills==1 && saved.Active &&
              saved.History.Last().Contains("实战击杀 3") && saved.History.Last().Contains("估算击杀 1"),
              "cumulative after multiple missions, saved once");
    }

    // Real dialogue definitions and option selection, with a test agent
    // substitute. No native game, mission or user campaign is opened.
    static void CheckDialogue(string folder,Person sample)
    {
        var asm=Assembly.LoadFrom(Path.GetFullPath(Path.Combine(folder,"..","bin","Win64_Shipping_Client","Yigu.ThreeKingdoms.dll")));
        var parade=asm.GetType(RollCall.ParadeType,true);
        var isSoldier=AccessTools.Method(parade,"IsSoldier",new[]{typeof(TaleWorlds.MountAndBlade.Agent)});
        Check(isSoldier!=null&&isSoldier.ReturnType==typeof(bool),"Yigu soldier predicate");
        Check(Delegate.CreateDelegate(typeof(Func<TaleWorlds.MountAndBlade.Agent,bool>),
            FormatterServices.GetUninitializedObject(parade),isSoldier)!=null,"parade delegate binding");
        var current=AccessTools.Field(typeof(Campaign),"<Current>k__BackingField");
        var h=new Harmony("yigu.muster.test.parade");
        var old=current.GetValue(null);
        try
        {
            h.Patch(AccessTools.Method(typeof(ConversationManager),"InitializeTags"),prefix:new HarmonyMethod(typeof(Scenarios),"SkipExternalContext"));
            var animations=typeof(ConversationManager).Assembly.GetType("TaleWorlds.CampaignSystem.Conversation.ConversationAnimationManager",true);
            h.Patch(AccessTools.Constructor(animations),prefix:new HarmonyMethod(typeof(Scenarios),"SkipExternalContext"));
            h.Patch(AccessTools.Method(typeof(ConversationManager),"SetupTextVariables"),prefix:new HarmonyMethod(typeof(Scenarios),"SkipExternalContext"));
            h.Patch(AccessTools.Method(typeof(ParadeDialog),"Current"),prefix:new HarmonyMethod(typeof(Scenarios),"CurrentSoldier"));
            h.Patch(AccessTools.PropertyGetter(typeof(MusterBehavior),"Today"),prefix:new HarmonyMethod(typeof(Scenarios),"DateOfTest"));
            var world=(Campaign)FormatterServices.GetUninitializedObject(typeof(Campaign));
            current.SetValue(null,world);
            var manager=new ConversationManager();
            AccessTools.Field(typeof(Campaign),"<ConversationManager>k__BackingField").SetValue(world,manager);
            var starter=new CampaignGameStarter(null,manager);
            var original=asm.GetType(parade.Namespace+".EncampParadeDialogs",true);
            AccessTools.Method(original,"Add").Invoke(null,new object[]{starter});
            ParadeDialog.Register(starter);
            var sentences=(List<ConversationSentence>)AccessTools.Field(typeof(ConversationManager),"_sentences").GetValue(manager);
            Check(sentences.Count==30&&sentences.Select(s=>s.Id).Distinct().Count()==30,"original and distinct new lines");
            var options=AccessTools.Method(typeof(ConversationManager),"GetSentenceOptions");
            Func<int,bool,List<ConversationSentenceOption>> get=(token,isPlayer)=>{
                manager.ActiveToken=token;
                return (List<ConversationSentenceOption>)options.Invoke(manager,new object[]{isPlayer,isPlayer});
            };
            Func<string,ConversationSentence> line=id=>sentences.Single(s=>s.Id==id);
            Action<ConversationSentence> step=s=>AccessTools.Method(typeof(ConversationSentence),"RunConsequence").Invoke(s,new object[]{null});
            foreach(string branch in new[]{"ask","bye"})
            {
                string id="ygm21_"+branch+"_";
                var open=line(id+"open");
                var orig=line("lz201_encamp_player_"+branch);
                speaking=null;
                var noPerson=get(orig.InputToken,true);
                Check(noPerson.Count==1&&noPerson[0].Id==orig.Id,"original only without identity");
                speaking=sample;
                var both=get(orig.InputToken,true);
                Check(both.Count==2 && both[0].Id==orig.Id && both[1].Id==open.Id,"original and dossier "+branch);
                Check(both[1].Text.ToString()=="查阅军籍（"+sample.Name+"）","actual name substitution");
                step(open);
                var show=get(open.OutputToken,false);
                Check(show.Count==1&&show[0].Id==id+"show","summary from "+branch);
                Check(show[0].Text.ToString().Contains(sample.Number),"actual roster number substitution");
                Check(show[0].Text.ToString().Contains("实战击杀 1")&&show[0].Text.ToString().Contains("估算击杀 3"),
                    "both kill types visible on parade");
                var menu=get(line(id+"show").OutputToken,true);
                Check(menu.Any(l=>l.Id==id+"read")&&menu.Any(l=>l.Id==id+"service")&&menu.Any(l=>l.Id==id+"return"),"all actions");
                Check(menu.All(l=>!String.IsNullOrWhiteSpace(l.Text.ToString())),"Chinese menu text is visible");
                step(line(id+"read"));
                var life=get(line(id+"read").OutputToken,false).Single();
                Check(life.Id==id+"life"&&life.Text.ToString().Contains(sample.Bio),"bio");
                Check(get(line(id+"life").OutputToken,true).Any(l=>l.Id==id+"summary_again"),"back to summary");
                step(line(id+"service"));
                var pages=get(line(id+"entries").OutputToken,true);
                Check(pages.Any(l=>l.Id==id+"older")&&!pages.Any(l=>l.Id==id+"newer"),"first page");
                step(line(id+"older"));
                var history=get(line(id+"older").OutputToken,false).Single();
                Check(history.Text.ToString().Contains("行伍记录2")&&!history.Text.ToString().Contains("行伍记录4"),"history page text");
                Check(get(line(id+"entries").OutputToken,true).Any(l=>l.Id==id+"newer"),"second page");
                Check(line(id+"resume").OutputToken==orig.InputToken,"resume original state");
                speaking=null;
                Check(get(line(id+"service").OutputToken,false).Single().Id==id+"entries","fallback reply");
            }
            Console.WriteLine("PASS: actual Yigu dialogue plus roster options at both original prompts, 5 layout sizes.");
        }
        finally
        {
            speaking=null;
            current.SetValue(null,old);
            h.UnpatchAll("yigu.muster.test.parade");
        }
    }
}
