// A narrow command banner opposite a single sheet. The same inner margin,
// portrait crop and seal are used in a dispatch, an appointment and a camp.
export default function officers50({w,h,tag,geo,layer,t,title,ink,center,right,b,stamp,bar,vert,box,wash,mug,list,widget,
    ivory,mist,gold,pine,warm,black,fade,rule,parchment,act,field,pager,map}) {
    // Silk standards for a company, a bronze seal for a battle order. The
    // stamp for a missing portrait remains distinct from either of these.
    const diamond=(x,y,s,c)=>box(x,y,s,s,c,'',{PivotX:.5,PivotY:.5,Rotation:45})
    const banner=layer(103,6,285,246,'@CampFlank50',
        box(59,19,167,184,'122B2AFF')+box(63,21,159,181,'BD9D61FF')+
        box(67,21,151,176,'1C514AFF')+box(72,20,141,174,'1A403BFF')+
        box(79,21,127,174,'205249FF')+box(89,20,106,174,'204941FF')+
        box(59,200,167,5,'D4B274FF')+box(53,205,179,6,'745534FF')+
        map([66,100,134,168,202],x=>box(x,211,14,22,'A44E2CFF')+box(x+4,213,3,24,'D59755FF'))+
        box(29,17,227,7,'87613EFF')+box(20,14,245,6,'CAA668FF')+bar(20,13,245,'F8DEA1FF')+
        diamond(14,11,12,gold)+diamond(258,11,12,gold)+
        diamond(91,56,103,'E3CC8D68')+diamond(93,58,99,'195049FF')+
        title(77,47,131,121,'@Stamp50',64,ivory,'Center'))
    const seal=layer(116,9,260,244,'@BattleFlank50',
        wash('medallion',6,0,248,235)+diamond(58,44,144,'977344FF')+diamond(62,48,136,'402B20FF')+
        diamond(68,54,124,'C49A63FF')+diamond(70,56,120,'723420FF')+
        wash('seal',65,50,130,130)+title(70,50,120,124,'令',55,ivory,'Center')+
        box(11,115,29,3,gold)+box(221,115,29,3,gold))
    const side=layer(24,113,491,856,'',
        wash('mountains',2,700,487,149)+banner+seal+
        layer(91,8,309,251,'@OfficerPortrait50',wash('portrait',15,0,279,251)+mug(22,1,265,246,'',true,'@Image50'))+
        layer(119,3,253,249,'@PersonalSeal50',
            box(42,13,169,204,'461D17FF')+box(48,17,157,196,'893325FF')+box(54,22,145,186,'64261BFF')+
            box(61,27,131,176,'863322FF')+wash('seal',54,51,145,145)+
            title(55,48,143,149,'@Stamp50',61,ivory,'Center')+
            bar(15,9,223,'DBBD7AFF')+box(15,11,223,5,'AC8653FF')+wash('gold',34,11,185,4)+
            box(38,5,10,13,gold)+box(205,5,10,13,gold)+wash('knot',78,220,98,23))+
        title(14,257,463,72,'@Name50',41,ivory,'Center')+
        center(9,334,473,47,'@Caption50',21,mist)+
        title(10,389,471,56,'@Distinction50',28,gold,'Center')+bar(36,463,419,'C89A625C')+
        layer(3,474,485,112,'@HasTraits50',
            list('Talents50',0,0,485,112,widget(0,0,97,112,{},
                center(1,4,95,45,'@Title',20,mist)+center(1,49,95,56,'@Count',33,ivory)),true))+
        layer(26,490,439,75,'@NoTraits50',wash('knot',163,20,113,28))+
        title(10,588,471,55,'@Explanation50',23,gold,'Center')+
        center(14,650,463,96,'@Aside50',22,ivory))
    const letter=layer(0,0,1248,690,'@Leaf53',
        bar(70,43,1108,rule)+bar(70,49,1108,rule)+
        stamp(76,78,77,'@SealText53',38)+title(183,72,627,87,'@LetterHead53',40,black)+
        right(809,81,354,70,'@LetterDate53',21,fade)+
        bar(77,183,1090,rule)+
        map(['@FirstMetric53','@SecondMetric53','@ThirdMetric53'],(s,i)=>center(79+i*365,203,351,47,s,22,fade)+
            title(79+i*365,251,351,68,['@Garrison53','@Enemy53','@Supplies53'][i],36,i===1?warm:pine,'Center'))+
        vert(444,224,73,rule)+vert(809,224,73,rule)+bar(77,335,1090,rule)+
        ink(96,354,1060,114,'@MessageBody53',29,black)+
        right(85,470,1068,48,'@Signed53',23,fade)+bar(77,535,1090,rule)+
        box(80,570,5,85,warm)+ink(112,556,1040,53,'@Instruction53',23,fade)+
        ink(112,607,1040,65,'@Return53',24,pine))
    const menu=layer(0,0,1248,858,'@DeskList50',letter+layer(0,0,1248,689,'@StandardPage53',
        list('Sections50',38,12,1170,66,act('Choose',0,0,195,66,
            box(14,7,167,46,'2C635919','@Active')+
            title(0,5,195,54,'@Title',23,pine,'Center')+bar(32,60,131,warm,'@Active')+
            box(95,57,7,7,warm,'@Active',{PivotX:.5,PivotY:.5,Rotation:45}),'Day'),true,'YgmCommands50')+
        bar(40,83,1167,rule)+
        box(38,110,5,27,warm)+title(57,91,1125,57,'@Head50',31,black)+ink(57,147,1137,45,'@Subhead50',21,fade)+
        bar(47,199,1150,rule)+
        list('Entries50',47,201,1152,486,act('Choose',0,0,1152,81,
            wash('portrait',4,3,76,74,'@HasPortrait')+mug(5,2,74,75,'@HasPortrait')+
            layer(13,12,56,56,'@NormalStamp50',box(2,2,52,52,'1C50451C')+title(1,0,54,56,'@Mark',22,pine,'Center'))+
            layer(10,6,65,70,'@Pennant50',
                box(6,8,53,53,'25554CFF')+box(6,8,53,53,'8D3525FF','@Hanging50')+
                box(7,9,2,50,'C2A45CFF')+box(56,9,2,50,'C2A45CFF')+
                box(0,4,65,4,'9B7744FF')+box(6,59,53,3,'BD985AFF')+
                title(8,8,49,50,'@Mark',24,ivory,'Center'))+
            layer(7,5,73,70,'@SkillMark50',
                wash('medallion',0,1,70,68)+
                tag('SkillIconVisualWidget',{...geo(4,3,62,62),SkillId:'@SkillId431',DoNotAcceptEvents:true}))+
            map(['One','Two','Three','Four','Five'],(word,i)=>layer(7,15,65,51,'@Colour'+word+'50',
                box(0,0,65,51,['8B3023FF','22594CFF','304970FF','242931FF','A47434FF'][i])+
                box(7,0,8,51,['241D1AFF','E4D4AEFF','CFD7DAFF','DAAF66FF','7F251CFF'][i])))+
            box(0,1,1152,78,'9E653616','@Hanging50')+
            title(95,2,258,76,'@Title',25,black,'Left','@PlainHeading50')+
            layer(95,2,258,76,'@SkillMark50',title(0,0,72,76,'@Title',25,black)+
                center(78,1,178,74,'@StudyProgress50',20,pine))+
            ink(363,1,611,39,'@Subtitle',20,black)+
            ink(363,40,611,37,'@Status',20,pine)+
            box(992,14,144,52,'23524613','@Active')+box(992,14,144,52,'8C3325FF','@Hanging50')+
            center(992,13,144,54,'@Count',21,pine,'@Active')+center(992,13,144,54,'@Count',21,ivory,'@Hanging50')+
            bar(6,80,1137,'9F805743'),'Day'),false,'YgmLedger50')+
        layer(55,207,1138,452,'@Empty50',wash('mountains',117,115,893,323)+
            center(63,42,1012,120,'@EmptyHint50',24,fade)))+
        b('ReadRecord53',968,777,216,61,'查随信军报','Tan',22,'','@RecordLink53')+
        b('Command54',948,772,240,69,'@CommandLabel54','Jade',24,'','@ShowCommand54')+
        ink(52,692,1147,61,'@Foot50',20,fade)+bar(40,757,1167,rule)+
        b('First50',42,775,216,65,'@MainAction50','Jade',22,'','@First50')+
        b('Second50',267,777,206,61,'@SideAction50','Tan',22,'','@Second50')+
        b('Third50',484,777,206,61,'@OtherAction50','Tan',22,'','@Third50')+
        layer(785,779,416,59,'@More50',pager(0,0,416,59,'Backward50','Forward50','@Counter50','@Prev50','@Next50','Day','上页','下页',114)))
    const option=widget(0,0,286,214,{},act('Choose',6,3,274,206,
        box(2,1,270,204,'234D4210')+box(4,2,266,203,'19674921','@Active')+
        bar(6,204,262,'93744470')+bar(44,201,186,pine,'@Active')+
        wash('medallion',17,31,108,108)+
        tag('SkillIconVisualWidget',{...geo(23,37,96,96),SkillId:'@SkillId431',DoNotAcceptEvents:true})+
        title(129,24,132,53,'@Title',29,black,'Center')+
        center(126,78,137,59,'@Count',33,pine)+
        center(6,149,262,47,'@Subtitle',20,fade)+
        layer(6,5,56,28,'@Marked50',box(0,0,56,28,warm)+center(0,0,56,28,'@Mark',18,ivory)),'Tan'))
    const combat51=widget(0,0,253,80,{},act('Choose',3,2,245,76,
        box(0,0,245,76,'4034210A')+box(0,0,245,76,'22605222','@Active')+
        bar(1,73,243,pine,'@Active')+
        tag('SkillIconVisualWidget',{...geo(8,10,56,56),SkillId:'@SkillId431',DoNotAcceptEvents:true})+
        title(74,4,86,64,'@Title',24,black)+center(151,5,79,64,'@Count',23,pine),'Tan'))
    const spec51=widget(0,0,337,107,{},act('Choose',3,3,331,99,
        box(0,0,331,99,'40342109')+box(0,0,331,99,'2057491E','@Active')+
        box(0,0,5,99,pine,'@Active')+
        tag('SkillIconVisualWidget',{...geo(14,16,64,64),SkillId:'@SkillId431',DoNotAcceptEvents:true})+
        title(89,4,115,50,'@Title',26,black)+center(211,5,104,49,'@Count',24,pine)+
        ink(89,52,231,43,'@Subtitle',20,fade),'Tan'))
    const course=(key,y,text)=>title(52,y,114,107,text,23,warm,'Center')+
        list(key,175,y,1012,107,spec51,true)
    const choose=layer(0,0,1248,858,'@Order50',
        title(58,30,1019,84,'@Head50',38,black)+wash('lead',57,114,161,8)+bar(55,119,1136,rule)+
        ink(61,128,1128,91,'@Subhead50',22,black)+
        box(57,225,1132,61,'A47E431B')+center(67,225,1112,61,'@Memo50',22,pine)+
        layer(0,0,1248,858,'@Single51',
        list('FirstFour50',52,303,1144,214,option,true,'YgmFirstSkills')+
        list('LastFour50',52,530,1144,214,option,true,'YgmLastSkills')+
        center(52,762,1144,68,'@Foot50',22,warm))+
        layer(0,0,1248,858,'@File51',
            stamp(575,342,94,'伍',51)+
            title(47,449,1150,73,'一伍五人  ·  同袍相护',32,pine,'Center')+
            center(47,530,1150,67,'伍长亲领四人，振作士气，协助本伍演练。',24,black)+
            center(42,612,1160,61,'@Foot50',22,fade)+
            b('Issue51',485,725,278,77,'@Issue51','Edict',26))+
        layer(0,0,1248,858,'@Company51',
            title(52,307,114,158,'武艺',23,warm,'Center')+
            list('FirstFour50',175,305,1012,80,combat51,true,'YgmCombat51a')+
            list('LastFour50',175,387,1012,80,combat51,true,'YgmCombat51b')+
            bar(55,479,1133,rule)+course('Fields51',489,'军务')+
            layer(0,604,1248,123,'@Senior51',bar(55,0,1133,rule)+course('Commands51',9,'统军'))+
            bar(54,737,1134,rule)+title(58,745,835,43,'@Chosen51',24,pine)+
            ink(58,789,838,46,'@Foot50',20,fade)+
            b('Issue51',945,758,235,70,'@Issue51','Edict',24)))
    const ask=layer(0,0,1248,858,'@Ask50',wash('mountains',25,475,1187,355)+
        stamp(573,83,102,'令',52)+title(125,191,998,85,'@SubmitLabel50',38,black,'Center')+
        bar(194,295,860,rule)+center(129,312,990,102,'@Prompt50',24,fade)+
        layer(310,444,628,79,'@Write50',field(0,0,628,79,'@Input50','在此填写',13,8,'',27))+
        b('Prior50',389,595,203,67,'取消','Tan',23)+b('Stamp50',616,591,249,75,'@SubmitLabel50','Edict',24))
    return layer(0,0,w,h,'@Desk50',
        stamp(39,23,57,'军',31)+title(113,13,293,74,'@BannerText50',40,ivory)+
        vert(424,29,43,'D9B78177')+t(448,17,639,67,'@Message50',20,gold)+
        layer(1102,24,427,54,'@Seek50',field(0,0,337,54,'@Search50','查找姓名或条目',12,44,'',20,true)+
            b('Clear50',342,0,85,54,'清空','Night',20))+
        b('Prior50',1556,21,204,60,'@Previous50','Slate',22)+side+
        layer(524,114,1248,858,'',box(0,0,1248,858,parchment)+wash('scroll',0,0,1248,858)+
            menu+choose+ask))
}
