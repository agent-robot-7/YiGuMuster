using System;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.TwoDimension;
using Color=TaleWorlds.Library.Color;

namespace YiGuMuster
{
    // A passive layer. All widgets use native fonts / sprites, participate in
    // the engine UI scale and never capture the player's keyboard or mouse.
    internal sealed class LabelCanvas
    {
        private readonly MissionScreen screen;
        private readonly GauntletLayer layer;
        private readonly Plate[] slots=new Plate[LabelRules.MaxBattle];
        private UIContext context;
        private int shown;

        internal LabelCanvas(MissionScreen owner)
        {
            screen=owner;
            layer=new GauntletLayer("YiGuMusterNames",36,false);
            layer.IsFocusLayer=false;
            screen.AddLayer(layer);
        }
        internal float Scale
        {
            get
            {
                // A resource refresh replaces the entire UIContext.
                if(context!=layer.UIContext)
                {
                    context=layer.UIContext;
                    Array.Clear(slots,0,slots.Length);
                    shown=0;
                }
                return context==null?0:context.CustomScale;
            }
        }
        internal void Draw(int index,Person person,LabelBox box,int day,int? kills,string duty="")
        {
            if(slots[index]==null) slots[index]=new Plate(context);
            slots[index].Draw(person,box,day,kills,duty);
            shown=Math.Max(shown,index+1);
        }
        internal void HideFrom(int index)
        {
            if(context!=layer.UIContext) return;
            while(shown>index) slots[--shown].Hide();
        }
        internal void Dispose()
        {
            if(screen.HasLayer(layer)) screen.RemoveLayer(layer);
        }
        private sealed class Plate
        {
            private readonly Widget panel,trim;
            private readonly TextWidget name,caption;
            private Person last;
            private bool detailed;
            private int lastDay;
            private int? lastKills;
            private string lastDuty="";

            private static void Passive(Widget w)
            {
                w.DoNotAcceptEvents=true;
                w.DoNotPassEventsToChildren=true;
                w.DoNotAcceptNavigation=true;
                w.HorizontalAlignment=HorizontalAlignment.Left;
                w.VerticalAlignment=VerticalAlignment.Top;
                w.WidthSizePolicy=SizePolicy.Fixed;
                w.HeightSizePolicy=SizePolicy.Fixed;
            }
            private static TextWidget Line(UIContext ui,int size,Color color)
            {
                var label=new TextWidget(ui);
                Passive(label);
                label.WidthSizePolicy=SizePolicy.StretchToParent;
                label.Brush=ui.GetBrush("NameMarker.Distance.Text");
                // BrushWidget.Brush returns a private clone on first access.
                var brush=label.Brush;
                brush.TextHorizontalAlignment=TextHorizontalAlignment.Center;
                brush.TextVerticalAlignment=TextVerticalAlignment.Center;
                brush.FontSize=size;
                brush.FontColor=color;
                label.CanBreakWords=false;
                return label;
            }
            internal Plate(UIContext ui)
            {
                var white=ui.SpriteData.GetSprite("BlankWhiteSquare_9");
                panel=new Widget(ui);Passive(panel);
                panel.Sprite=white;
                panel.IsVisible=false;
                trim=new Widget(ui);Passive(trim);
                trim.WidthSizePolicy=SizePolicy.StretchToParent;
                trim.SuggestedHeight=2;
                trim.Sprite=white;
                trim.Color=new Color(.88f,.68f,.33f,.98f);
                panel.AddChild(trim);
                name=Line(ui,22,new Color(1f,.955f,.80f));
                name.SuggestedHeight=34;
                panel.AddChild(name);
                caption=Line(ui,18,new Color(.82f,.94f,.88f));
                caption.SuggestedHeight=28;
                caption.PositionYOffset=33;
                panel.AddChild(caption);
                ui.Root.AddChild(panel);
            }
            internal void Hide() { panel.IsVisible=false; }
            internal void Draw(Person p,LabelBox b,int day,int? kills,string duty)
            {
                if(p!=last || detailed!=b.Expanded || lastDay!=day || lastKills!=kills || duty!=lastDuty)
                {
                    detailed=b.Expanded;
                    last=p;
                    lastDay=day;
                    lastKills=kills;
                    lastDuty=duty;
                    name.Brush.FontSize=duty.Length+p.Name.Length>6?18:22;
                    name.Text=FontText.Visible(kills.HasValue?Herald40.Label(p,kills.Value,duty):LabelRules.Title(p,detailed));
                    caption.IsVisible=trim.IsVisible=detailed;
                    if(detailed) caption.Text=FontText.Visible(LabelRules.Caption(p,day));
                    panel.Color=detailed?new Color(.04f,.15f,.15f,.94f):new Color(.04f,.10f,.105f,.78f);
                }
                panel.ScaledSuggestedWidth=b.W;
                panel.ScaledSuggestedHeight=b.H;
                panel.ScaledPositionXOffset=b.X;
                panel.ScaledPositionYOffset=b.Y;
                panel.IsVisible=true;
            }
        }
    }
}
