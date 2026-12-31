using System;
using System.Globalization;
using TaleWorlds.Library;

namespace YiGuMuster
{
    public sealed partial class RosterVM
    {
        private bool jumpGroups;
        private string jumpInput="",jumpHint="";
        private int JumpCurrent {get{return jumpGroups?groupPage:soldierPage;}}
        private int JumpLast {get{return Last(jumpGroups?groups.Count:visible.Count);}}
        private bool CanJump {get{return NormalView && !SortOpen && (!Panel || Brief) &&
            (jumpGroups?GroupPaged:PeoplePaged);}}

        [DataSourceProperty] public bool JumpOpen {get;private set;}
        [DataSourceProperty] public string JumpTitle {get{return !JumpOpen?"":
            (jumpGroups?ColumnName:InBattle?"战时名册":"名册")+"  ·  共 "+(JumpLast+1)+" 页";}}
        [DataSourceProperty] public string JumpHint {get{return jumpHint;}}
        [DataSourceProperty] public string JumpInput
        {
            get{return jumpInput;}
            set
            {
                if(!JumpOpen)return;
                var digits=FontText.Visible(value).ToCharArray();
                for(int i=0;i<digits.Length;i++)
                    if(digits[i]>='０' && digits[i]<='９')digits[i]=(char)('0'+digits[i]-'０');
                string text=new string(digits);
                if(text==jumpInput)return;
                jumpInput=text;
                OnPropertyChangedWithValue(jumpInput,"JumpInput");
                ResetJumpHint();
            }
        }
        private void ResetJumpHint()
        {
            jumpHint="当前第 "+(JumpCurrent+1)+" 页，可输入 1 至 "+(JumpLast+1);
            Notify("JumpHint");
        }
        private void StartJump(bool left)
        {
            if(JumpOpen)return;
            jumpGroups=left;
            if(!CanJump)return;
            JumpOpen=true;
            jumpInput="";
            ResetJumpHint();
            Notify("JumpTitle","JumpInput","JumpOpen","SortClosed");
        }
        public void ExecuteJumpGroups(){StartJump(true);}
        public void ExecuteJumpPeople(){StartJump(false);}
        public void ExecuteJumpCancel()
        {
            if(!JumpOpen)return;
            JumpOpen=false;
            jumpInput=jumpHint="";
            Notify("JumpOpen","JumpTitle","JumpInput","JumpHint","SortClosed");
        }
        private void JumpTo(int page)
        {
            if(!JumpOpen)return;
            bool move=CanJump && page!=JumpCurrent;
            ExecuteJumpCancel();
            if(!move)return;
            if(jumpGroups)
            {
                ShowGroupPage(page);
                return;
            }
            bool brief=Brief;
            soldierPage=page;
            // Bind the rows without executing their click actions in selection modes.
            ShowPeople(0);
            if(brief)ShowBrief();
        }
        public void ExecuteJumpFirst(){JumpTo(0);}
        public void ExecuteJumpLast(){if(JumpOpen)JumpTo(JumpLast);}
        public void ExecuteJumpAhead(){if(JumpOpen)JumpTo(Math.Min(JumpCurrent+10,JumpLast));}
        public void ExecuteJumpBehind(){if(JumpOpen)JumpTo(Math.Max(JumpCurrent-10,0));}
        public void ExecuteJumpGo()
        {
            if(!JumpOpen)return;
            int number;
            if(!Int32.TryParse(jumpInput.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out number) ||
                number<1 || number>JumpLast+1)
            {
                jumpHint="请输入 1 至 "+(JumpLast+1)+" 之间的整数页码。";
                Notify("JumpHint");
                return;
            }
            JumpTo(number-1);
        }
    }
}
