using System;
using TaleWorlds.Library;

namespace YiGuMuster
{
    // Execute only after the native confirmation inquiry has closed, on a valid map frame.
    internal sealed class CommissionPrompt
    {
        private Action pending;
        private bool waiting;
        internal bool Pending {get{return pending!=null;}}
        internal void Close(){waiting=false;pending=null;}
        internal void Step()
        {
            var action=pending;
            pending=null;
            if(action!=null)action();
        }
        internal void Show(Book book,Person p)
        {
            if(waiting || Pending || !Commission.Selected(book,p,p.Kind))return;
            string expected=p.Kind;
            waiting=true;
            try
            {
                InformationManager.ShowInquiry(new InquiryData("册封 "+FontText.Visible(p.Name)+" 为同伴？",Commission.ConfirmText(p),
                    true,true,"确认册封","取消",()=>{
                        if(!waiting)return;
                        waiting=false;
                        pending=()=>{
                            var campaign=MusterBehavior.Live;
                            string error=campaign==null?"请先回到战役大地图。":campaign.Enlist(p,expected);
                            InformationManager.ShowInquiry(new InquiryData(error==null?"册封完成":"未完成册封",
                                FontText.Visible(error??(p.Name+" 已成为家族同伴，随主队行动。原有称号、荣誉和履历可在名册「已册封」查看。")),
                                true,false,"知道了","",null,null),true);
                        };
                    },()=>waiting=false),true);
            }
            catch{Close();throw;}
        }
    }
}
