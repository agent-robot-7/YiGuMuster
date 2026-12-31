using System;
using System.Collections.Generic;
using YiGuMuster;

internal static partial class Scenarios
{
    internal static void CheckKitDrag41()
    {
        var rows=new List<RosterChoiceVM>();
        for(int i=0;i<8;i++)rows.Add(new RosterChoiceVM(i.ToString(),"环首刀",false,null,"","item_"+i));
        var hand=new KitGesture41();
        RosterChoiceVM picked=null;
        int slot=-1,drops=0;
        Action<RosterChoiceVM,int> drop=(row,target)=>{
            Check(!hand.Tracking && !hand.Dragging,"finish drag before rebuilding an outfit");
            picked=row;slot=target;drops++;
        };
        Action<float,float> press=(x,y)=>hand.Sample(rows,x,y,true,true,false,drop);
        Action<float,float> move=(x,y)=>hand.Sample(rows,x,y,false,true,false,drop);
        Action<float,float> release=(x,y)=>hand.Sample(rows,x,y,false,false,true,drop);
        press(1100,261);move(1105,267);
        Check(hand.Tracking && !hand.Dragging && !hand.Ignore(rows[0]),"small click jitter stays a normal click");
        release(1105,267);
        Check(!hand.Tracking && !hand.Ignore(rows[0]) && drops==0,"normal click is handled only by the button");
        press(1100,261);move(1088,261);
        Check(hand.Dragging && hand.Icon=="item_0" && hand.Ignore(rows[0]),"drag blocks concurrent source click");
        foreach(int x in new[]{0,1,910,1799,1800})
            foreach(int y in new[]{0,1,495,995,996})
            {
                move(x,y);
                Check(hand.X>=0 && hand.Y>=0 && hand.X+96<=1800 && hand.Y+62<=996 &&
                    (hand.X>=x+8 || hand.X+96<=x-8) && (hand.Y>=y+8 || hand.Y+62<=y-8),
                    "drag icon stays inside the sheet and clear of the pointer");
            }
        release(1100,261);
        Check(hand.Ignore(rows[0]) && !hand.Ignore(rows[1]) && drops==0 && hand.Icon=="",
            "dragging back onto the same item must not turn into a click on release");
        press(1100,261);release(1100,261);
        Check(!hand.Ignore(rows[0]),"a fresh click still works");
        foreach(int x in new[]{1041,1748,1799}){press(x,260);move(1200,300);release(802,200);}
        foreach(int y in new[]{238,871,940}){press(1200,y);move(1200,300);release(802,200);}
        foreach(int x in new[]{44,256,499,765,977,1042}){press(1200,300);move(750,210);release(x,200);}
        foreach(int y in new[]{181,302,310,431,568,692,818}){press(1200,300);move(749,210);release(105,y);}
        press(1200,300);move(802,200);release(802,698);
        Check(drops==0,"reject gaps, edges, invalid origins, and the missing fifth weapon slot");
        press(1042,239);move(802,200);hand.Cancel();release(802,200);
        Check(!hand.Dragging && drops==0,"focus loss cancels the attempted drop");
        press(1042,239);move(802,200);hand.Sample(rows,802,200,false,false,false,drop);release(802,200);
        press(1042,239);move(float.NaN,300);release(802,200);
        Check(drops==0,"a missed release or invalid mouse position cannot equip anything");
        var first=rows[0];
        press(1042,239);move(802,200);rows[0]=rows[2];release(802,200);rows[0]=first;
        Check(!hand.Tracking && drops==0,"replacing a row at the same index cancels the gesture");

        int[] slots={5,9,6,8,7,0,1,2,3};
        for(int i=0;i<slots.Length;i++)
        {
            int row=i%8;
            press(i%2==0?1042:1747,239+79*row);
            move(820,250);
            Check(hand.Dragging && hand.Icon==rows[row].PortraitId && drops==i,"dragging only previews the icon");
            release(i<5?45:976,182+(i%5)*129+(i%2==0?0:119));
            release(44,200);
            Check(!hand.Dragging && drops==i+1 && picked==rows[row] && slot==slots[i],"one preview for physical slot "+slots[i]);
        }
        rows.RemoveRange(1,7);press(1042,318);move(802,200);release(802,200);
        Check(drops==9,"blank rows on a short last page cannot be dragged");
        press(1042,239);release(766,182);
        Check(slot==0 && drops==10 && picked==first,"fast drag with no intermediate tick still lands on the correct slot");
    }
}
