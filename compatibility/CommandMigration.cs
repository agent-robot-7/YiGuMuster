using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;

// Load the actual 4.3.1 and 5.0 assemblies in separate processes. Exercise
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
    private static void CampaignFixture(string stage,string dir,string version)
    {
        string old=Path.Combine(dir,"complete431.bin"),up=Path.Combine(dir,"complete500.bin");
        if(stage!="old-create" && stage!="new-upgrade" && stage!="new-check")return;
        if(version!="4.3.1.0" && !File.Exists(old))return;
        var data=new CampaignData();
        var owner=New("MusterBehavior");
        object b;
        if(stage=="old-create")
        {
            b=New("Book",913);Set(b,"Initialized",true);
            string[] unit={"吕阳","马靖","李远","王柱","徐昭"};
            for(int i=0;i<unit.Length;i++)
            {
                var p=New("Person");
                Set(p,"No",i+1);Set(p,"Name",unit[i]);Set(p,"Kind","horseman");Set(p,"Unit","西凉铁骑");
                Set(p,"Initial","西凉轻骑");Set(p,"Joined","建安六年");Set(p,"JoinedDay",10);
                Set(p,"Origin","天水");Set(p,"Bio","学骑射");Set(p,"Source","酒馆招募");
                List(p,"History").Add("建安六年 · 入伍");Call(b,"Register",p);
            }
            var people=List(b,"All");
            Assert(Call(b,"CreateCorps","同甘营","初一",people,false)==null,"4.3.1 company");
            var u=List(b,"Corps")[0];
            Call(b,"Arrange40",u,Call(b,"Pending40",u),"初一");
            var c=((IDictionary)Get(b,"Commands40"))[u];
            Call(b,"Appoint40",c,0,people[0],0,"初一",false);
            Assert((string)Call(b,"Apprentice40",people[0],people[1],5,"初二")=="","4.3.1 historical bond");
            var gear=New("Arm40");
            Set(gear,"Id",1);Set(gear,"Owner",1);Set(gear,"Slot",9);Set(gear,"Item","scarf");
            Set(gear,"Modifier","fine");Set(gear,"Name","围巾");Set(gear,"Alias","霜华");
            List(gear,"Trail").Add("初二 · 赐予吕阳");List(b,"Gear40").Add(gear);Set(b,"lastArm40",1);
            var report=New("WarReport");
            Set(report,"Title","虎牢关 · 守城 · 对阵曹操 · 胜利");Set(report,"Date","初三");Set(report,"Day",20);Set(report,"Own",true);
            for(int i=0;i<5;i++)
            {
                var row=New("WarRow");Set(row,"No",i+1);Set(row,"Unit","西凉铁骑");Set(row,"Fought",true);
                Set(row,"CommandSource40","main");Set(row,"Kills",1);Call(row,"Credit",people[i],true);
                Set(people[i],"Battles",1);List(report,"Rows").Add(row);
            }
            List(b,"Reports").Add(report);Call(b,"Audit40","初三");
            Set(owner,"book",b);
        }
        else
        {
            bool next=stage=="new-check";
            data.Read(next?up:old);Call(owner,"SyncData",data);b=Get(owner,"book");
            var u=List(b,"Corps")[0];var p=List(b,"All")[0];var q=List(b,"All")[1];
            Assert(!(bool)Get(b,"Lock40") && (string)Call(b,"Duty40",p)=="伍长","officer rank and integrity");
            Assert((bool)Call(b,"IsPupil40",q,p),"historical bond preserved");
            var arm=List(b,"Gear40")[0];
            Assert(List(b,"Gear40").Count==1 && (int)Get(arm,"Owner")==1 && (int)Get(arm,"Slot")==9 &&
                (string)Get(arm,"Alias")=="霜华" && (string)Get(arm,"Modifier")=="fine","named armor retained exactly once");
            var l=Call(b,"At50",u,0,false);var banner=Call(b,"Colours50",u);
            var drill=Get(q,"Training50");
            Assert((int)Get(l,"Led")==1 && (long)Get(l,"Kills")==4,"old officer totals retained without guessing his pupils");
            Assert((int)Get(b,"Settled50")==1 && (int)Get(l,"Spec")== (next?6:-1) &&
                ((int[])Get(drill,"Gain"))[6]==(next?1:0) && (int)Get(banner,"Battles")==1 &&
                List(banner,"Honors").Count==(next?2:1),"reconstruct actual team history only, with no replay");
            Call(b,"Audit40","初四");
            if(next){Console.WriteLine("PASS full 4.3.1 campaign records, rank, historical bond, item, 5.0 specialty, honors and reload");return;}
            Set(l,"Spec",6);Call(drill,"Train",6,30,14);
            Assert(Call(b,"Bestow50",u,"朔北玄旌","初四")==null,"custom title after migration");
        }
        data=new CampaignData{IsSaving=true};Call(owner,"SyncData",data);
        Assert((int)data.values["yg_muster_40_frozen"]==0,"campaign fixture must remain writable");
        data.Save(stage=="old-create"?old:up);
    }
}
