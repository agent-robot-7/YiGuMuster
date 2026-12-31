using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterChoiceVM
    {
        // Native Gauntlet rotates in degrees about the stroke's left midpoint.
        [DataSourceProperty] public bool Known {get;internal set;}
        [DataSourceProperty] public bool Linked {get;internal set;}
        [DataSourceProperty] public bool Paired {get;internal set;}
        [DataSourceProperty] public bool SecondPoint {get{return Paired && Known;}}
        [DataSourceProperty] public bool SecondLink {get{return Paired && Linked;}}
        [DataSourceProperty] public float ReadingY {get{return Paired?462f:479f;}}
        [DataSourceProperty] public float PaddingX {get;internal set;}
        [DataSourceProperty] public float TopA {get;internal set;}
        [DataSourceProperty] public float TopB {get;internal set;}
        [DataSourceProperty] public float MarkerA {get{return TopA-5;}}
        [DataSourceProperty] public float MarkerB {get{return TopB-5;}}
        [DataSourceProperty] public float AngleA {get;internal set;}
        [DataSourceProperty] public float AngleB {get;internal set;}
        [DataSourceProperty] public float LengthA {get;internal set;}
        [DataSourceProperty] public float LengthB {get;internal set;}
        internal void Connect(RosterChoiceVM to)
        {
            if(!Known || !to.Known)return;
            Linked=true;
            double step=144+PaddingX+to.PaddingX;
            double a=to.TopA-TopA,b=to.TopB-TopB;
            LengthA=(float)Math.Sqrt(step*step+a*a);
            AngleA=(float)(Math.Atan2(a,step)*180/Math.PI);
            if(!Paired)return;
            LengthB=(float)Math.Sqrt(step*step+b*b);
            AngleB=(float)(Math.Atan2(b,step)*180/Math.PI);
        }
    }

    public sealed partial class RosterVM
    {
        private sealed class Period
        {
            internal string Label, Info;
            internal WarReport Report;
            internal int Battles, Tracked;
            internal long Kills, Elite, Deaths, Wounds, Fought, Reserve;
            internal void Add(WarReport r)
            {
                Battles++;Deaths+=r.Dead;Wounds+=r.Wounded;
                if(r.EliteKnown)Tracked++;
                foreach(var row in r.Rows)
                {
                    Kills+=row.TotalKills;
                    if(row.Fought)Fought++;else Reserve++;
                    if(r.EliteKnown)foreach(var e in row.Elites)Elite+=e.TotalKills;
                }
            }
            internal long A(int mode){return mode==1?Elite:mode==2?Deaths:mode==3?Fought:Kills;}
            internal long B(int mode){return mode==2?Wounds:mode==3?Reserve:0;}
            internal bool Measured(int mode){return mode!=1 || Tracked==Battles;}
        }
        private readonly List<Period> periods=new List<Period>();
        private const int WindowSize=10;
        private int chartMode,windowEnd;
        private bool yearly;
        private Period chosen;
        [DataSourceProperty] public MBBindingList<RosterChoiceVM> Points {get;private set;}
        [DataSourceProperty] public bool GraphOpen {get;private set;}
        [DataSourceProperty] public bool NormalView {get{return !GraphOpen && !ArchiveOpen && !HallOpen;}}
        [DataSourceProperty] public bool NoPoints {get{return periods.Count==0;}}
        [DataSourceProperty] public bool Earlier {get{return windowEnd>WindowSize;}}
        [DataSourceProperty] public bool Later {get{return windowEnd<periods.Count;}}
        [DataSourceProperty] public bool HasBattle {get{return chosen!=null && chosen.Report!=null;}}
        [DataSourceProperty] public string Timeline {get{return yearly?"切换为逐战":"切换为逐年";}}
        [DataSourceProperty] public string ChartTitle {get{return (yearly?"逐年":"逐战")+" · "+new[]{"击杀战果","高阶斩杀","主队伤亡","名册参战"}[chartMode];}}
        [DataSourceProperty] public bool DualSeries {get{return chartMode>=2;}}
        [DataSourceProperty] public bool SingleSeries {get{return !DualSeries;}}
        [DataSourceProperty] public string LegendA {get{return chartMode==2?"阵亡":chartMode==3?"参战":chartMode==1?"高阶斩杀":"斩敌";}}
        [DataSourceProperty] public string LegendB {get{return chartMode==2?"负伤":chartMode==3?"随军":"";}}
        [DataSourceProperty] public string ChartHint {get{return new[]{
            "主队军报中的在册将士，斩敌总数已含高阶。","只计 6 阶及以上普通敌兵。记录不全的时期留空。",
            "主队伤亡包含英雄，同一人多次负伤按人次计。","只计军报中的在册人员。随军指未确认参战者。"}[chartMode];}}
        [DataSourceProperty] public string GraphRange {get{return NoPoints?"暂无军报":(Math.Max(0,windowEnd-WindowSize)+1)+" – "+windowEnd+"  /  "+periods.Count;}}
        [DataSourceProperty] public string ChartBattles {get;private set;}
        [DataSourceProperty] public string ChartKills {get;private set;}
        [DataSourceProperty] public string ChartElites {get;private set;}
        [DataSourceProperty] public string ChartLosses {get;private set;}
        [DataSourceProperty] public string ChartTroops {get;private set;}
        [DataSourceProperty] public string Tick4 {get;private set;}
        [DataSourceProperty] public string Tick3 {get;private set;}
        [DataSourceProperty] public string Tick2 {get;private set;}
        [DataSourceProperty] public string Tick1 {get;private set;}
        [DataSourceProperty] public string FocusPeriod {get;private set;}
        [DataSourceProperty] public string FocusValues {get;private set;}
        public void ExecuteTrends()
        {
            GraphOpen=true;chartMode=0;yearly=false;
            RefreshPeriods();
            Notify("GraphOpen","NormalView");
        }
        public void ExecuteGraphBack(){GraphOpen=false;Notify("GraphOpen","NormalView");}
        public void ExecuteTimeline(){yearly=!yearly;RefreshPeriods();}
        public void ExecuteChartKills(){RenderPlot(0);}
        public void ExecuteChartElite(){RenderPlot(1);}
        public void ExecuteChartLosses(){RenderPlot(2);}
        public void ExecuteChartFought(){RenderPlot(3);}
        public void ExecuteEarlier(){if(Earlier){windowEnd=Math.Max(WindowSize,windowEnd-WindowSize+1);RenderPlot(chartMode);}}
        public void ExecuteLater()
        {
            if(!Later)return;
            int difference=periods.Count-windowEnd;
            windowEnd+=1+(difference-1)%(WindowSize-1);
            RenderPlot(chartMode);
        }
        public void ExecuteReadBattle()
        {
            if(!HasBattle)return;
            var battle=chosen.Report;
            ExecuteGraphBack();
            OpenReport(battle);
        }
        private void RefreshPeriods()
        {
            periods.Clear();chosen=null;
            var own=book.Reports.Where(r=>r.Own).ToList();
            var sum=new Period();
            foreach(var r in own)sum.Add(r);
            ChartBattles=sum.Battles+" 战";
            ChartKills=sum.Kills+" 杀";
            ChartElites=sum.Tracked==0?"未记录":(sum.Tracked<sum.Battles?"已知 ":"")+sum.Elite+" 杀";
            ChartLosses=sum.Deaths+" 亡  "+sum.Wounds+" 伤";
            ChartTroops=sum.Fought+" 人次";
            if(yearly)
            {
                foreach(var year in own.GroupBy(r=>r.Year).OrderBy(g=>g.Key))
                {
                    var p=new Period{Label=year.Key==0?"未记年":year.Key+" 年"};
                    foreach(var r in year)p.Add(r);
                    p.Info=p.Label+"    共 "+p.Battles+" 战    有高阶记录 "+p.Tracked+" 战";
                    periods.Add(p);
                }
            }
            else foreach(var r in own)
            {
                var p=new Period{Label="第 "+(periods.Count+1)+" 战",Report=r,Info=r.Date+"   "+r.Title};
                p.Add(r);periods.Add(p);
            }
            windowEnd=periods.Count;
            Notify("ChartBattles","ChartKills","ChartElites","ChartLosses","ChartTroops","Timeline","NoPoints");
            RenderPlot(chartMode);
        }
        private void RenderPlot(int mode)
        {
            chartMode=mode;
            var slice=periods.Skip(Math.Max(0,windowEnd-WindowSize)).Take(WindowSize).ToList();
            var valid=slice.Where(p=>p.Measured(mode));
            long max=valid.Select(p=>Math.Max(p.A(mode),p.B(mode))).DefaultIfEmpty().Max();
            int padding=720/Math.Max(1,slice.Count)-72;
            long step=Math.Max(1,(max+3)/4);
            Tick4=(4*step).ToString();Tick3=(3*step).ToString();Tick2=(2*step).ToString();Tick1=step.ToString();
            var points=new List<RosterChoiceVM>();
            // Fully initialise points before adding them to the binding list.
            foreach(var p in slice)
            {
                bool ok=p.Measured(mode);
                var item=new RosterChoiceVM(p.Label,p.Label,false,row=>SelectPeriod(p),
                    ok?p.A(mode).ToString():"—","","",DualSeries?p.B(mode).ToString():"");
                item.Known=ok;
                item.Paired=DualSeries;
                item.PaddingX=padding;
                item.TopA=ok?400-96f*p.A(mode)/step:400;
                item.TopB=ok?400-96f*p.B(mode)/step:400;
                if(points.Count!=0)points.Last().Connect(item);
                points.Add(item);
            }
            Points.Clear();
            foreach(var point in points)Points.Add(point);
            SelectPeriod(slice.Contains(chosen)?chosen:slice.LastOrDefault());
            Notify("ChartOne","ChartTwo","ChartThree","ChartFour","ChartTitle","LegendA","LegendB","ChartHint","GraphRange","Tick4","Tick3","Tick2","Tick1","Earlier","Later","SingleSeries","DualSeries");
        }
        private void SelectPeriod(Period p)
        {
            chosen=p;
            foreach(var point in Points)point.Active=p!=null && point.Title==p.Label;
            FocusPeriod=p==null?"尚无主队军报":Clip(p.Info,40);
            FocusValues=p==null?"交战后，曲线会随军报自动更新。":!p.Measured(chartMode)?
                "旧军报未记录被击杀者的兵种，无法还原此期完整高阶斩杀数。":
                LegendA+"  "+p.A(chartMode)+(DualSeries?"      "+LegendB+"  "+p.B(chartMode):"")+
                (chartMode==0?"":"      斩敌  "+p.Kills)+
                (chartMode==1?"":p.Tracked==p.Battles?"      其中高阶  "+p.Elite:"      高阶记录不全")+
                (chartMode==3?"":"      参战  "+p.Fought+" 人次");
            Notify("FocusPeriod","FocusValues","HasBattle");
        }
    }
}
