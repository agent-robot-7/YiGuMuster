using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;

// Load the actual 4.3.1 / 5.0 and 5.1 assemblies in separate processes. Exercise
// the same IDataStore boundary used by the campaign, including every mirror.
internal static partial class CrossStorage
{
    private sealed class CampaignData:IDataStore
    {
        internal Dictionary<string,object> values=new Dictionary<string,object>();
        public bool IsSaving {get;set;}
        public bool IsLoading {get{return !IsSaving;}}
        public bool SyncData<T>(string key,ref T value)
        {
            if(IsSaving){values.Add(key,value);return true;}
            if(!values.ContainsKey(key))return false;
            value=(T)values[key];return true;
        }
        internal void Save(string file)
        {
            using(var w=new BinaryWriter(File.Create(file),Encoding.UTF8))
            {
                w.Write(values.Count);
                foreach(var e in values){
                    w.Write(e.Key);w.Write(e.Value is int);
                    if(e.Value is int)w.Write((int)e.Value);
                    else w.Write((string)e.Value);
                }
            }
        }
        internal void Read(string file)
        {
            using(var r=new BinaryReader(File.OpenRead(file),Encoding.UTF8)){
                int n=r.ReadInt32();
                for(int i=0;i<n;i++)values.Add(r.ReadString(),r.ReadBoolean()?(object)r.ReadInt32():r.ReadString());
            }
        }
    }
    // Use deterministic base skills since no game scene or character database
    // is loaded. Both versions still run their real training and audit logic.
    private static int Basis(object p,int i){return 120;}
    private static void Battle(object b,int day,string date)
    {
        var report=New("WarReport");
        Set(report,"Title","虎牢关 · 守城 · 对阵曹操 · 胜利");Set(report,"Date",date);Set(report,"Day",day);Set(report,"Own",true);
        var people=List(b,"All");
        foreach(var p in people)
        {
            var row=New("WarRow");Set(row,"No",Get(p,"No"));Set(row,"Unit","西凉铁骑");Set(row,"Fought",true);
            Set(row,"CommandSource40","main");Set(row,"Kills",1);Call(row,"Credit",p,true);
            Set(p,"Battles",(int)Get(p,"Battles")+1);List(report,"Rows").Add(row);
        }
        List(b,"Reports").Add(report);Call(b,"Audit40",date);
    }
    private static void WithBasis(object b)
    {
        var f=b.GetType().GetField("Basis50",any);
        f.SetValue(b,Delegate.CreateDelegate(f.FieldType,typeof(CrossStorage).GetMethod("Basis",any)));
    }

    private static readonly int[] commandNos={1,6,11,51},specialties={6,3,2,0};
    private static void Prepare500(object b,object u,object c,IList people)
    {
        WithBasis(b);
        for(int i=1;i<4;i++)Call(b,"Appoint40",c,i,people[commandNos[i]-1],0,"初一",false);
        Call(b,"ObservePosts50","初一");
        for(int i=0;i<4;i++)Set(Call(b,"At50",u,i,false),"Spec",specialties[i]);
        var drill=Get(people[1],"Training50");
        Call(drill,"Train",6,30,13);  // the 5.0 file leader completes this during the battle
        Call(drill,"Train",2,30,14);Call(drill,"Train",2,30,3); // earlier lesson with partial progress
        Assert(Call(b,"Bestow50",u,"朔北玄旌","初二")==null,"5.0 custom title");
    }
    private static void Check500(object b,object u,bool next)
    {
        var people=List(b,"All");var drill=Get(people[1],"Training50");
        var leaders=new object[4];
        string[] ranks={"伍长","什长","屯长","队率"};
        for(int i=0;i<4;i++)
        {
            var p=people[commandNos[i]-1];var l=leaders[i]=Call(b,"At50",u,i,false);
            Assert((int)Get(l,"No")==commandNos[i] && (string)Call(b,"Duty40",p)==ranks[i] &&
                (int)Get(l,"Spec")==specialties[i] && (int)Get(l,"Led")== (next?2:1),"active post and specialty "+i);
            if(!next)Assert((int)Get(l,"Field51")==-1 && (int)Get(l,"Command51")==-1 &&
                (int)Get(l,"Heir51")==0 && (string)Get(l,"Patron51")=="" && Get(p,"Merit51")==null,"no fabricated progression");
        }
        var mentor=leaders[0];var senior=leaders[3];var banner=Call(b,"Colours50",u);
        var follower=((IDictionary)Get(mentor,"Followers"))[2];
        Assert((int)Get(follower,"Shared")== (next?2:1) && ((int[])Get(follower,"Taught"))[6]==1 &&
            ((int[])Get(drill,"Gain"))[6]==1 && ((int[])Get(drill,"Gain"))[2]==1 &&
            ((int[])Get(drill,"Credit"))[2]==3,"old teacher links, points and unfinished practice");
        Assert(List(b,"Posts50").Count==4 && (int)Get(b,"Settled50")== (next?2:1) &&
            (int)Get(banner,"Battles")== (next?2:1) && (string)Get(banner,"Chosen")=="朔北玄旌" &&
            List(banner,"Honors").Count==2,"5.0 roster, colors and audit counts");
        var reports=List(b,"Reports");var oldRows=List(reports[0],"Commanders50");
        Assert(oldRows.Count==4,"5.0 report rows");
        foreach(var row in oldRows)
            Assert(Get(row,"Served51")==null && (string)Get(row,"Progress51")=="","no false historical assignment");
        if(!next)
        {
            Set(senior,"Field51",0);Set(senior,"Command51",2);
            Set(senior,"Heir51",11);Set(senior,"HeirCamp51",0);Set(senior,"HeirPost51",3);Set(senior,"HeirDate51","初四");
            Call(b,"Attach51",senior,people[10],"初四","屯长");
            WithBasis(b);Battle(b,21,"初五");
        }
        Call(b,"Audit40","初六");
        Assert((int)Get(b,"Settled50")==2 && (int)Get(mentor,"Led")==2 && Get(people[0],"Merit51")==null &&
            ((int[])Get(Get(people[0],"Training50"),"Gain"))[3]>0 &&
            ((int[])Get(follower,"Taught"))[6]==1,"file leader resumes as trainee, no old teaching or duplicate growth");
        var earned=(int[])Get(people[50],"Merit51");
        Assert(earned[0]==1 && earned[16]==3 && earned[13]==3 && (int)Get(senior,"Heir51")==11 &&
            (string)Get(leaders[2],"Patron51")=="s51","officer gains and lineage");
        var newRows=List(reports[1],"Commanders50");
        Assert(newRows.Count==4,"5.1 report rows");
        int[] widths={5,10,50,100};
        foreach(var row in newRows)
        {
            int post=(int)Get(row,"Post"),size=widths[post],i=0;
            var service=(int[])Get(row,"Served51");
            Assert(service.Length==size-1 && service.Length==(int)Get(row,"Men"),"5.1 nested unit size");
            for(int n=1;n<=size;n++)if(n!=commandNos[post])Assert(service[i++]==n,"5.1 exact membership");
        }
    }

    private static void CheckSchoolMirrors(string path)
    {
        var input=new CampaignData();input.Read(path);
        var owner=New("MusterBehavior");
        input.values.Remove("yg_muster_40_4_0");
        Call(owner,"SyncData",input);
        var b=Get(owner,"book");
        Assert(!(bool)Get(b,"Lock40") && List(b,"Posts50").Count==4 &&
            ((int[])Get(Get(List(b,"All")[1],"Training50"),"Gain"))[6]==1,"recover from backup command mirror");
        owner=New("MusterBehavior");input.values.Remove("yg_muster_40_5_0");
        Call(owner,"SyncData",input);
        Assert((bool)Get(Get(owner,"book"),"Lock40"),"reject loss of both command mirrors");
    }

    private static void RejectDowngrade(string path)
    {
        var owner=New("MusterBehavior");var input=new CampaignData();input.Read(path);
        Call(owner,"SyncData",input);
        var b=Get(owner,"book");Assert((bool)Get(b,"Lock40"),"5.0 must refuse the 5.1 command ledger");
        var output=new CampaignData{IsSaving=true};
        Assert(!(bool)Call(b,"Save40",output,true) && (int)output.values["yg_muster_40_frozen"]==1,"older save stays locked");
        foreach(var pair in input.values)
            if(pair.Key.StartsWith("yg_muster_40_",StringComparison.Ordinal) && pair.Key!="yg_muster_40_frozen")
                Assert(Object.Equals(output.values[pair.Key],pair.Value),"frozen mirror changed "+pair.Key);
        Console.WriteLine("PASS 5.0 refuses 5.1 extended ledger and preserves the frozen mirrors");
    }
    private static void CampaignFixture(string stage,string dir,string version)
    {
        string old500=Path.Combine(dir,"complete500.bin"),up=Path.Combine(dir,"complete510.bin");
        bool five=version=="5.0.0.0" || File.Exists(old500);
        string old=five?old500:Path.Combine(dir,"complete431.bin");
        if(stage=="old-rewrite" && version=="5.0.0.0")RejectDowngrade(up);
        if(stage!="old-create" && stage!="new-upgrade" && stage!="new-check")return;
        if(stage=="old-create" ? version!="4.3.1.0" && version!="5.0.0.0" : !File.Exists(old))return;
        var data=new CampaignData();
        var owner=New("MusterBehavior");
        object b;
        if(stage=="old-create")
        {
            b=New("Book",913);Set(b,"Initialized",true);
            string[] unit={"吕阳","马靖","李远","王柱","徐昭"};
            for(int i=0;i<(five?100:unit.Length);i++)
            {
                var p=New("Person");
                Set(p,"No",i+1);Set(p,"Name",i<unit.Length?unit[i]:"铁骑"+i);Set(p,"Kind","horseman");Set(p,"Unit","西凉铁骑");
                Set(p,"Initial","西凉轻骑");Set(p,"Joined","建安六年");Set(p,"JoinedDay",10);
                Set(p,"Origin","天水");Set(p,"Bio","学骑射");Set(p,"Source","酒馆招募");
                List(p,"History").Add("建安六年 · 入伍");Call(b,"Register",p);
            }
            var people=List(b,"All");
            Assert(Call(b,"CreateCorps","同甘营","初一",people,false)==null,"old company");
            var u=List(b,"Corps")[0];
            Call(b,"Arrange40",u,Call(b,"Pending40",u),"初一");
            var c=((IDictionary)Get(b,"Commands40"))[u];
            Call(b,"Appoint40",c,0,people[0],0,"初一",false);
            if(five)Prepare500(b,u,c,people);
            else Assert((string)Call(b,"Apprentice40",people[0],people[1],5,"初二")=="","4.3.1 historical bond");
            var gear=New("Arm40");
            Set(gear,"Id",1);Set(gear,"Owner",1);Set(gear,"Slot",9);Set(gear,"Item","scarf");
            Set(gear,"Modifier","fine");Set(gear,"Name","围巾");Set(gear,"Alias","霜华");
            List(gear,"Trail").Add("初二 · 赐予吕阳");List(b,"Gear40").Add(gear);Set(b,"lastArm40",1);
            Battle(b,20,"初三");
            Set(owner,"book",b);
        }
        else
        {
            bool next=stage=="new-check";
            data.Read(next?up:old);Call(owner,"SyncData",data);b=Get(owner,"book");
            var u=List(b,"Corps")[0];var p=List(b,"All")[0];var q=List(b,"All")[1];
            Assert(!(bool)Get(b,"Lock40") && (string)Call(b,"Duty40",p)=="伍长","officer rank and integrity");
            var arm=List(b,"Gear40")[0];
            Assert(List(b,"Gear40").Count==1 && (int)Get(arm,"Owner")==1 && (int)Get(arm,"Slot")==9 &&
                (string)Get(arm,"Alias")=="霜华" && (string)Get(arm,"Modifier")=="fine","named armor retained exactly once");
            if(five)
            {
                Assert(List(b,"All").Count==100,"5.0 roster headcount");
                CheckSchoolMirrors(next?up:old);
                Check500(b,u,next);
                if(next){Console.WriteLine("PASS full 5.0 -> 5.1 ledger, gear, four ranks, old practice, reports, 5.1 growth, heir and reload");return;}
            }
            else
            {
                Assert((bool)Call(b,"IsPupil40",q,p),"historical bond preserved");
                var l=Call(b,"At50",u,0,false);var banner=Call(b,"Colours50",u);
                var drill=Get(q,"Training50");
                Assert((int)Get(l,"Led")==1 && (long)Get(l,"Kills")==4,"old officer totals retained without guessing his pupils");
                Assert((int)Get(b,"Settled50")==1 && (int)Get(l,"Spec")== (next?6:-1) &&
                    ((int[])Get(drill,"Gain"))[6]==(next?1:0) && (int)Get(banner,"Battles")==1 &&
                    List(banner,"Honors").Count==(next?2:1),"reconstruct actual team history only, with no replay");
                Call(b,"Audit40","初四");
                if(next){Console.WriteLine("PASS full 4.3.1 campaign records, rank, historical bond, item, 5.1 specialty, honors and reload");return;}
                Set(l,"Spec",6);Call(drill,"Train",6,30,14);
                Assert(Call(b,"Bestow50",u,"朔北玄旌","初四")==null,"custom title after migration");
            }
        }
        data=new CampaignData{IsSaving=true};Call(owner,"SyncData",data);
        Assert((int)data.values["yg_muster_40_frozen"]==0,"campaign fixture must remain writable");
        data.Save(stage=="old-create"?old:up);
    }
}
