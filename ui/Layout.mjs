// node ui/Layout.mjs. Generates the shipped Gauntlet prefab and its private brushes.
// The mod consumes XML directly. Neither Node nor this file is required to play.
import fs from 'node:fs'
import officers50 from './Officers50.mjs'
import attributes43 from './Attributes43.mjs'
import campaign43 from './Campaign43.mjs'
import {fileURLToPath} from 'node:url'
import path from 'node:path'
const gui=fileURLToPath(new URL('../Modules/YiGuMuster/GUI/',import.meta.url))
const w=1800,h=996, paperWidth=708, paperHeight=864
const parchment='F4E9D0FF', black='2B271FFF', fade='68543AFF', warm='8F3725FF', pine='204E47FF'
const ivory='FCF2DBFF', gold='F0CA88FF', mist='C4D1C9FF', dry='A4B6ADFF', dim='82948EFF', stroke='DAB97838', rule='98784978'
const head='LZ201.Career.Clerical', textFace='Official.Ink'
const attrs=a=>Object.entries(a).filter(([,v])=>v!==''&&v!=null).map(([k,v])=>' '+k+'="'+String(v).replaceAll('&','&amp;').replaceAll('"','&quot;').replaceAll('<','&lt;')+'"').join('')
const tag=(key,a,body='',children='Children')=>'<'+key+attrs(a)+(body?'>'+(children?'<'+children+'>':'')+body+(children?'</'+children+'>':'')+'</'+key+'>':' />')
const geo=(x,y,W,H)=>({WidthSizePolicy:'Fixed',HeightSizePolicy:'Fixed',SuggestedWidth:W,SuggestedHeight:H,PositionXOffset:x,PositionYOffset:y})
const widget=(x,y,W,H,a={},content='')=>tag('Widget',{...geo(x,y,W,H),...a},content)
const layer=(x,y,W,H,vis,content,a={})=>widget(x,y,W,H,{IsVisible:vis,...a},content)
const src=(name,W,H,content)=>widget(0,0,W,H,{DataSource:'{'+name+'}'},content)
const sprite=(name,x,y,W,H,vis='',a={})=>widget(x,y,W,H,{Sprite:name,DoNotAcceptEvents:true,IsVisible:vis,...a})
const wash=(name,x,y,W,H,vis='',a={})=>sprite('ygm28_'+name,x,y,W,H,vis,a)
const box=(x,y,W,H,c,v='',a={})=>sprite('BlankWhiteSquare_9',x,y,W,H,v,{Color:'#'+c,...a})
const bar=(x,y,W,c=stroke,v='')=>box(x,y,W,1,c,v)
const vert=(x,y,H,c=stroke,v='')=>box(x,y,1,H,c,v)
const t=(x,y,W,H,value,size=22,c=ivory,alignment='Left',vis='',font=textFace,top=false)=>tag('TextWidget',{
    ...geo(x,y,W,H),Brush:font,'Brush.FontSize':size,'Brush.FontColor':'#'+c,'Brush.TextHorizontalAlignment':alignment,
    'Brush.TextVerticalAlignment':top?'Top':'Center',Text:value,IsVisible:vis,DoNotAcceptEvents:true
})
const title=(x,y,W,H,v,size,c=gold,align='Left',vis='')=>t(x,y,W,H,v,size,c,align,vis,head)
const ink=(x,y,W,H,v,size=22,c=black,align='Left',vis='')=>t(x,y,W,H,v,size,c,align,vis)
const center=(x,y,W,H,v,size=22,c=ivory,vis='')=>t(x,y,W,H,v,size,c,'Center',vis)
const right=(x,y,W,H,v,size=22,c=ivory,vis='')=>t(x,y,W,H,v,size,c,'Right',vis)
const stamp=(x,y,S,v,size)=>box(x+4,y+4,S-8,S-8,warm)+wash('seal',x,y,S,S)+title(x+1,y,S-2,S,v,size,ivory,'Center')
const note=(x,y,W,v)=>box(x,y+14,4,20,warm)+(v[0]==='@'?ink(x+17,y,W-17,46,v,26):title(x+17,y,W-17,46,v,27,black))
const mug=(x,y,W,H,visible='',big=false,field='@PortraitId')=>tag('ImageIdentifierWidget',{...geo(x,y,W,H),TextureProviderName:'CharacterImageTextureProvider',ImageId:field,HideWhenNull:true,IsBig:big,IsVisible:visible,DoNotAcceptEvents:true})
const act=(cmd,x,y,W,H,kids,brush='Night',enabled='',vis='')=>tag('ButtonWidget',{...geo(x,y,W,H),Brush:'YGM28.'+brush,'Command.Click':'Execute'+cmd,DoNotPassEventsToChildren:true,UpdateChildrenStates:true,IsEnabled:enabled,IsVisible:vis},kids)
const hint42=key=>tag('HintWidget',{DataSource:'{'+key+'}',WidthSizePolicy:'StretchToParent',HeightSizePolicy:'StretchToParent',DoNotAcceptEvents:true,'Command.HoverBegin':'ExecuteBeginHint','Command.HoverEnd':'ExecuteEndHint'})
const hintCommands42=new Set('All Files Tens Fifties Hundreds Generals Vacancies Teams Auto Only Confirm Undo Remove Section Guide'.split(' ').map(c=>'Duty'+c))
const b=(cmd,x,y,W,H,value,style='Night',size=21,enabled='',visible='',picked='',color='')=>{
    const paper=['Day','Tan'].includes(style), filled=['Edict','Jade'].includes(style)
    const c=color||(filled?ivory:paper?pine:gold)
    let art=filled?box(6,5,W-12,H-10,style==='Jade'?pine:warm,'@PlainArt'):''
    if(picked)art+=wash('tab',0,0,W,H,picked)+box(15,H-4,W-30,2,'EAC385BF',picked)+wash('gold',9,H-6,W-18,5,picked)
    return act(cmd,x,y,W,H,art+t(3,0,W-6,H,value,size,c,'Center','','YGM28.Caption')+(hintCommands42.has(cmd)?hint42(cmd+'Hint42'):''),style,enabled,visible)
}
const nav=(cmd,x,y,W,H,value,selected='',enabled='',size=23)=>act(cmd,x,y,W,H,
    (selected?box(15,H-6,W-30,2,'EAC385BF',selected)+wash('gold',10,H-8,W-20,6,selected):'')+center(2,0,W-4,H,value,size,ivory),'Night',enabled)
const map=(values,fn)=>values.map(fn).join('')
function list(key,x,y,W,H,cell,horizontal=false,navId='',opt={}){
    let pre=''
    if(navId)pre=tag('NavigationScopeTargeter',{ScopeID:navId+'Scope',ScopeParent:'..\\'+navId,ScopeMovements:horizontal?'Horizontal':'Vertical'})
    return pre+tag(navId?'NavigatableListPanel':'ListPanel',{...geo(x,y,W,H),Id:navId,DataSource:'{'+key+'}',
        'StackLayout.LayoutMethod':horizontal?'HorizontalLeftToRight':'VerticalTopToBottom',...opt},cell,'ItemTemplate')
}
const field=(x,y,W,H,value,hint,index,len=80,enabled='',size=21,search=false)=>{
    const start=search?48:15
    let content=search?bar(0,H-1,W,'D3B57794')+wash('lens',10,(H-29)/2,29,29):bar(0,0,W,rule)+box(0,0,3,H,'AF805080')
    const geom=search?geo(start,5,W-start-11,H-10):geo(start+4,0,W-start-22,H)
    content+=tag('EditableTextWidget',{...geom,Brush:search?'SaveLoad.Search.InputText':'YGM28.Pen','Brush.FontSize':size,DefaultSearchText:hint,Text:value,GamepadNavigationIndex:index,MaxLength:len})
    return tag('BrushWidget',{...geo(x,y,W,H),Brush:search?'YGM28.Field':'YGM28.Writing',IsEnabled:enabled},content)
}
function pager(x,y,W,H,back,next,page,canBack,canNext,style='Night',a='上页',z='下页',wide=74) {
    const jump=page==='@GroupPage'?'JumpGroups':page==='@SoldierPage'?'JumpPeople':''
    const mid=jump?act(jump,x+wide,y+3,W-2*wide,H-6,center(0,0,W-2*wide,H-6,page,19,ivory),'Slate'):
        center(x+wide,y,W-2*wide,H,page,20,style==='Day'?fade:mist)
    return b(back,x,y,wide,H,a,style,20,canBack)+mid+
        b(next,x+W-wide,y,wide,H,z,style,20,canNext)
}
// The player can still read actions, seals and highlights on a machine where a texture fails to load.
function active(W,H,prop='@Active'){
    return box(2,2,W-4,H-4,'41867D44',prop)+wash('choice',0,0,W,H,prop)+box(0,11,4,H-22,gold,prop)
}
const sealBrand=stamp(26,25,54,'军',32)
const mast=(caption,sub='@Date',owner='@Commander')=>sealBrand+title(90,13,191,72,caption,41,ivory)+
    vert(282,26,48,'DEC08C72')+t(302,17,196,33,owner,19,ivory)+t(302,50,204,31,sub,18,gold)
const tools=mast('@BookTitle')+
    act('Armory42',499,24,107,54,box(1,1,105,52,'14342EF5')+center(0,0,107,54,'军械簿',21,gold),'Slate','','@CampaignTools42')+
    b('Settings42',612,24,77,54,'设置','Night',20,'','@CampaignTools42')+
    b('Debrief42',491,24,118,54,'论功行赏','Jade',21,'','@ReportTools42')+
    b('Relief42',611,24,78,54,'抚恤','Night',20,'','@ReportTools42')+
    act('FriendBack',510,24,180,54,box(1,1,178,52,'12332FEF')+center(0,0,180,54,'@FriendBackLabel',20,ivory),'Slate','','@CanFriendBack')+
    act('ReturnFromReport',510,24,180,54,box(1,1,178,52,'12332FF5')+center(0,0,180,54,'@ReportBackLabel',20,ivory),'Slate','','@CanReturnFromReport')+
    nav('Reports',698,23,91,56,'军报','@ReadingReports')+nav('Stats',791,23,89,56,'统计','@Stats')+vert(888,36,27,'E7CCA65C')+
    nav('Generals42',899,23,92,56,'武将')+nav('Comrades',994,23,116,56,'同袍录')+nav('Shrine',1112,23,115,56,'英烈祠')+
    nav('Corps',1230,23,90,56,'部曲')+nav('Annals',1322,23,115,56,'编年史')+
    vert(1451,36,27,'E7CCA65C')+b('Courier53',1461,24,126,54,'@Inbox53','Night',21)+b('Export',1594,25,97,52,'导出','Night',20)+
    act('Close',1703,20,64,62,wash('cross',9,9,45,45)+center(0,0,64,62,'×',34,gold,'@PlainArt'))
const sections=list('SectionTabs',28,108,1016,54,
    act('Choose',0,0,112,54,wash('tab',0,1,112,52,'@Active')+
        box(14,49,84,2,'EAC385FF','@Active')+center(1,0,110,52,'@Title','@SectionSize',ivory)),true,'YgmSections')
const filters=sections+bar(30,162,1012)+field(32,174,399,46,'@SearchText','@SearchHint',0,80,'',21,true)+
    b('Clear',435,174,70,46,'清空','Night',20,'@HasSearch')+vert(516,183,26)+
    layer(524,169,520,55,'@ShowMainActions42',b('Favorites',4,4,100,48,'收藏','Night',21,'','','@FavoriteList')+
    b('Team',106,4,144,48,'@TeamLabel','Night',21,'','','@TeamList')+
    b('Batch',251,4,139,48,'@BatchLabel','Night',21,'','@ShowBatchButton','@BatchPicking')+
    b('ReportSwitch',251,4,139,48,'@ReportSwitchLabel','Night',21,'','@ShowReportSwitch','@AwayReports')+
    b('Orders',392,4,126,48,'@OrderLabel','Night',21,'','','@OrdersList'))+
    layer(524,169,516,55,'@ShowCampLeaders42',list('CampLeaders42',0,0,516,55,act('Choose',0,0,258,55,
        wash('portrait',1,1,53,53)+mug(1,1,53,53,'@HasPortrait')+center(1,1,53,53,'@Mark',20,gold,'@HasMark')+
        t(60,0,58,54,'@Subtitle',19,gold)+t(119,0,136,54,'@Title',21,ivory),'Night','@Active'),true))
function choiceMug(x,y,wide) {
    return wash('medallion',x+4,y+3,wide-8,64)+mug(x,y+4,wide,61,'@HasPortrait')+
        center(x,y+1,wide,67,'@CompactMark','@MarkSize',gold,'@HasMark')
}
function groupTabs(source,first){
    const modes=['Role','Rank','Culture','Name']
    if(first)modes.unshift(first)
    if(source==='@RecallTools')modes.splice(1,0,'Posting')
    const label={Role:'类别',Rank:'阶数',Name:'名称',Culture:'文化',Post:'@PostTab31',Column:'主将',Posting:'批次'}
    const width=Math.floor(352/modes.length)
    return layer(28,228,352,51,source,map(modes,(mode,i)=>
        b('Group'+mode,i*width,0,width,50,label[mode],'Night',width<70?20:21,'','','@Group'+mode)))
}
// Draw the caret from the atlas square. The bundled Chinese faces lack some arrow glyphs.
const caret=map([0,1,2,3,4],i=>box(186+i*2,20+i*2,18-i*4,2,gold))
const dir41=(cmd,x,y,up,down)=>act(cmd,x,y,86,49,center(1,0,56,49,'排序',21,gold)+
    map([up,down],(v,d)=>map([0,1,2,3,4],i=>box(58+i*2,d?23+i*2:23-i*2,18-i*4,2,gold,v))+box(65,d?14:24,4,10,gold,v)))
const heading=groupTabs('@TroopTabs')+groupTabs('@RecallTools','Post')+groupTabs('@OrdersList','Post')+groupTabs('@ColumnTabs','Column')+
    layer(28,226,352,52,'@ReportTabs',map(['Any','Major','Key'],(k,i)=>b(k+'War55',i*60,1,60,50,['全部','重大','关键'][i],'Night',20,'','','@'+k+'War55'))+
        center(180,2,69,48,'@WarCount55',19,mist)+b('All',249,3,103,46,'@AllLabel','Night',19))+
    t(418,227,400,51,'@ListHeader',25,ivory)+act('Sort',821,228,218,49,center(0,0,187,49,'@SortTitle',21,gold)+caret,'Night','','@ScopeView41')+
    layer(821,228,218,49,'@MetricView41',dir41('Reverse41',0,0,'@Ascending41','@Descending41')+vert(86,11,27)+
        act('Sort',87,0,131,49,center(0,0,104,49,'@SortMetric41',21,gold)+map([0,1,2,3,4],i=>box(105+i*2,20+i*2,18-i*4,2,gold))))+
    bar(32,281,346,'E3BE7B88')+bar(403,281,636,'E3BE7B88')+vert(390,236,698)
const groupList=layer(28,286,352,600,'@StandardList',list('Groups',0,0,352,600,act('Choose',0,0,352,75,
    bar(11,74,331,'C6DEC61D')+active(352,75)+
    layer(0,0,352,75,'@PlainGroup',choiceMug(8,2,84)+
        t(106,4,241,36,'@GroupTitle','@RowSize',ivory)+t(106,40,241,30,'@GroupLine',19,mist))+
    layer(0,0,352,75,'@DispatchRow',
        wash('medallion',6,4,75,65,'@HasPortrait')+mug(3,2,81,70,'@HasPortrait')+
        layer(16,10,54,54,'@HasMark',stamp(0,0,54,'@ReportSeal',29))+
        t(88,3,207,36,'@Title','@FoeSize',ivory)+
        right(296,5,45,33,'@Status',19,gold,'@GoodResult')+right(296,5,45,33,'@Status',19,'F0A18AFF','@OtherOutcome')+
        t(88,39,261,31,'@DispatchSite43','@BattleLineSize',mist)+
        box(53,42,31,29,'925811FF','@Major43')+center(53,42,31,29,'重',18,ivory,'@Major43')+
        box(53,42,31,29,warm,'@Key43')+center(53,42,31,29,'要',18,ivory,'@Key43'))),false,'YgmGroups'))+
    layer(28,286,352,600,'@RoleList',list('Groups',0,0,352,600,act('Choose',0,0,352,60,
        bar(11,59,331,'C6DEC61D')+active(352,60)+
        t(20,0,134,59,'@GroupTitle',23,ivory)+right(154,0,184,59,'@GroupLine',19,mist)),false,'YgmBranches'))
const rosterRows=list('Soldiers',400,286,644,600,act('Choose',0,0,644,75,
    bar(14,74,619,'C6DEC61D')+active(644,75)+choiceMug(10,2,89)+
    t(116,4,155,36,'@NameLine','@CommanderSize',ivory)+t(276,5,186,35,'@BannerTitle',21,gold)+
    t(116,40,342,29,'@RankLine',19,mist)+right(464,4,162,36,'@Count','@ListValueSize',gold)+
    right(453,39,173,30,'@Status',19,mist)+
    layer(8,40,34,34,'@HasTitleSeal',box(3,3,28,28,warm)+wash('seal',0,0,34,34)+center(1,0,32,34,'@TitleSeal',20,ivory))+
    layer(75,0,33,33,'@Pinned',center(0,1,33,31,'★',25,'FFCE53FF')+wash('star',0,0,33,33))+
    layer(77,45,27,27,'@SelectedTroop',box(0,0,27,27,'176452FF')+center(0,0,27,27,'选',18,ivory))),false,'YgmSoldiers')
const serviceRows=layer(400,376,644,508,'@PersonalReportList',
    box(5,0,634,43,'CDB88514')+t(15,0,214,43,'日期',19,gold)+t(244,0,156,43,'当时兵种',19,gold)+
    center(391,0,84,43,'出战',19,gold)+center(476,0,52,43,'斩敌',19,gold)+center(529,0,52,43,'高阶',19,gold)+center(582,0,52,43,'破将',19,gold)+
    list('ServiceBattles',0,46,644,456,act('Choose',0,0,644,57,active(644,57)+
        t(15,0,224,56,'@Title',18,mist)+t(244,0,146,56,'@Subtitle',18,ivory)+center(391,0,84,56,'@Status',18,mist)+
        center(476,0,52,56,'@Count',21,ivory)+center(529,0,52,56,'@Mark',19,ivory)+
        center(582,0,52,56,'@UnitOfficers',20,gold)+bar(10,56,622,'C6DEC61D')),false,'YgmServiceBattles'))
const indexFoot=layer(29,890,238,50,'@GroupPaged',pager(0,0,238,50,'GroupBack','GroupNext','@GroupPage','@HavePreviousGroup','@HaveNextGroup','Night','上页','下页',61))+
    b('All',270,890,110,50,'看全部','Night',20,'','@GroupFiltered')+
    layer(399,890,206,50,'@PeoplePaged',pager(0,0,206,50,'Previous','Next','@SoldierPage','@HavePrevious','@HaveNext','Night','上页','下页',56))+
    layer(608,890,314,50,'@TeamTools',b('PageAdd',0,0,112,50,'编入本页','Night',20)+
        b('SelectAll',113,0,84,50,'@SelectAllLabel','Slate',20,'@CanSelectAll','@BatchPicking')+
        b('ClearTeam',198,0,116,50,'清空自选','Night',20))+
    b('Squad',922,890,122,50,'@SquadLabel','Slate',20,'@CanSelect','@ShowTeamButton','@IsChosen')+
    layer(608,890,313,50,'@MarchTools',
        b('MarchPick',0,0,150,50,'点名调遣','Slate',20,'@HaveCard')+
        b('MarchShortcut',154,0,157,50,'@MarchShortcut','Night',20,'@HaveCard'))+
    layer(608,890,436,50,'@Picking31',
        b('MarchPick',0,0,84,50,'退出','Night',20)+b('MarchAll',85,0,90,50,'全选','Slate',20)+
        b('MarchClear',176,0,80,50,'清空','Night',20)+
        b('MarchSend',257,0,179,50,'@MarchSendLabel','Jade',20,'@MarchSendable'))+
    layer(608,890,436,50,'@RecallTools',
        b('RecallPage',0,0,91,50,'选本页','Night',19,'@ShowCard')+
        b('SelectAll',92,0,90,50,'@SelectAllLabel','Slate',20,'@CanSelectAll')+
        b('ClearCalls',183,0,76,50,'清空','Night',19,'@ShowCard')+
        b('CallGroup',260,0,176,50,'@RecallCallText','Jade',20,'@CanRecallHere'))+
    bar(32,946,1009)+t(38,948,1006,44,'@Footer',19,mist,'Left','@NoRosterFilters42')+t(38,948,369,44,'@RosterFilters42',18,gold,'Left','@RosterFiltered42')+
    right(417,948,613,44,'@ActionNote42',18,mist,'@RosterFiltered42')
const bookPage=box(1066,108,708,864,parchment)+wash('scroll',1066,108,708,864)
const profileHead=wash('portrait',28,10,151,128)+mug(24,7,159,131,'@HasPortrait',true)+
    center(30,8,148,118,'@Stamp',65,'132D29FF','@HasMark')+
    ink(195,2,235,54,'@FullName','@NameSize')+right(433,2,235,54,'@Headline','@HeadlineSize',warm,'@Titled')+
    wash('lead',484,47,181,5,'@Titled')+
    ink(197,89,477,27,'@NumberLine',19,fade)+ink(197,114,477,27,'@Locality',19,fade)
function statsBand(y,labels,keys,linkKills=false) {
    return bar(34,y,640,rule)+bar(34,y+89,640,rule)+box(34,y+1,640,88,'AB80440E')+
        map(keys,(value,i)=>(i?vert(34+i*213,y+18,53,rule):'')+
        (linkKills&&!i?act('KillDetails',35,y+1,210,87,center(0,3,210,48,value,37,pine)+
            center(0,48,210,33,labels[i],20,pine)+bar(62,80,86,pine),'Tan'):
            center(34+213*i,y+4,212,48,value,37,i===1?warm:pine)+center(34+213*i,y+50,212,33,labels[i],20,fade)))
}
// Color and a short caption distinguish events even at the smallest supported scale.
const entryTag=map([['Battle','25534FFF'],['Origin','395B7BFF'],['Camp','80531EFF'],
    ['Fate','913D2CFF'],['Other','5B5250FF']],([type,c])=>box(0,13,58,33,c,'@History'+type))+
    center(0,12,58,35,'@HistoryTag',18,ivory)
const serviceStats=bar(34,193,640,rule)+box(34,194,640,47,'AB80440E')+bar(34,241,640,rule)+
    map([['在册天数','@Days','@DaySize'],['累计击杀','@Kills','@KillSize'],['高阶斩杀','@EliteKills','@EliteSize']],([label,key,size],i)=>{
        const x=34+i*213
        if(i===1)return vert(x,205,24,rule)+act('KillDetails',x+1,194,211,46,
            ink(13,0,89,46,label,20,pine)+bar(15,37,80,pine)+right(99,0,98,46,key,size,warm),'Tan')
        return (i?vert(x,205,24,rule):'')+ink(x+14,194,85,46,label,20,fade)+right(x+99,194,99,46,key,size,i===1?warm:pine)
    })
const profileData=serviceStats+
    layer(0,245,708,191,'@ShowLife',
        note(37,0,164,'行伍纪略')+b('Origin',400,0,122,46,'入伍记','Tan',20)+b('Atlas43',531,0,142,46,'征战图','Tan',20)+
        t(38,49,632,91,'@Summary43','@SummarySize43',black,'Left','',textFace,true)+
        ink(38,141,635,50,'@Joined',19,fade)+bar(34,190,640,rule))+
    layer(0,'@HistoryTop',708,'@HistoryHeight','',
        act('ServiceReports',37,3,211,42,box(0,11,4,20,warm)+ink(12,0,133,42,'@HistoryTitle',21,pine)+
            right(145,0,59,42,'查军报',18,pine)+bar(150,34,54,pine),'Tan')+
        b('ToggleHistory',258,3,90,42,'@HistorySwitch','Tan',20,'','@MoreHistory')+
        pager(373,1,299,46,'Newer','Older','@HistoryPage','@CanNewer','@CanOlder','Day','较近','更早',89)+
        list('HistoryRows',36,48,636,'@HistoryListHeight',widget(0,0,636,60,{},bar(4,59,628,'8D6C443D')+
            entryTag+ink(69,0,191,58,'@Title',18,fade,'Left','@Dated')+
            ink(264,0,370,58,'@HistoryLine','@HistorySize',black,'Left','@Dated')+
            ink(65,0,570,58,'@HistoryLine','@HistorySize',black,'Left','@Undated')),false,'',{DoNotAcceptEvents:true}))
// A transparent widget above the card also receives mouse events. Keep both
// variants confined to the footer, including for soldiers without duels.
const personActions=bar(34,791,640,rule)+layer(0,797,708,60,'@NoOfficerRecord',wash('lead',43,48,76,4,'@IsMarked')+b('Favorite',32,4,98,51,'@FavoriteLabel','Day',20,'@ShowCard','','',warm)+
    b('Rename',131,4,79,51,'改名','Day',20,'@AllowName')+b('Memo',210,4,78,51,'备注','Day',20,'@ShowCard')+
    b('Title',289,4,78,51,'赐号','Day',20,'@ShowCard')+vert(372,17,24,rule)+
    b('PersonalElite',381,4,127,51,'高阶斩杀','Day',21,'@ShowCard')+b('Honors',511,0,168,59,'荣誉与晋升','Jade',21,'@ShowCard'))+
    layer(31,797,646,60,'@HasOfficerRecord',
        b('Favorite',0,4,79,51,'@FavoriteLabel','Day',19,'@ShowCard','','',warm)+
        b('Rename',80,4,63,51,'改名','Day',19,'@AllowName')+b('Memo',144,4,63,51,'备注','Day',19,'@ShowCard')+
        b('Title',208,4,63,51,'赐号','Day',19,'@ShowCard')+vert(275,15,25,rule)+
        b('PersonalElite',279,4,110,51,'高阶斩杀','Day',20)+b('PersonalOfficers',390,4,109,51,'击败敌将','Tan',20)+
        b('Honors',502,0,144,59,'荣誉与晋升','Jade',20))
// Keep the personnel controls on the root view model, outside the Card binding.
// This strip ends above the statistics even with the longer eight-row history.
const dossierLinks=b('DossierAttributes43',34,144,115,45,'个人属性','Tan',20)+
    b('DossierTraining50',155,144,139,45,'领兵与传习','Tan',20)+
    b('WarMerit51',300,144,92,45,'军功','Tan',21)+
    b('DossierReward',398,144,92,45,'封赏','Tan',21)+
    b('Record41',498,141,178,51,'@RecordAction','Edict',21,'@CanOpenRecord','@CanOpenRecord')+
    center(498,141,178,51,'@RecordAction',20,fade,'@NoRecordAction')
const profile=layer(1066,108,paperWidth,paperHeight,'@ShowCard',src('Card',708,864,profileHead+profileData)+
    ink(197,49,476,42,'@OwnUnit','@OwnUnitSize',pine,'Left','@NoOwnCamp')+
    ink(197,49,263,42,'@OwnUnit','@OwnUnitSize',pine,'Left','@HasOwnCamp')+
    b('OwnCamp',465,53,209,37,'@OwnCampLabel','Tan',18,'','@HasOwnCamp')+
    dossierLinks+personActions)
const noOne=layer(1066,108,708,864,'@Blank',title(44,203,620,103,'暂无军籍',46,black,'Center')+
    wash('knot',298,321,112,31)+center(61,367,586,121,'@EmptyHint',23,fade)+wash('mountains',17,539,674,297))

// The facing page uses the same baseline and margins for every view.
// Commands at its bottom never overlap roster editing or promotion controls.
const panelHead=stamp(32,22,68,'@DetailStamp',33)+
    ink(118,22,547,67,'@DetailTitle',32,black,'Left','@StandardHead43')+
    bar(35,108,638,rule)+wash('lead',35,103,143,7)
const brief=layer(0,0,708,788,'@Brief',
    ink(118,8,343,52,'@BriefName43','@BriefSize43',black)+
    ink(118,58,354,42,'@SummaryDate',19,fade)+
    b('BattleEdit43',469,25,198,61,'@GradeAction43','Tan',20,'','@Ordinary43')+
    layer(469,25,198,61,'@Copper43',box(1,2,196,57,'915D24FF')+b('BattleEdit43',0,0,198,61,'@GradeAction43','Night',20,'','','',ivory))+
    b('BattleEdit43',469,25,198,61,'@GradeAction43','Edict',20,'','@Cinnabar43')+
    ink(42,117,451,55,'@BriefHead',29,pine)+
    title(510,117,151,55,'@SummaryResult',29,warm,'Right','@Victory')+
    ink(510,117,151,55,'@SummaryResult',24,fade,'Right','@OtherResult')+
    ink(42,171,419,52,'@BriefSite',20,black)+right(467,171,196,52,'@BriefStrength',18,fade)+
    bar(36,228,636,rule)+bar(36,325,636,rule)+
    list('BattleFigures',36,234,636,86,act('Choose',0,0,106,86,center(1,0,104,32,'@Title',20,fade)+
        center(1,32,104,49,'@Count','@ValueSize',pine)+bar(34,79,38,'204E4766'),'Day'),true,'YgmFigures')+
    ink(42,329,624,54,'@SummaryTroops',20,warm)+bar(40,384,624,'8C765464')+
    list('BattleCitations',41,390,624,260,act('Choose',0,0,624,65,
        ink(8,1,137,62,'@Title',21,pine)+ink(152,0,470,63,'@Count',23,black,'Left','@OneLine')+
        ink(152,1,470,35,'@Count',21,black,'Left','@HasSubline')+ink(152,34,470,30,'@Subtitle',18,fade,'Left','@HasSubline')+bar(7,64,607,'92704445'),'Day'),false,'YgmCitations')+
    ink(47,655,441,43,'@SummaryScope',19,fade)+
    b('BattleOfficers',492,654,175,48,'@OfficerButton','Tan',21,'','@BattleOfficers','',warm)+
    b('Leader',34,715,151,57,'查看首功','Tan',21)+b('BattleFallen',193,715,151,57,'@FallenAction','Tan',21)+
    b('BattleElite',352,715,151,57,'高阶明细','Tan',21)+b('Merits50',511,715,156,57,'战后点将','Jade',21))
const fieldPages=layer(0,0,708,785,'@FieldPage',
    layer(0,0,708,783,'@Situation',
        ink(43,117,484,53,'@FieldHead',24,pine)+right(530,117,131,53,'@FieldVerdict',24,warm)+
        ink(44,167,621,37,'@FieldMeta',19,fade)+bar(38,212,631,rule)+
        box(39,222,314,55,'1C665214')+box(356,222,311,55,'93382210')+
        ink(54,222,239,55,'@OurMarshal',22,pine)+right(414,222,239,55,'@EnemyMarshal',22,warm)+
        center(292,222,123,55,'两军主将',18,fade,'@HasComparison')+
        center(292,222,123,55,'在册将士',18,fade,'@HasRollOnly')+
        ink(54,281,190,50,'@OurStrength',30,pine)+right(464,281,190,50,'@EnemyStrength',30,warm)+
        center(268,281,172,50,'@ContestLabel',20,fade)+
        layer(54,337,600,10,'@CompareStrength',box(0,0,600,10,warm)+box(0,0,'@ForceWidth',10,pine))+
        layer(42,359,623,83,'@HasComparison',
            ink(12,0,174,39,'@OurCompanies',22,pine)+center(213,0,198,39,'队伍',20,fade)+right(440,0,171,39,'@EnemyCompanies',22,warm)+
            ink(12,43,243,39,'@OurCost',20,pine)+center(256,43,110,39,'伤亡',20,fade)+right(367,43,244,39,'@EnemyCost',20,warm))+
        layer(42,358,623,80,'@HasRollOnly',center(0,0,623,78,'@BriefHead',24,pine))+
        bar(39,452,627,rule)+note(41,462,505,'当场在册战绩')+
        map(['出战','伤亡','斩敌','战功'],(label,i)=>ink(56,519+49*i,94,47,label,20,fade)+
            ink(174,519+49*i,490,47,['@FieldRecordLine','@FieldSurvivors','@FieldMerit','@FieldDistinction'][i],21,black))+
        bar(40,723,626,rule)+ink(43,729,620,51,'@FieldNote',19,fade))+
    layer(0,0,708,784,'@UnitSheet',
        ink(42,119,463,56,'@FieldHead',23,pine)+right(508,119,156,56,'@FieldMeta',20,warm)+
        bar(39,184,630,rule)+box(39,186,630,45,'BC96501C')+ink(51,186,181,45,'战时兵种',20,fade)+
        map(['参战','阵亡','负伤','斩敌','高阶','破将'],(name,i)=>center(238+71*i,186,71,45,name,19,fade))+
        list('FieldRows',39,232,630,490,act('Choose',0,0,630,70,
            ink(12,1,183,37,'@Title',20,black)+ink(12,36,181,30,'@Subtitle',18,fade)+
            map(['@UnitEngaged','@UnitDead','@UnitWounded','@Count','@Status','@UnitOfficers'],(value,i)=>
                center(199+71*i,3,71,63,value,20,[black,warm,fade,pine,pine,warm][i]))+bar(7,69,615,'95774750'),'Day'),false,'YgmUnits')+
        ink(44,728,621,48,'@FieldNote',19,fade))+
    layer(0,0,708,784,'@EncounterSheet',
        ink(42,115,296,64,'@FieldHead',23,pine)+right(340,115,323,64,'@FieldMeta',20,warm)+
        bar(39,184,630,rule)+box(39,186,630,45,'BC96501C')+ink(53,186,263,45,'交战地点与日期',20,fade)+
        right(373,186,127,45,'我部战绩',19,fade)+right(528,186,124,45,'战果',19,fade)+
        list('FieldRows',39,232,630,490,act('Choose',0,0,630,70,
            box(1,2,627,65,'1B675415','@Active')+box(1,10,4,49,pine,'@Active')+
            ink(14,1,322,37,'@Title',21,black)+ink(14,36,322,31,'@Subtitle',18,fade)+
            right(339,2,123,64,'@Count',20,pine)+right(480,2,132,64,'@Status',21,warm)+bar(7,69,615,'95774750'),'Day'),false,'YgmEncounters')+
        ink(44,728,621,48,'@FieldNote',19,fade))+
    center(50,379,606,69,'本场没有可核对的军籍。',22,fade,'@FieldEmpty'))
const army=layer(0,0,708,784,'@Stats',
    b('ArmyElite',330,28,157,54,'高阶斩杀','Tan')+b('Trends',497,24,178,60,'战绩曲线','Jade')+
    list('ArmyFigures',36,123,636,83,widget(0,0,106,83,{},center(1,1,104,30,'@Title',19,fade)+
        center(1,30,104,51,'@Count','@ValueSize',black)),true,'',{DoNotAcceptEvents:true})+
    bar(35,220,638,rule)+box(35,221,638,69,'BC96501A')+vert(351,234,43,rule)+
    ink(54,224,135,61,'全册斩敌',21,pine)+right(181,224,149,61,'@ArmyKills',29,pine)+
    ink(379,224,131,61,'高阶斩杀',21,warm)+right(503,224,149,61,'@ArmyElite',29,warm)+
    ink(45,290,620,34,'@ArmyLosses',21,black)+ink(45,324,620,33,'@ArmyColumns',19,pine)+bar(35,358,638,rule)+
    note(38,367,355,'历年伤亡')+center(421,373,113,40,'阵亡',20,warm)+center(553,373,110,40,'负伤',20,pine)+
    list('Annual',39,421,630,260,widget(0,0,630,65,{},
        ink(6,2,117,33,'@Title',22)+ink(6,34,117,27,'@Subtitle',18,fade)+
        box(150,15,200,10,'AC864938')+box(150,15,'@FatalWidth',10,'9A412BFF')+
        box(150,36,200,10,'AC864938')+box(150,36,'@InjuryWidth',10,'28675AFF')+
        center(382,0,113,64,'@Count',24,warm)+center(514,0,110,64,'@Status',24,pine)+bar(1,64,628,'98764140')),false,'',{DoNotAcceptEvents:true})+
    center(50,471,609,123,'还没有主队军报，首战后开始记载。',22,fade,'@EmptyAnnual')+
    b('Auto',39,714,306,56,'@AutoLabel','Tan')+b('Bonus',360,714,306,56,'@BonusLabel','Tan'))
const enemyRows=layer(0,0,708,785,'@EnemyTable',
    ink(41,122,621,81,'@EnemyHeading',24,pine)+ink(41,206,624,50,'@EnemyTotal',22,warm)+
    bar(39,259,630,rule)+box(39,261,630,45,'BC96501C')+
    ink(53,260,340,46,'@EnemyKind',20,fade)+center(463,260,86,46,'等阶',20,fade)+right(560,260,93,46,'斩杀',20,fade)+
    list('EnemyRows',41,312,625,464,widget(0,0,625,58,{},
        ink(12,0,394,57,'@Title',23,black,'Left','@OneLine')+ink(12,0,165,57,'@Title',22,black,'Left','@HasSubline')+
        ink(180,0,233,57,'@Subtitle',21,pine,'Left','@HasSubline')+
        center(422,0,86,57,'@Status',20,fade)+right(512,0,100,57,'@Count',24,warm)+bar(0,57,625,'98764146')),false,'',{DoNotAcceptEvents:true}))
const callSheet=layer(0,0,708,784,'@RecallSheet',
    statsBand(123,['已选择','可调回','暂不调动'],['@CallTotal','@CallReady','@CallBlocked'])+
    ink(49,218,205,45,'驻地',20,fade)+center(258,218,96,45,'人数',20,fade)+
    ink(366,218,300,45,'预计归期或留守原因',20,fade)+bar(39,263,628,rule)+
    list('RecallRoutes',39,265,630,378,widget(0,0,630,54,{},
        box(0,16,4,22,pine,'@Active')+ink(12,0,192,53,'@Title',22)+center(205,0,109,53,'@Count',21,pine)+
        ink(327,0,300,53,'@Subtitle',20,black)+bar(5,53,617,'9577474F')),false,'',{DoNotAcceptEvents:true})+
    layer(153,650,398,49,'@RoutePaging',pager(0,0,398,49,'DetailPrev','DetailNext','@DetailPage','@PriorPages','@MorePages','Day','上一页','下一页',110))+
    center(36,650,636,49,'@PostingSummary',20,pine,'@PostingPreview')+
    bar(39,710,628,rule)+center(36,718,636,54,'到期前留守原驻地。主队满员时，等待空位再归队。',20,fade))
const order=layer(0,0,708,778,'@OrderPanel',
    ink(46,130,331,49,'@CalledName',32)+right(389,130,271,49,'@CalledNumber',21,fade)+
    ink(46,181,425,43,'@CalledUnit',24,pine)+right(473,181,187,43,'@CalledState',20,fade)+
    bar(39,245,626,rule)+center(43,275,242,38,'原驻地',20,fade)+center(423,275,242,38,'调入部队',20,fade)+
    center(42,315,242,64,'@OriginLabel',28,black)+center(423,315,242,64,'主队',31,pine)+
    center(287,292,134,82,'→',48,warm)+bar(40,409,625,rule)+
    center(40,438,625,59,'@ArrivalText',28,warm)+center(41,501,624,40,'@OrderHint',21,fade)+
    note(43,577,603,'归队规则')+ink(52,632,604,39,'等待期间留守原驻地，到期后自动转入主队。',21)+
    ink(52,676,604,39,'主队满员、交战或围城时顺延。可随时撤令。',21)+
    ink(52,721,604,39,'调令随战役存档保留，归队后沿用原军籍。',20,fade))
function awardsBlock(y) {
    return note(38,y,303,'老兵荣誉')+right(527,y,137,45,'@HonorTotal',20,fade)+
        ink(54,y+55,559,62,'尚未获得荣誉',21,fade,'Left','@NoHonors')+
        map(['A','B','C','D'],(suffix,i)=>list('Awards'+suffix,39+158*i,y+52,155,160,widget(0,0,155,32,{},
            box(4,12,7,7,warm,'',{Rotation:45,PivotX:.5,PivotY:.5})+ink(21,0,133,32,'@Title',21,warm)),false,'',{DoNotAcceptEvents:true}))
}
const officers=layer(0,0,708,784,'@OfficerPage',
    ink(41,123,485,70,'@OfficerCaption',22,pine)+right(532,123,132,70,'@OfficerTotal',23,warm)+
    bar(39,196,630,rule)+box(39,198,630,45,'BC96501C')+
    ink(56,197,339,46,'@OfficerColumn',20,fade)+ink(400,197,238,46,'击败敌将',20,fade)+
    list('OfficerRows',39,246,630,511,act('Choose',0,0,630,73,
        ink(17,1,316,38,'@Title',21,black)+ink(17,37,316,32,'@Subtitle',18,fade)+
        vert(338,17,39,rule)+ink(361,0,264,72,'@Count',21,warm)+bar(4,72,622,rule),'Day'),false,'YgmOfficers'))
const killPages=layer(0,0,708,784,'@KillPage',
    ink(43,117,434,63,'@KillCaption',22,pine)+right(479,117,182,63,'@KillAmount',26,warm)+
    box(38,184,632,46,'AB804414')+bar(38,183,632,rule)+bar(38,230,632,rule)+
    layer(39,184,630,46,'@KillTypes',ink(15,0,270,46,'敌方兵种',20,fade)+
        center(309,0,92,46,'等阶',20,fade)+center(411,0,105,46,'交战',20,fade))+
    layer(39,184,630,46,'@KillFights',ink(15,0,321,46,'交战地点与日期',20,fade)+ink(340,0,174,46,'对手',20,fade))+
    right(557,184,92,46,'击杀',20,fade)+
    layer(39,235,630,531,'@KillTypes',
        list('VictimRows',0,0,630,525,act('Choose',0,0,630,75,
            ink(14,3,294,52,'@Title',22,black)+box(16,57,271,4,'95774736')+box(16,57,'@KillBar',4,pine)+
            center(309,0,92,74,'@Subtitle',20,fade)+center(411,0,105,74,'@Status',20,pine)+
            right(519,0,91,74,'@Count',26,warm)+bar(5,74,620,rule),'Day'),false,'YgmVictims')+
        center(15,123,600,68,'尚无击杀记录',28,fade,'@KillsEmpty'))+
    layer(39,235,630,531,'@KillFights',
        list('VictimRows',0,0,630,525,act('Choose',0,0,630,75,
            ink(14,0,320,42,'@Title',21,black)+ink(14,38,320,35,'@Subtitle',18,fade)+
            ink(340,0,174,74,'@Status',21,pine)+right(519,0,91,74,'@Count',26,warm)+
            bar(5,74,620,rule),'Day'),false,'YgmKillFights')))
const dossier=layer(0,0,708,784,'@Dossier',
    src('Card',708,784,
        ink(114,10,317,50,'@DossierName',26,black)+ink(114,57,322,39,'@DossierMeta',18,fade)+
        right(442,18,218,56,'@Headline','@HeadlineSize',warm,'@Titled')+wash('lead',482,74,178,6,'@Titled')+
        statsBand(127,['累计击杀','高阶斩杀','单场最高'],['@Kills','@EliteCount','@PeakValue'],true)+
        map(['册封前','册封后'],(label,i)=>box(41,247+i*54,4,26,i?pine:warm)+ink(59,233+i*54,133,53,label,23)+
            ink(201,233+i*54,80,53,'击杀',19,fade)+ink(284,233+i*54,108,53,i?'@PostKills':'@PreKills',26,i?pine:warm)+
            right(400,233+i*54,260,53,i?'@AfterShare':'@BeforeShare',20,fade))+
        bar(36,348,636,rule)+map(['战历合计','实际参战','参加守城','累计负伤'],(label,i)=>
            center(36+i*159,359,159,32,label,19,fade)+center(36+i*159,393,159,43,['@BattleValue','@CombatValue','@SiegeValue','@WoundValue'][i],24,pine))+
        bar(36,449,636,rule)+awardsBlock(468))+
    layer(35,714,634,58,'@NoOfficerRecord',b('Honors',0,0,198,58,'荣誉与晋升','Jade',21)+b('PersonalElite',212,0,200,58,'高阶明细','Tan',21)+
        b('ServiceReports',427,0,206,58,'历次军报','Tan',21))+
    layer(35,714,634,58,'@HasOfficerRecord',b('Honors',0,0,160,58,'荣誉与晋升','Jade',20)+
        b('PersonalElite',169,0,147,58,'高阶明细','Tan',20)+b('PersonalOfficers',325,0,147,58,'击败敌将','Tan',20)+
        b('ServiceReports',481,0,151,58,'历次军报','Tan',20)))
const honors=layer(0,0,708,785,'@HonorsFront',src('Card',708,785,
    ink(43,123,175,52,'当前称号',22,fade)+ink(217,123,442,52,'@Honoree',28,warm)+
    bar(35,186,638,rule)+map(['累计斩敌','其中高阶','单场最高','实际参战','参加守城','累计负伤'],(label,i)=>{
        const x=43+(i%3)*213,y=199+Math.floor(i/3)*61
        if(!i)return act('KillDetails',x-6,y,198,58,ink(6,0,104,58,'累计击杀',20,pine)+
            bar(8,43,80,pine)+ink(109,0,87,58,'@Kills',23,warm),'Tan')
        return ink(x,y,106,58,label,20,fade)+ink(x+103,y,105,58,['@Kills','@EliteKills','@PeakValue','@CombatValue','@SiegeValue','@WoundValue'][i],23,pine)
    })+
    ink(43,325,384,39,'连续单场超过 10 杀',20,fade)+right(443,324,218,39,'@StreakText',22,pine)+
    bar(35,379,638,rule)+awardsBlock(388)+bar(35,607,638,rule)+note(38,617,371,'行伍备注')+
    t(45,671,618,108,'@MemoText',21,black,'Left','',textFace,true)))
const marchSheet=layer(0,0,708,786,'@MarchSheet',
    box(36,126,636,69,'AB804412')+box(36,126,4,69,pine)+
    ink(53,126,342,69,'@MarchHead',24,pine)+right(400,126,258,69,'@MarchSub',19,fade)+
    layer(38,213,632,456,'@MarchTargets',
        list('MarchRows',0,0,632,456,act('Choose',0,0,632,76,
            ink(14,1,326,40,'@Title',25,black)+ink(14,40,326,32,'@Subtitle',18,fade)+
            right(335,1,280,34,'@Count',20,fade)+
            ink(322,35,293,38,'@Status',21,pine,'Right','@Active')+
            ink(322,35,293,38,'@Status',20,warm,'Right','@MarchBlocked')+
            bar(6,75,619,'9577475F'),'Day')))+
    layer(38,213,632,456,'@MarchReview',
        list('MarchRows',0,0,632,456,widget(0,0,632,76,{},
            ink(14,0,240,41,'@Title',24,black)+ink(14,40,380,33,'@RankLine',19,fade)+
            right(337,0,278,40,'@Count',21,pine)+right(402,40,213,33,'@Status',19,warm)+
            bar(6,75,619,'9577475F')),false,'',{DoNotAcceptEvents:true}))+
    layer(154,671,398,49,'@MarchPages',pager(0,0,398,49,'DetailPrev','DetailNext','@DetailPage','@PriorPages','@MorePages','Day','上一页','下一页',110))+
    bar(39,724,628,rule)+center(38,727,632,56,'@MarchFoot',19,fade))
const detail=layer(1066,108,708,864,'@Panel',
    panelHead+brief+army+enemyRows+officers+fieldPages+killPages+dossier+honors+order+callSheet+marchSheet+
    t(46,139,615,625,'@Body',23,black,'Left','@BookText',textFace,true)+
    layer(36,372,635,205,'@Editing',note(2,0,356,'@EditLabel')+right(403,0,226,46,'@EditCount',21,fade)+
        field(0,57,635,'@EditHeight','@EditText','@EditHint',1,80,'',22))+
    bar(34,791,640,rule)+b('Back',35,802,162,49,'@BackLabel','Tan',21)+
    layer(206,801,470,51,'@Brief',
        b('Situation',0,1,148,49,'战况详表','Tan',20)+b('UnitSheet',159,1,147,49,'兵种战绩','Tan',20)+
        b('Encounters',317,1,148,49,'交锋记录','Tan',20))+
    b('MarchBatch',233,802,186,49,'整批撤令','Tan',21,'','@MarchBatchCancel')+
    b('Commit',475,797,201,59,'@CommitLabel','Edict',22,'','@Confirmable')+
    layer(294,799,378,54,'@Paging',pager(0,0,378,54,'DetailPrev','DetailNext','@DetailPage','@PriorPages','@MorePages','Day','上一页','下一页',117)))
const closeSort=(x,y,W,H,vis='')=>act('CloseSort',x,y,W,H,'','Dismiss','',vis)
const sortMenu=layer(0,0,w,h,'@SortOpen',
    closeSort(0,0,w,282)+closeSort(0,282,821,520)+closeSort(1039,282,w-1039,520)+
    closeSort(0,802,w,h-802)+closeSort(821,750,218,52,'@SortReport')+
    box(821,228,218,49,'1F4946FF')+center(821,228,187,49,'@SortTitle',21,gold)+
    map([0,1,2,3,4],i=>box(1007+i*2,256-i*2,18-i*4,2,gold))+
    map([['@SortRoster',520],['@SortReport',468]],([vis,height])=>layer(816,282,228,533,vis,
        box(1,4,226,height+3,'070F1199')+box(5,0,218,height,'122726FF')+
        bar(5,0,218,gold)+bar(5,height-1,218,gold)+vert(5,0,height,'D5AC6777')+vert(222,0,height,'D5AC6777')))+
    list('SortOptions',821,282,218,520,act('Choose',0,0,218,52,
        box(2,2,214,48,'235953FF','@Active')+box(3,10,4,32,gold,'@Active')+
        center(10,0,198,52,'@Title',22,ivory)+bar(20,51,178,'DAB97832')),false,'YgmSortChoices'))
const main=layer(0,0,w,h,'@MainShown41',tools+filters+heading+groupList+rosterRows+serviceRows+indexFoot+bookPage+profile+noOne+detail,{IsEnabled:'@SortClosed'})

// Secondary volumes share the header, paper and tactile selection with the roster.
const archiveTabs=mast('军中档案')+
    map(['Comrades','Shrine','Corps','Annals'],(cmd,i)=>nav(cmd,705+173*i,22,164,58,
        ['同袍录','英烈祠','部曲','主角编年史'][i],['@AtFriends','@AtShrine','@AtCamp','@AtAnnals'][i],'@CanBrowseArchive'))+
    vert(1451,36,27,'E7CCA65C')+b('ArchiveBack',1549,23,204,55,'@ArchiveBack','Slate',22)
const index=layer(28,116,421,844,'',t(8,1,268,55,'@ArchiveLabel',25,ivory)+right(279,3,131,51,'@IndexCount',20,gold)+
    field(7,64,311,46,'@ArchiveQuery','@ArchiveHint',2,64,'@CanBrowseArchive',20,true)+
    b('ArchiveClear',323,64,89,46,'清空','Night',20,'@CanBrowseArchive')+
    list('ArchiveRows',3,127,411,640,widget(0,0,411,80,{},bar(12,79,389,'C6DEC61D')+active(411,80)+
        act('Choose',0,0,411,80,choiceMug(6,4,78)+t(95,6,201,37,'@Title',21,ivory)+
            right(296,6,104,37,'@Count',18,gold)+t(95,44,303,29,'@Subtitle',18,mist),'Night','','@PlainIndex')+
        act('Choose',0,0,333,80,choiceMug(4,4,73)+t(81,6,151,37,'@Title',21,ivory)+
            right(233,6,97,37,'@Count',18,gold)+t(81,44,251,29,'@Subtitle',18,mist),'Night','','@FriendShortcut')+
        b('Friend1',335,14,76,52,'军籍','Slate',19,'','@FriendShortcut')),false,'',{IsEnabled:'@CanBrowseArchive'})+
    center(9,301,387,128,'@ArchiveEmpty',22,mist,'@NoIndex')+
    layer(8,783,400,54,'@IndexPaged',pager(0,0,400,54,'IndexPrev','IndexNext','@IndexPage','@PriorIndex','@MoreIndex','Night','上一页','下一页',102)))
const paperTop=box(0,0,962,864,parchment)+wash('scroll',0,0,962,864)+
    layer(32,20,95,95,'@WithSeal',stamp(2,2,88,'@ArchiveStamp',40))+
    layer(26,12,118,105,'@WithPortrait',wash('portrait',0,4,118,99)+mug(0,2,118,102,'@WithPortrait',true,'@FrontPortrait'))+
    ink(154,11,698,61,'@LedgerName',36)+ink(155,73,709,42,'@LedgerSub',21,fade)+
    wash('knot',845,50,83,23)+bar(37,130,885,rule)+wash('lead',37,125,138,7)
const lines=layer(0,0,962,750,'@Illustrated',
    list('Metrics',39,146,884,105,widget(0,0,221,105,{},center(3,0,215,34,'@Title',20,fade)+
        center(5,35,211,60,'@Count','@MetricSize',pine)),true,'',{DoNotAcceptEvents:true})+
    bar(39,255,883,rule)+note(41,265,865,'@LedgerTag')+
    list('Stripes',40,321,880,412,widget(0,0,880,103,{},
        ink(11,4,216,45,'@Title',22,black,'Left','@HasLineNote')+ink(230,4,448,45,'@Subtitle',22,black,'Left','@HasLineNote')+
        right(689,4,181,45,'@Count',22,pine,'@HasLineNote')+
        ink(11,12,216,56,'@Title',22,black,'Left','@SimpleLine')+ink(230,12,448,56,'@Subtitle',22,black,'Left','@SimpleLine')+
        right(689,12,181,56,'@Count',22,pine,'@SimpleLine')+
        ink(11,47,858,37,'@Status',19,fade,'Left','@HasLineNote')+
        box(11,88,764,5,'92642A29','@Meter')+box(11,88,'@MeterWidth',5,'327264FF','@Filled')+
        box(11,88,'@MeterWidth',5,warm,'@LossMeter')+bar(2,102,876,'8C6D4A44')+
        act('Choose',0,0,880,92,bar(12,44,83,'2B73687F','@HasLineNote')+bar(12,59,83,'2B73687F','@SimpleLine')+
            ink(188,5,34,46,'〉',19,pine,'Right','@HasLineNote')+ink(188,12,34,56,'〉',19,pine,'Right','@SimpleLine'),'Day','','@CanVisitPerson')+
        layer(228,1,452,55,'@MultiFriends',map([1,2,3,4],(n,i)=>
            act('Friend'+n,113*i,0,111,54,bar(16,46,79,'2B73689A')+
                ink(0,0,111,49,'@Friend'+n,20,pine,'Center'),'Day','','@HasFriend'+n))))))
const annals=layer(0,0,962,749,'@Chronicle',
    layer(33,227,896,471,'@EmptyTimeline',center(6,39,884,78,'@LedgerTag',29,fade)+wash('mountains',110,151,676,300))+
    list('Stripes',38,153,885,580,widget(0,0,885,116,{},
        box(217,0,2,37,'A98D5FFF','@PrevStem')+box(217,37,2,79,'A98D5FFF','@Stem')+
        box(211,30,14,14,warm,'',{Rotation:45,PivotX:0.5,PivotY:0.5})+box(215,34,6,6,parchment,'',{Rotation:45,PivotX:0.5,PivotY:0.5})+
        right(0,9,195,54,'@Title',19,fade)+
        box(246,18,108,38,pine)+box(246,18,108,38,warm,'@Highlight')+box(246,18,108,38,'544B3CFF','@Somber')+
        center(247,17,106,40,'@Count',19,ivory)+ink(376,9,504,57,'@Subtitle',22)+
        ink(246,65,631,36,'@Status',19,fade)+bar(243,114,635,'90724E50')),false,'',{DoNotAcceptEvents:true}))
const pageText=layer(0,0,962,751,'@PlainPaper',
    t(56,163,848,563,'@PaperText',23,black,'Left','',textFace,true)+
    layer(57,591,846,72,'@Drafting',field(0,0,846,72,'@ArchiveDraft','填写部曲番号',3,8)))
const pageBottom=ink(44,744,873,42,'@LedgerFoot',19,fade)+bar(35,792,891,rule)+
    layer(37,798,448,54,'@HasSheets',pager(0,0,448,54,'LeafPrev','LeafNext','@LeafPage','@PriorLeaf','@MoreLeaf','Day','上一卷','下一卷',135))+
    b('ReadSheet',721,798,208,57,'@ReadLabel','Jade',21,'','@CanRead')
const archiveOps=layer(1444,114,333,847,'',
    t(13,1,305,52,'@TaskTitle',26,ivory)+bar(14,62,302,'E3BE7B88')+
    list('ArchiveActions',2,74,325,605,act('Choose',0,0,325,50,
        active(325,50)+wash('choice',0,1,325,48,'@Highlight')+box(0,10,4,37,gold,'@Highlight')+
        box(11,19,4,19,'D77858FF','@Somber')+t(26,0,234,50,'@Title',21,ivory)+right(242,0,64,50,'@Count',20,gold)+
        box(295,24,10,2,'D8B579FF','@ActionArrow',{PivotX:.5,PivotY:.5,Rotation:45})+box(295,31,10,2,'D8B579FF','@ActionArrow',{PivotX:.5,PivotY:.5,Rotation:-45})+bar(14,49,299,'D0C9A42A')))+
    bar(12,688,307)+t(14,702,303,137,'@ArchiveNote',19,mist,'Left','',textFace,true))
const archive=layer(0,0,w,h,'@ArchiveShown41',archiveTabs+index+layer(462,108,962,864,'',paperTop+lines+annals+pageText+pageBottom)+archiveOps)
const colorA='FFD18AFF',colorB='80D9C6FF'
const chartHeader=mast('主队战绩')+t(705,14,377,75,'@ChartTitle',29,ivory)+
    t(1101,25,264,49,'主队历次军报合计',20,mist)+b('Timeline',1374,23,174,55,'@Timeline','Night',22)+
    b('GraphBack',1568,23,185,55,'返回统计','Slate',22)
const measurements=map(['交战场次','累计斩敌','高阶斩杀 · 6 阶及以上','主队伤亡','名册参战'],(s,i)=>{
    const x=49+i*341
    return (i?vert(x,132,70):'')+center(x+7,117,327,40,s,20,mist)+
        center(x+6,158,329,55,['@ChartBattles','@ChartKills','@ChartElites','@ChartLosses','@ChartTroops'][i],32,gold)
})
const plotControls=bar(45,226,1710)+
    map(['ChartKills','ChartElite','ChartLosses','ChartFought'],(key,i)=>b(key,46+152*i,245,144,54,['击杀','高阶斩杀','伤亡','参战'][i],
        'Night',22,'','',['@ChartOne','@ChartTwo','@ChartThree','@ChartFour'][i],ivory))+
    box(731,271,27,4,colorA)+t(773,246,160,54,'@LegendA',22,colorA)+box(954,271,27,4,colorB,'@DualSeries')+
    t(996,246,156,54,'@LegendB',22,colorB,'Left','@DualSeries')+
    pager(1289,246,453,52,'Earlier','Later','@GraphRange','@Earlier','@Later','Night','较早','较近',126)
const guides=map(['@Tick4','@Tick3','@Tick2','@Tick1','0'],(v,i)=>
    right(45,312+i*96,129,38,v,21,mist)+bar(200,331+i*96,1468,i===4?'E6CD8CB1':'97B7AA51'))+
    right(37,735,139,37,'时段',19,mist)+right(37,772,139,32,'@LegendA',20,colorA,'@DualSeries')+
    right(37,789,139,32,'@LegendA',20,colorA,'@SingleSeries')+right(37,807,139,32,'@LegendB',20,colorB,'@DualSeries')+
    center(252,460,1296,90,'还没有主队军报，首战后开始绘制。',26,mist,'@NoPoints')
const points=list('Points',214,313,1440,540,widget(0,0,144,540,{ClipContents:false,MarginLeft:'@PaddingX',MarginRight:'@PaddingX'},
    box(1,3,142,532,'FFE4A717','@Active')+vert(72,18,384,'F8F1CC21')+
    box(72,'@TopA','@LengthA',4,colorA,'@Linked',{Rotation:'@AngleA',PivotX:0,PivotY:.5})+
    box(65,'@MarkerA',14,14,colorA,'@Known')+
    box(72,'@TopB','@LengthB',4,colorB,'@SecondLink',{Rotation:'@AngleB',PivotX:0,PivotY:.5})+
    box(65,'@MarkerB',14,14,colorB,'@SecondPoint',{Rotation:45,PivotX:.5,PivotY:.5})+
    b('Choose',5,419,134,41,'@Title','Night',20,'','','@Active',ivory)+
    center(0,'@ReadingY',144,32,'@Subtitle',23,colorA)+center(0,497,144,32,'@Status',23,colorB,'@Paired')),true,'YgmChart')
const plotFooter=bar(46,866,1708)+t(55,877,1093,43,'@FocusPeriod',23,ivory)+t(55,923,830,38,'@FocusValues',21,gold)+
    right(883,923,594,38,'@ChartHint',19,mist)+b('ReadBattle',1514,890,231,59,'查看这场军报','Jade',22,'','@HasBattle')
const graph=layer(0,0,w,h,'@GraphOpen',chartHeader+measurements+plotControls+guides+points+plotFooter)

// Keep the subject and their seal in view while turning through the registers.
// Confirmation replaces every navigation control, including the search field.
const hallHeader=mast('士兵名册')+layer(0,0,w,100,'@HallBrowse',
    field(1067,26,458,49,'@HallSearch','查找姓名、军籍号或条目',8,64,'',21,true)+
    b('HallClear',1536,25,100,52,'清空','Night',20)+vert(1667,36,27,'E7CCA65C')+
    act('HallClose',1703,20,64,62,wash('cross',9,9,45,45)+center(0,0,64,62,'×',34,gold,'@PlainArt')))
const hallSide=layer(31,119,410,840,'',
    wash('portrait',91,2,227,216)+mug(91,2,227,216,'@SubjectPortrait42',true,'@SubjectImage42')+
    title(91,2,227,216,'@HallStamp',58,gold,'Center','@SubjectSeal42')+
    title(12,217,386,72,'@HallSubject',36,ivory,'Center')+
    center(15,292,380,48,'@HallRole',21,mist)+bar(30,358,350,'DCBE805D')+
    center(12,375,386,48,'@SubjectCamp42',24,ivory)+center(12,425,386,46,'@HallDuty',23,gold)+
    center(12,477,386,45,'@SubjectMerit42',22,ivory)+center(12,531,386,49,'@HallTutor',21,mist)+
    b('SubjectCard42',32,601,184,58,'查看军籍','Slate',21,'','@MaySwitch42')+
    b('SwitchPerson42',229,601,149,58,'换人','Night',21,'','@MaySwitch42')+
    b('ChangeGear42',83,601,244,58,'点名赐装','Jade',22,'','@IsArmory42')+
    wash('mountains',8,681,390,154))
const hallLine=widget(0,0,1226,82,{},
    act('Choose',0,1,1226,79,box(7,36,8,8,pine,'@Active',{Rotation:45,PivotX:.5,PivotY:.5})+
        ink(35,2,335,75,'@Title',23)+right(1179,2,43,74,'〉',21,pine,'@Active')+hint42('ActionHint42'),'Day','@Active')+
    ink(385,3,570,75,'@Subtitle',21,fade)+
    right(969,3,203,75,'@Count',22,pine)+bar(1,81,1224,'95754E46'))
const hallList=layer(0,0,1314,864,'@HallBrowse',
    ink(48,82,1218,68,'@HallInfo',21,fade)+bar(44,155,1226,rule)+
    list('HallRows',44,156,1226,574,hallLine)+
    layer(48,226,1218,351,'@HallEmpty',center(5,46,1208,85,'没有相符的条目',28,fade)+
        b('HallClear',485,154,248,66,'清空搜索','Jade',22))+
    ink(47,736,1220,54,'@HallHint',20,fade)+bar(42,792,1230,rule)+
    b('HallBack',42,798,207,54,'@HallBack','Tan',22)+
    pager(817,797,455,56,'HallPrior','HallLater','@HallCount','@HallPrev','@HallNext','Day','上一页','下一页',130))
const silverTier43=(tier,x,amount)=>{
    const key='Silver'+tier, chosen='@'+key+'43'
    return act(key+'43',x,0,336,146,
        box(0,0,336,146,'1F564715',chosen)+bar(18,73,300,rule)+
        title(5,5,326,65,amount+' 钱',34,black,'Center')+
        center(5,78,326,55,'@'+key+'Effect43',22,pine)+
        box(6,141,324,4,warm,chosen)+box(21,32,11,11,warm,chosen,{Rotation:45,PivotX:.5,PivotY:.5}),'Tan')
}
const hallAsk=layer(0,0,1314,864,'@HallAsk',
    ink(119,131,1076,275,'@HallInfo',26)+
    layer(118,437,1078,80,'@HallEdit',field(0,0,1078,80,'@HallAnswer','在此填写',9,80,'',24))+
    layer(119,350,1076,146,'@HallSilver43',silverTier43('Small',0,100)+
        silverTier43('Medium',370,300)+silverTier43('Large',740,600))+
    center(120,539,1074,85,'@HallHint',22,fade)+bar(113,651,1088,rule)+
    b('HallBack',369,692,252,76,'@HallBack','Tan',25)+b('HallYes',693,692,252,76,'确认','Edict',25,'@SilverReady43'))
const hall=layer(0,0,w,h,'@HallShown41',hallHeader+hallSide+
    layer(460,108,1314,864,'',box(0,0,1314,864,parchment)+wash('scroll',0,0,1314,864)+
        stamp(39,15,58,'令',32)+ink(124,11,994,63,'@HallTitle',35)+
        wash('knot',1161,34,95,25)+wash('lead',40,77,199,6)+hallList+hallAsk))

// Military appointments. Posting a direct order always requires the button at
// the right edge. The names themselves never execute irreversible actions.
const paper41=(W,H)=>box(0,0,W,H,parchment)+wash('scroll',0,0,W,H)
const portrait41=(x,y,S,paper=false)=>layer(x,y,S,S,'',wash('portrait',0,0,S,S)+
    mug(0,0,S,S,'@HasPortrait')+center(0,0,S,S,'@Mark',S>80?28:24,paper?pine:gold,'@HasMark'))
const generals42=layer(0,0,w,h,'@GeneralOpen42',
    stamp(32,23,56,'录',32)+title(107,16,279,69,'武将名录',39,ivory)+
    t(396,18,202,65,'@GeneralCount42',23,gold)+field(647,23,581,55,'@GeneralSearch42','搜姓名、部曲或驻地',12,64,'',22,true)+
    b('GeneralClear42',1232,22,104,56,'清空','Night',21)+b('GeneralBack42',1575,20,190,60,'返回名册','Slate',22)+
    list('GeneralTabs42',30,129,290,588,act('Choose',0,0,290,84,active(290,84)+
        bar(10,83,260,'D6DEC920')+t(35,0,129,83,'@Title',24,ivory)+right(171,0,86,83,'@Count',22,gold)))+
    vert(335,139,808)+
    list('GeneralRows42',354,124,684,744,act('Choose',0,0,684,93,active(684,93)+
        bar(9,92,660,'D6DEC920')+portrait41(8,3,86)+title(115,4,310,45,'@Title',26,ivory)+
        t(115,48,427,36,'@Subtitle',20,mist)+t(436,4,123,45,'@Status',20,gold)+right(567,4,92,45,'@Count',22,gold)),false,'YgmGeneralRows')+
    layer(491,897,423,57,'',pager(0,0,423,57,'GeneralPrev42','GeneralNext42','@GeneralPage42','@GeneralCanPrev42','@GeneralCanNext42'))+
    bookPage+layer(1066,108,708,864,'@GeneralHasCard42',
        wash('portrait',14,13,226,216)+mug(23,9,221,224,'@GeneralHasImage42',true,'@GeneralImage42')+
        title(265,22,403,76,'@GeneralName42',36,black)+ink(266,100,393,52,'@GeneralRole42',24,pine)+
        ink(265,152,424,53,'@GeneralStats42',21,fade)+bar(31,233,645,rule)+wash('lead',31,231,175,5)+
        map([['行踪','Place'],['部曲','Camp'],['随军','Service']],([caption,key],i)=>
            ink(52,243+62*i,105,61,caption,21,fade)+ink(164,243+62*i,508,61,'@General'+key+'42',21,black))+
        bar(32,436,644,rule)+list('GeneralSkills42',35,450,638,300,widget(0,0,638,50,{},
            ink(17,0,141,49,'@Title',21,fade)+right(168,0,99,49,'@Count',24,pine)+vert(319,9,31,rule)+
            ink(370,0,141,49,'@Subtitle',21,fade)+right(515,0,99,49,'@Status',24,pine)))+
        bar(31,764,645,rule)+b('GeneralRecord42',42,781,222,62,'查看军籍','Tan',22,'','@GeneralHasRecord42')+
        b('OfficerRoll50',272,781,154,62,'领兵录','Tan',22)+
        b('GeneralCamp42',443,781,219,62,'前往部曲','Jade',23,'','@GeneralHasCamp42'))+
    layer(1066,108,708,864,'@GeneralMissing42',wash('mountains',16,491,676,329)+title(35,292,638,89,'未寻得此人',31,fade,'Center')))
const dutyHeader=stamp(30,23,56,'令',34)+title(101,16,205,66,'军职任免',40,ivory)+vert(310,28,45)+
    title(330,15,245,67,'@DutyCamp',28,gold,'Left','@DutySingle')+
    act('DutySwitch',324,20,261,60,t(8,0,184,60,'@DutyCamp',23,ivory)+right(193,0,61,60,'换营',18,gold),'Slate','','@DutyCanSwitch')+
    t(595,20,528,59,'@DutySummary',20,ivory)+
    b('DutyAuto',1132,20,163,61,'@DutyAutoLabel','Slate',21,'','@DutyCanAuto')+
    b('DutyTeams',1306,20,130,61,'分伍','Night',22,'','','@SquadMode42')+
    b('DutyGuide',1443,22,142,57,'领兵录','Night',21)+vert(1596,35,28)+b('DutyBack',1610,22,157,57,'@DutyBack','Slate',21)
const dutyIndex=map(['All','Files','Tens','Fifties','Hundreds','Generals'],(cmd,i)=>
    b('Duty'+cmd,29+100*i,120,99,54,['全部','伍长','什长','屯长','队率','将领'][i],'Night',22,'','','@Duty'+cmd))+
    field(32,192,365,51,'@DutySearch','@TeamSearch42',9,64,'',21,true)+b('DutyClear',402,191,77,52,'清空','Night',19)+
    b('DutyVacancies',485,191,141,52,'只看空缺','Slate',20,'','@DutyRanks42','@DutyVacancies')+bar(32,267,590)+
    list('DutyPosts',29,273,600,609,act('Choose',0,0,600,87,
        active(600,87)+bar(10,86,577,'C6DEC61F')+
        map(['First','Second','Third'],(s,i)=>vert(11+13*i,0,44,'CDA66299','@Tree'+s+'42')+bar(11+13*i,44,13,'CDA66299','@Tree'+s+'42'))+
        title(54,4,159,46,'@Title',25,ivory,'Left','@TreeUnit42')+t(55,47,125,32,'@Count',18,gold,'Left','@TreeUnit42')+
        title(26,0,168,85,'@Title',26,gold,'Left','@TreeRoot42')+
        portrait41(207,7,72)+t(294,4,196,44,'@Subtitle',24,ivory)+t(295,46,201,32,'@DutyLocation',18,mist)+
        right(501,0,79,85,'@Status',19,gold,'@DutyVacant')+right(501,0,79,85,'@Status',19,mist,'@DutyOccupied')+hint42('DutyPostHint42')),false,'YgmDutySlots')+
    layer(121,898,410,59,'@DutyMorePosts',pager(0,0,410,59,'DutyLeftPrev','DutyLeftNext','@DutyLeftPage','@DutyLeftPrevious','@DutyLeftNext'))
const dutyManage=layer(0,0,1124,864,'@DutyManage',
    wash('portrait',34,15,142,142,'@DutyHasChief')+mug(34,15,142,142,'@DutyHasImage42',true,'@DutyAvatar42')+
    center(34,15,142,142,'@DutyPersonMark42',39,black,'@DutyFallback42')+
    layer(67,49,76,76,'@DutyNeedsChief',stamp(0,0,76,'令',38))+
    title(197,10,355,73,'@DutyPostName',32,black)+
    ink(560,16,350,65,'@DutyDescription',21,fade)+b('DutySection',928,22,157,50,'所部名册','Day',20,'','@DutyMilitary')+
    wash('lead',197,84,253,5)+bar(197,86,888,rule)+
    layer(197,91,239,67,'@DutyNeedsChief',title(0,0,239,67,'@DutyStandings42',27,pine))+
    act('FieldRecord50',197,91,239,67,title(1,0,233,64,'@DutyStandings42',26,pine)+bar(1,56,87,rule),'Day','','@DutyHasChief')+
    ink(446,92,322,67,'@DutyCurrentInfo',19,black)+
    b('DutyArt50',771,98,151,54,'@DutyArt50','Jade',20,'','@DutyHasChief')+
    b('DutyRemove',936,99,139,53,'卸任','Tan',20,'','@DutyHasChief','',warm)+
    bar(36,166,1049,rule)+
    ink(45,179,249,51,'@DutyCount',23,black)+layer(332,175,434,57,'@DutyMilitary',
        right(0,0,107,57,'筛选',18,fade)+map(['Role','Rank','Culture','Name'],(cmd,i)=>
            b('Duty'+cmd,117+79*i,4,75,49,['类别','阶数','文化','名称'][i],'Tan',19)))+
    layer(316,175,452,57,'@DutyGeneral',
        map(['Every','Family','Raised'],(cmd,i)=>act('Duty'+cmd,143*i,3,137,51,
            bar(17,47,103,warm,'@Duty'+cmd)+center(0,0,137,51,['全部人选','主公与家将','册封同伴'][i],20,pine),'Tan')))+
    layer(785,176,302,55,'@DutyMorePeople',pager(0,0,302,55,'DutyRightPrev','DutyRightNext','@DutyRightPage','@DutyRightPrevious','@DutyRightNext','Day'))+
    bar(36,238,1049,rule)+list('DutyPeople',35,241,1051,528,widget(0,0,1051,88,{},
        bar(0,87,1051,'997F503D')+act('DutyRead',0,0,392,86,portrait41(1,4,78,true)+
        ink(95,3,206,42,'@Title',25,black)+ink(96,44,295,36,'@Subtitle',18,fade)+bar(95,41,57,rule,'@DutyCanRead'),'Day')+
        layer(308,9,39,33,'@DutyMarked',box(0,0,39,33,pine)+center(0,0,39,33,'@DutyBadge',19,ivory))+
        ink(413,2,220,45,'@Status',20,pine)+ink(413,44,220,36,'@DutyLocation',18,fade)+
        right(635,0,113,85,'@DutyBattles',22,fade)+right(754,0,128,85,'@DutyKills',23,warm)+
        act('Choose',909,14,136,59,center(0,0,136,59,'@Count',22,ivory)+hint42('DutyPersonHint42'),'Jade')))+
    center(62,396,1000,73,'@DutyEmptyText',23,fade,'@DutyNoApplicants'))
const team42=layer(0,0,1124,864,'@DutyTeams42',
    stamp(35,25,66,'伍',36)+title(124,17,294,79,'@TeamTitle42',37,black)+
    ink(421,19,285,77,'@TeamChief42',23,pine)+right(708,19,167,77,'@TeamStrength42',22,fade)+
    b('TeamAdd42',920,26,159,61,'调入','Jade',22,'','@TeamCanAdd42')+
    bar(36,115,1049,rule)+wash('lead',36,113,264,5)+
    map([[145,243,'姓名  ·  兵种'],[421,190,'职务  ·  籍贯'],[648,102,'参战'],[793,100,'斩敌']],([x,W,v])=>ink(x,129,W,52,v,19,fade))+
    list('DutyPeople',36,183,1050,565,widget(0,0,1050,113,{},
        bar(0,0,1049,'98734155')+act('DutyRead',0,3,385,106,portrait41(0,5,96,true)+
        title(109,7,254,47,'@Title',26,black)+ink(110,56,272,39,'@Subtitle',19,fade),'Day')+
        ink(385,12,197,43,'@DutyLocation',22,pine)+ink(386,57,194,41,'@Status',19,fade)+
        ink(612,3,130,104,'@DutyBattles',22,black)+ink(757,3,128,104,'@DutyKills',23,warm)+
        act('Choose',900,26,139,59,center(0,0,139,59,'@Count',22,pine)+hint42('DutySeatHint42'),'Tan','','@TeamSwap42')+
        center(900,26,139,59,'@Count',20,fade,'@TeamLocked42'))))
const dutyNotFound=layer(0,0,1124,864,'@DutyMissing',wash('mountains',27,456,1068,377)+
    title(54,226,1016,83,'@DutyMissingText',35,black,'Center')+wash('knot',500,328,122,32)+
    b('DutyBuild',436,396,252,74,'新建部曲','Jade',24,'','@DutyNoCamp')+
    b('DutyBuild',436,396,252,74,'查看部曲','Jade',24,'','@DutyCampSet'))
const dutyPreview=layer(0,0,w,h,'@DutyPlan',
    stamp(33,22,57,'令',33)+title(111,13,604,73,'@DutyPlanTitle',34,ivory)+right(730,17,1025,67,'@DutyPlanInfo',22,gold)+
    b('DutyProposed',40,116,239,58,'@DutyRecommend','Night',22,'','','@DutyProposed')+
    b('DutySoldiers',296,116,239,58,'@DutyRecruits','Night',22,'','','@DutySoldiers')+
    layer(1390,114,369,61,'@DutyMorePeople',pager(0,0,369,61,'DutyRightPrev','DutyRightNext','@DutyRightPage','@DutyRightPrevious','@DutyRightNext'))+
    layer(30,190,1740,678,'',paper41(1740,678)+
        list('DutyPeople',37,16,1666,644,widget(0,0,1666,92,{},
            bar(0,91,1666,'997F5044')+title(19,0,328,91,'@Count',26,pine)+portrait41(357,6,77,true)+
            ink(464,1,380,47,'@Title',26,black)+ink(466,47,380,39,'@Subtitle',19,fade)+
            ink(865,0,253,91,'@Status',21,black)+ink(1127,0,213,91,'@DutyLocation',20,fade)+
            right(1346,0,133,91,'@DutyBattles',23,pine)+right(1496,0,150,91,'@DutyKills',23,warm)))+
        center(20,205,1700,118,'暂无人选',28,fade,'@DutyPlanEmpty'))+
    b('DutyBack',1027,892,174,65,'取消','Night',23)+b('DutyOnly',1224,892,206,65,'仅补员','Slate',22,'','@DutyOnly')+
    b('DutyConfirm',1459,887,285,75,'@DutyConfirm','Jade',25,'@DutyPlanReady'))
const duty41=layer(0,0,w,h,'@DutyShown41',layer(0,0,w,h,'@DutyDesk',dutyHeader+dutyIndex+
    layer(650,108,1124,864,'',paper41(1124,864)+dutyManage+team42+dutyNotFound+
        bar(35,776,1051,rule)+ink(45,786,871,59,'@DutyStatus',19,pine)+
        b('DutyCatchup50',923,789,161,53,'补定专精','Jade',21,'','@DutyCatchup50')+
        b('DutyUndo',945,789,138,53,'撤销','Tan',21,'','@DutyUndo')))+dutyPreview)
// Same reading order as the roster. Only display inert dossier details, plus
// its working history pager. A preview must never start another unrelated task.
const pickCard=profileHead+ink(197,50,473,40,'@Unit',23,pine)+
    statsBand(153,['在册天数','累计击杀','高阶斩杀'],['@Days','@Kills','@EliteKills'])+
    note(37,254,149,'行伍纪略')+ink(195,255,470,45,'@Enlisted',18,fade)+
    t(38,305,632,91,'@Summary43','@SummarySize43',black,'Left','',textFace,true)+
    ink(38,402,635,51,'@Joined',19,fade)+bar(34,456,640,rule)+
    note(37,470,322,'@HistoryTitle')+pager(373,470,299,46,'Newer','Older','@HistoryPage','@CanNewer','@CanOlder','Day','较近','更早',89)+
    list('HistoryRows',36,523,636,300,widget(0,0,636,60,{},bar(4,59,628,'8D6C443D')+
        entryTag+ink(69,0,191,58,'@Title',18,fade,'Left','@Dated')+
        ink(264,0,370,58,'@HistoryLine','@HistorySize',black,'Left','@Dated')+
        ink(65,0,570,58,'@HistoryLine','@HistorySize',black,'Left','@Undated')),false,'',{DoNotAcceptEvents:true})
const pick41=layer(0,0,w,h,'@PickOpen',
    stamp(32,23,56,'选',32)+title(103,16,582,69,'@PickTitle',32,ivory)+
    field(697,24,502,53,'@PickSearch','搜姓名、兵种、军籍或已选',10,64,'',20,true)+
    b('PickClear',1203,24,92,53,'清空','Night',20)+vert(1318,37,28)+
    b('PickCancel',1348,21,131,60,'取消','Night',23)+b('PickAccept',1495,16,277,70,'@PickAcceptLabel','Jade',24,'@PickCanAccept')+
    map(['Role','Rank','Culture','Name'],(cmd,i)=>b('Pick'+cmd,29+87*i,118,86,55,['类别','阶数','文化','名称'][i],'Night',22,'','','@Pick'+cmd))+
    bar(33,184,341)+vert(390,130,819)+t(418,118,403,55,'@PickSummary',22,ivory)+
    dir41('PickReverse',851,121,'@PickUp','@PickDown')+vert(938,131,28)+act('PickSort',943,119,98,53,center(1,0,68,53,'@PickSortLabel',20,gold)+
        map([0,1,2,3,4],i=>box(70+i*2,23+i*2,18-i*4,2,gold)),'Slate')+bar(409,184,630)+
    list('PickGroups',29,195,350,658,act('Choose',0,0,350,94,
        active(350,94)+bar(12,93,332,'C6DEC61D')+portrait41(7,7,80)+
        t(99,6,246,48,'@Title','@RowSize',ivory)+t(99,54,237,33,'@Count',19,mist)),false,'YgmPickGroups')+
    list('PickRows',404,195,642,656,act('Choose',0,0,642,82,active(642,82)+
        bar(11,81,619,'C6DEC61D')+portrait41(9,1,80)+
        t(107,3,238,41,'@Title',24,ivory)+t(107,42,335,35,'@RankLine',19,mist)+
        t(350,3,142,41,'@BannerTitle',18,gold)+right(500,3,124,40,'@Count',21,gold)+right(448,42,176,35,'@Status',18,mist)+
        layer(65,49,30,29,'@SelectedTroop',box(0,0,30,29,pine)+center(0,0,30,29,'选',18,ivory))),false,'YgmPickRows')+
    center(415,405,625,82,'暂无合适人选',26,mist,'@PickEmpty')+
    pager(37,867,332,54,'PickGroupPrev','PickGroupNext','@PickGroupPage','@PickGroupPrev','@PickGroupNext')+
    pager(407,867,305,54,'PickPrev','PickNext','@PickPage','@PickPrev','@PickNext')+
    b('PickShortcut',749,867,288,54,'@PickShortcutLabel','Slate',20,'','@PickShortcut')+
    b('PickAll',731,867,158,54,'全选筛中','Slate',20,'','@PickMulti')+b('PickNone',895,867,148,54,'清空已选','Night',20,'@PickCanAccept','@PickMulti')+
    act('PickReset42',27,927,354,48,center(2,0,315,48,'@PickFilters42',18,gold)+center(317,0,35,48,'×',23,gold),'Slate','','@PickFiltered42')+
    t(409,928,637,46,'@PickInfo',20,gold)+bookPage+
    layer(1066,108,708,864,'@PickHasCard',src('PickCard',708,864,pickCard))+
    layer(1066,108,708,864,'@PickEmpty',wash('mountains',17,550,674,284)+wash('knot',299,318,110,32)+
        center(45,216,618,81,'暂无军籍',36,black)+center(45,378,618,86,'@PickEmptyText42',22,fade)),{IsEnabled:'@PickOrderClosed'})
const pickOrder41=layer(0,0,w,h,'@PickOrderOpen',
    act('PickSort',0,0,w,181,'','Dismiss')+act('PickSort',0,181,873,224,'','Dismiss')+
    act('PickSort',1041,181,w-1041,224,'','Dismiss')+act('PickSort',0,405,w,h-405,'','Dismiss')+
    box(868,177,177,232,'101F20FF')+bar(869,178,175,gold)+bar(869,407,175,gold)+
    map(['Original','Combat','Kills','Number'],(key,i)=>b('Pick'+key,873,181+56*i,168,56,['原序','战历','击杀','军籍'][i],'Slate',21)))

// The two vertical slot lists share the geometry used by KitGesture41.
// Only an issued receipt can return a physical object to the inventory.
const item41=(x,y,W,H,id='@PortraitId',vis='@HasPortrait')=>tag('ImageIdentifierWidget',{...geo(x,y,W,H),TextureProviderName:'ItemImageTextureProvider',ImageId:id,HideWhenNull:true,IsVisible:vis,DoNotAcceptEvents:true})
const armorSlots=(key,x,n)=>list(key,x,182,211,n*129,widget(0,0,211,129,{},
    act('Choose',0,0,211,120,box(1,1,209,118,'0917178E')+active(211,120)+bar(1,0,209,'D9AE688C')+
        bar(1,119,209,'D9AE685D')+vert(0,0,119)+vert(210,0,119)+
        t(10,3,109,30,'@Title',18,gold)+right(121,3,77,30,'@Status',18,'A7D9C1FF')+
        item41(42,22,128,67)+title(47,22,117,66,'@Mark',34,'BAA57A8B','Center','@HasMark')+
        center(4,85,203,32,'@Subtitle',18,ivory),'Slate')))
const figure41=layer(280,121,462,686,'',src('ArmorFigure',462,686,
    tag('CharacterTableauWidget',{...geo(0,0,462,686),CharStringId:'@CharStringId',EquipmentCode:'@EquipmentCode',
        BodyProperties:'@BodyProperties',IsFemale:'@IsFemale',Race:'@Race',StanceIndex:'@StanceIndex',
        ArmorColor1:'@ArmorColor1',ArmorColor2:'@ArmorColor2',MountCreationKey:'@MountCreationKey',
        DoNotUseCustomScale:true,DoNotAcceptEvents:true,IsVisible:'@IsTableauEnabled',IsTableauEnabled:'@IsTableauEnabled'})))+
    layer(281,222,466,427,'@KitNoFigure',wash('portrait',66,2,334,301)+title(68,9,330,254,'@KitInitial',104,gold,'Center')+
        center(16,335,434,61,'@KitPersonInfo',20,mist))
const kit41=layer(0,0,w,h,'@KitOpen41',
    stamp(38,22,55,'甲',33)+title(109,12,469,76,'@KitTitle',34,ivory)+t(602,17,404,67,'@KitPersonInfo',20,gold)+
    title(1055,13,233,74,'部队背包',32,ivory)+t(1290,16,148,70,'@KitNumber',20,mist)+b('ChangeGear42',1443,22,128,56,'换人','Night',21,'','@KitIdle')+
    b('HallBack',1589,22,160,56,'@HallBack','Slate',22)+
    wash('ridge',267,664,485,95)+vert(1007,136,814)+
    title(45,115,211,59,'甲胄',26,gold,'Center')+title(766,115,211,59,'兵器',26,gold,'Center')+
    armorSlots('KitBody41',45,5)+armorSlots('KitWeapons41',766,4)+figure41+
    b('KitName42',766,727,211,65,'兵甲赐名','Jade',22,'','@KitMayName42')+
    bar(45,842,931,'CEA97182')+
    layer(44,852,937,118,'@KitIdle',t(3,2,928,56,'@KitNote',20,ivory))+
    layer(44,852,937,118,'@KitReady',t(4,2,594,48,'@KitDeal',22,gold)+t(4,53,603,60,'@KitDetail',18,mist)+
        b('KitCancel',613,25,119,63,'取消','Night',21)+b('KitGive',747,20,184,73,'@KitAction','Jade',23))+
    map(['All','Offense','Defense'],(v,i)=>b('Kit'+v,1036+93*i,119,92,53,['全部','兵器','甲胄'][i],'Night',21,'','','@Kit'+v))+
    field(1323,119,348,53,'@KitSearch','搜装备名或栏位',11,60,'',20,true)+b('KitClear',1673,120,86,52,'清空','Night',19)+
    bar(1043,182,705)+center(1042,188,154,47,'外观',20,mist)+t(1211,188,297,47,'名称',20,mist)+
    center(1538,188,119,47,'部位',20,mist)+right(1668,188,69,47,'数量',20,mist)+bar(1043,236,705,'E1BC7B8A')+
    list('KitBag41',1042,239,706,632,act('Choose',0,0,706,79,active(706,79)+
        box(4,3,142,72,'070E12A3')+item41(5,5,140,69)+title(2,0,146,77,'@Mark',32,gold,'Center','@HasMark')+
        t(168,1,326,76,'@Title',20,ivory)+center(499,1,112,76,'@Subtitle',19,mist)+right(621,1,72,76,'@Count',20,gold)+
        bar(2,78,700,'C6DEC629')),false,'YgmKitBag')+
    layer(1048,353,698,227,'@KitNothing',title(0,22,698,74,'暂无可赐兵甲',31,ivory,'Center')+
        wash('knot',296,107,105,27))+
    pager(1198,899,409,59,'KitPrev','KitNext','@KitPage','@KitPrev','@KitNext')+
    layer('@KitX','@KitY',96,62,'@KitDragging',box(0,0,96,62,'163830E9')+
        bar(0,0,96,gold)+bar(0,61,96,gold)+item41(2,2,92,58,'@KitIcon',''),{DoNotAcceptEvents:true,DoNotPassEventsToChildren:true}))

const base=box(0,0,w,h,'192727FF')+wash('silk',0,0,w,h)+wash('ridge',0,0,w,104)+bar(20,101,1760,'B18A4DBC')+
    bar(20,104,1760,'B18A4D4A')
const frame=box(0,0,w,1,'C4A369E5')+box(0,h-1,w,1,'C4A369E5')+vert(0,1,h-2,'C4A369E5')+vert(w-1,1,h-2,'C4A369E5')+
    map([0,1,2,3],i=>box(i%2?w-41:6,i>=2?h-7:6,35,1,gold)+box(i%2?w-7:6,i>=2?h-41:6,1,35,gold))
const jump=layer(0,0,w,h,'@JumpOpen',box(0,0,w,h,'030C10A8')+
    act('JumpCancel',0,0,w,326,'','Dismiss')+act('JumpCancel',0,670,w,h-670,'','Dismiss')+
    act('JumpCancel',0,326,619,344,'','Dismiss')+act('JumpCancel',1181,326,w-1181,344,'','Dismiss')+
    widget(619,326,562,344,{},box(0,0,562,344,'A08A5DFF')+box(2,2,558,340,'132927FF')+
        title(35,13,390,58,'@JumpTitle',27)+b('JumpCancel',431,14,103,53,'取消','Night',21)+
        bar(30,74,502,'CDB88570')+t(39,83,490,45,'@JumpHint',21,mist)+
        field(38,138,289,58,'@JumpInput','输入页码',7,8,'',24,true)+b('JumpGo',342,137,183,60,'前往','Jade',24)+
        bar(30,226,502,'CDB88570')+map(['First','Behind','Ahead','Last'],(cmd,i)=>
            b('Jump'+cmd,36+124*i,252,118,55,['首页','前十页','后十页','末页'][i],'Slate',21))))
const tools43={w,h,tag,geo,layer,t,title,ink,center,right,b,stamp,bar,vert,box,wash,mug,list,widget,ivory,mist,gold,pine,warm,black,fade,rule,parchment,act,field,pager,map,active}
const stats43=attributes43(tools43),story43=campaign43(tools43)
const sheet=widget(0,0,w,h,{Id:'RosterSheet',HorizontalAlignment:'Center',VerticalAlignment:'Center'},base+
    layer(0,0,w,h,'@Under50',main+archive+graph+hall+generals42+duty41+kit41+stats43+story43+sortMenu+jump)+
    officers50(tools43)+pick41+pickOrder41+frame)
const out=tag('Widget',{WidthSizePolicy:'StretchToParent',HeightSizePolicy:'StretchToParent',Sprite:'BlankWhiteSquare_9',Color:'#070D10CD'},sheet)
function pretty(s) {
    let n=0
    return '<?xml version="1.0" encoding="utf-8"?>\n'+s.replace(/></g,'>\n<').split('\n').map(a=>{
        if(a.startsWith('</'))n--
        const line='  '.repeat(n)+a
        if(!a.startsWith('</')&&!a.endsWith('/>'))n++
        return line
    }).join('\n')+'\n'
}
const fills={
    Dismiss:['00000000','00000000','00000000','00000000'],
    Night:['FBDA9000','EBC28024','ECC78A40','0E171737'],
    Slate:['6FA79535','81B8A859','86BFAB70','0C191BA5'],
    Day:['712C1000','885A251C','885A2539','98744D13'],
    Tan:['9367341B','93673433','93673454','98744D13'],
    Edict:['90372300','AB452F00','78291600','735A4200'],
    Jade:['204F4900','2F6A5A00','183A3500','56605A00'],
    Writing:['87562218','87562223','87562228','8756220C'],
    Field:['0D191AF4','17211EEF','142523F4','15201DF4']
}
const brushes=Object.entries(fills).map(([name,f])=>{
    const painted=['Edict','Jade'].includes(name)
    const spr=name==='Jade'?'ygm28_action':'ygm28_edict'
    const layers=tag('BrushLayer',{Name:'Base',Sprite:'BlankWhiteSquare_9',Color:'#'+f[0]})+
        (painted?tag('BrushLayer',{Name:'Bristle',Sprite:spr}):'')
    const styles=map(['Default','Hovered','Pressed','Disabled','Selected'],(state,i)=>tag('Style',{Name:state},
        tag('BrushLayer',{Name:'Base',Color:'#'+f[i===4?1:i]})+
        (painted?tag('BrushLayer',{Name:'Bristle',ColorFactor:[1,1.3,.77,.52,1.16][i]}):''),''))
    return tag('Brush',{Name:'YGM28.'+name},'<Layers>'+layers+'</Layers><Styles>'+styles+'</Styles>','')
}).join('')
const pen=tag('Brush',{Name:'YGM28.Pen',Font:'simkai',TextHorizontalAlignment:'Left',TextVerticalAlignment:'Center'},
    '<Styles>'+map(['Default','Hovered','Pressed','Selected','Disabled'],name=>
        tag('Style',{Name:name,FontSize:22,FontColor:'#202E29FF',TextOutlineAmount:0,TextGlowRadius:0,TextBlur:0}))+'</Styles>','')
const label=tag('Brush',{Name:'YGM28.Caption',Font:'simkai',TextHorizontalAlignment:'Center',TextVerticalAlignment:'Center'},
    '<Styles>'+map(['Default','Hovered','Pressed','Selected','Disabled'],(name,i)=>
        tag('Style',{Name:name,FontSize:21,FontColor:'#FFEED3FF',TextOutlineAmount:0,TextGlowRadius:0,TextBlur:0,TextAlphaFactor:i===4?.48:1}))+'</Styles>','')
fs.mkdirSync(path.join(gui,'Brushes'),{recursive:true})
fs.writeFileSync(path.join(gui,'Brushes','YiGuMusterFolio.xml'),pretty('<Brushes>'+brushes+label+pen+'</Brushes>'))
fs.writeFileSync(path.join(gui,'Prefabs','YiGuMusterRoster.xml'),pretty('<Prefab><Window>'+out+'</Window></Prefab>'))
