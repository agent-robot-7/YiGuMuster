using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;

internal static partial class CrossStorage
{
    private static Assembly module;
    private static readonly BindingFlags any=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private static Type T(string s){return module.GetType("YiGuMuster."+s,true);}
    private static object New(string type,params object[] args){return Activator.CreateInstance(T(type),any & ~BindingFlags.Static,null,args,null);}
    private static object Get(object target,string name){return target.GetType().GetField(name,any).GetValue(target);}
    private static object Prop(object target,string name){return target.GetType().GetProperty(name,any).GetValue(target,null);}
    private static void Set(object target,string name,object value){target.GetType().GetField(name,any).SetValue(target,value);}
    private static IList List(object target,string name){return (IList)Get(target,name);}
    private static object Call(object target,string name,params object[] args)
    {
        Type t=target as Type;
        return (t??target.GetType()).GetMethod(name,any).Invoke(t==null?target:null,args);
    }
    private static void Assert(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    private static string[] names={"韩平","司马谦","邵冲"};
    private const string story="建安七年 · 入伍纪事\n雨中避难。\n\n当时的选择　留营。\n本次入伍　幽州募兵 × 1";
    private const long due=25253L;
    private static object Make(bool pending)
    {
        var b=New("Book",762701);
        Set(b,"Initialized",true);
        for(int i=0;i<names.Length;i++)
        {
            var p=New("Person");
            Set(p,"No",i+1);
            Set(p,"Name",names[i]);
            Set(p,"Origin","河东");
            Set(p,"Bio","模拟小传"+(i+1));
            Set(p,"Joined","建安七年");
            Set(p,"JoinedDay",100);
            Set(p,"Source","随机事件《测试》");
            Set(p,"Initial","幽州募兵");Set(p,"Unit","幽州戈手");Set(p,"Kind","sample_pike");
            Set(p,"CustomTitle","先登");
            Set(p,"Favorite",i==0);
            Set(p,"Squad",i==0);
            List(p,"History").Add("建安七年 · 入伍");
            List(p,"History").Add(story);
            if(i==1)
            {
                Set(p,"Post","campB");Set(p,"PostName","洛阳");Set(p,"PostOwner","my_clan");
                if(pending)Set(p,"DueHour",due);
            }
            Call(b,"Register",p);
        }
        AddBattle(b,"初战",1);
        return b;
    }
    private static void AddBattle(object b,string title,int kills)
    {
        var report=New("WarReport");
        Set(report,"Title",title);Set(report,"Date","建安八年");Set(report,"Day",230);Set(report,"Year",208);Set(report,"Own",true);
        var row=New("WarRow");Set(row,"No",1);Set(row,"Unit","幽州戈手");Set(row,"Kills",kills);Set(row,"Estimated",4);Set(row,"Fought",true);
        var p=List(b,"All")[0];
        Call(row,"Credit",p,false);
        List(report,"Rows").Add(row);
        List(b,"Reports").Add(report);
    }
    private static void AddArchives(object b)
    {
        object failed=Call(b,"CreateCorps","飞熊营","第三日",List(b,"All"),false);
        Assert(failed==null,"CreateCorps "+failed);
        var u=List(b,"Corps")[0];
        Assert(Call(b,"OfficerCorps",u,false,"8123@sample","于禁")==null,"officer");
        AddBattle(b,"洛阳防守",3);
        Call(b,"NoteAnnal",231,"建安八年","初授军职 · 校尉");
        Call(b,"AnnalBattle",1,true,"opponent","对手");
    }
    private static void Verify(object b,bool pending,bool secondBattle,bool inspectArchives,bool expectArchives)
    {
        Assert((int)Get(List(b,"All")[0],"EstimatedKills")==8,"two allocations preserved");Assert((bool)Get(b,"Initialized") && (int)Get(b,"Seed")==762701,"book header");
        var all=List(b,"All");
        Assert(all.Count==3,"people count");
        for(int i=0;i<names.Length;i++)
        {
            var p=all[i];
            Assert((int)Get(p,"No")==i+1 && (string)Get(p,"Name")==names[i],"name or service number");
            Assert((string)Prop(p,"Number")==(i+1).ToString("D4"),"military ID");
            Assert((string)Get(p,"CustomTitle")=="先登" && (string)Get(p,"Unit")=="幽州戈手" &&
                (string)Get(p,"Source")=="随机事件《测试》" && (string)List(p,"History")[1]==story,"biography");
            Assert((long)Get(p,"DueHour")==((i==1&&pending)?due:0L),"recall ETA");
            Assert((bool)Prop(p,"Ordered")== (i==1&&pending) && (bool)Prop(p,"Stationed")== (i==1),"post and order");
        }
        var orders=((IEnumerable)Call(b,"Orders")).Cast<object>().ToArray();
        Assert(orders.Length==(pending?1:0) && (!pending||ReferenceEquals(orders[0],all[1])),"orders index");
        Assert((string)Get(all[1],"PostName")=="洛阳" && (string)Get(all[1],"PostOwner")=="my_clan","garrison");
        Assert((bool)Get(all[0],"Favorite") && (bool)Get(all[0],"Squad"),"selection");
        Assert(List(b,"Reports").Count==(secondBattle?2:1) && (int)Get(all[0],"Kills")==(secondBattle?4:1),"old reports");
        if(secondBattle)Assert(((IList)Get(all[0],"History")).Cast<string>().Any(s=>s.Contains("飞熊营")),"corps history note");
        if(!inspectArchives)return;
        var corps=List(b,"Corps");
        Assert(corps.Count==(expectArchives?1:0) && List(b,"annals").Count==(expectArchives?1:0),"archive presence");
        Assert(((IDictionary)Get(b,"annalBattles")).Count==(expectArchives?1:0),"battle flags");
        if(expectArchives)
        {
            Assert((string)Get(corps[0],"Name")=="飞熊营" && (string)Get(corps[0],"ChiefName")=="于禁","corps");
            var stats=Call(b,"CorpsStats",corps[0],true);
            Assert((long)Get(stats,"Kills")==3L && (int)Get(stats,"Battles")==1,"tenure-limited corps statistics");
            Assert(ReferenceEquals(Call(b,"CorpsOf",all[1]),corps[0]),"garrison membership");
            var text=String.Join("\n",(List<string>)Call(b,"AnnalPages",""));
            Assert(text.Contains("校尉") && text.Contains("亲历") && text.Contains("洛阳防守"),"annals");
        }
    }
    private static void Save(string path,object book)
    {
        var parts=(string[])Call(T("Storage"),"Pack",book);
        File.WriteAllLines(path,parts,new UTF8Encoding(false));
    }
    private static object Load(string path)
    {
        return Call(T("Storage"),"Unpack",(object)File.ReadAllLines(path));
    }
    static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding=new UTF8Encoding(false);
            string dll=args[0],stage=args[1],dir=args[2];
            string[] folders=args.Skip(3).ToArray();
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
                string name=new AssemblyName(e.Name).Name+".dll";
                foreach(string folder in folders)
                {
                    string file=Path.Combine(folder,name);
                    if(File.Exists(file))return Assembly.LoadFrom(file);
                }
                return null;
            };
            module=Assembly.LoadFrom(dll);
            bool old=stage=="old-create" || stage=="old-rewrite";
            string version=module.GetName().Version.ToString();
            Assert(module.GetName().Name=="YiGuMuster" && (old?(version=="2.8.1.0" || version=="2.8.0.0" || version=="2.9.0.0" || version=="2.9.1.0" || version=="2.9.2.0" || version=="2.9.3.0" || version=="2.9.4.0" || version=="3.0.0.0" || version=="3.1.0.0" || version=="3.1.1.0" || version=="3.2.0.0" || version=="3.2.1.0" || version=="3.3.0.0" || version=="3.4.0.0" || version=="3.4.1.0" || version=="3.4.2.0" || version=="3.5.0.0" || version=="4.0.0.0" || version=="4.0.1.0" || version=="4.1.0.0" || version=="4.2.0.0" || version=="4.3.0.0" || version=="4.3.1.0"):version=="5.0.0.0"),"wrong DLL");
            CampaignFixture(stage,dir,version);
            foreach(bool pending in new[]{false,true})
            {
                string prefix=Path.Combine(dir,pending?"recall-":"plain-");
                string first=prefix+"old.fixture",second=prefix+"290.fixture",back=prefix+"old-again.fixture";
                object b;
                switch(stage)
                {
                    case "old-create":
                        b=Make(pending);AddArchives(b);Verify(b,pending,true,true,true);Save(first,b);break;
                    case "new-upgrade":
                        b=Load(first);Verify(b,pending,true,true,true);
                        var p=List(b,"All")[2];
                        Set(p,"Exit","阵亡");Set(p,"LeftDay",233);
                        Call(T("LastBlow"),"Write",p,"建安八年","武将 吕布");
                        Save(second,b);
                        b=Make(pending);
                        var sent=List(b,"All")[2];
                        Set(sent,"ColumnId","field_test");Set(sent,"ColumnName","张辽所部");Set(sent,"ColumnLeader","leader_test");
                        Save(prefix+"field.fixture",b);break;
                    case "new-check":
                        b=Load(second);Verify(b,pending,true,true,true);break;
                    case "old-rewrite":
                        b=Load(second);Verify(b,pending,true,true,true);Save(back,b);
                        b=Load(prefix+"field.fixture");
                        var field=List(b,"All")[2];
                        if(version=="3.0.0.0" || version=="3.1.0.0" || version=="3.1.1.0" || version=="3.2.0.0" || version=="3.2.1.0" || version=="3.3.0.0" || version=="3.4.0.0" || version=="3.4.1.0" || version=="3.4.2.0" || version=="3.5.0.0" || version=="4.0.0.0" || version=="4.0.1.0" || version=="4.1.0.0" || version=="4.2.0.0" || version=="4.3.0.0" || version=="4.3.1.0")
                            Assert((bool)Prop(field,"Detached") && (string)Get(field,"ColumnId")=="field_test" &&
                                (string)Get(field,"ColumnName")=="张辽所部" && (string)Get(field,"ColumnLeader")=="leader_test" &&
                                (string)Get(field,"Post")=="","3.0 decoded posting");
                        else Assert((string)Get(field,"Post")=="~ygm3:field/field_test","older reader kept posting");
                        Save(prefix+"field-old.fixture",b);break;
                    case "new-after-downgrade":
                        b=Load(back);Verify(b,pending,true,true,true);
                        Assert((string)Call(T("LastBlow"),"Of",List(b,"All")[2])=="武将 吕布","previous rewrite must preserve killer");
                        b=Load(prefix+"field-old.fixture");
                        var member=List(b,"All")[2];
                        Assert((bool)Prop(member,"Detached") && !(bool)Prop(member,"Active") && !(bool)Prop(member,"Stationed") &&
                            (string)Get(member,"ColumnName")=="张辽所部" && (string)Get(member,"ColumnLeader")=="leader_test" &&
                            ((IDictionary)Get(b,"Columns")).Contains("field_test"),"field posting lost");
                        Assert((bool)Prop(List(b,"All")[1],"Ordered")==pending,"unrelated recall lost");
                        break;
                    default:throw new ArgumentException(stage);
                }
            }
            Console.WriteLine("PASS pid={0} DLL={1} {2} (without recall and with recall)",Process.GetCurrentProcess().Id,module.GetName().Version,stage);
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
