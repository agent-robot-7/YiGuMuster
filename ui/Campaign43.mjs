export default function campaign43({w,h,layer,t,title,ink,center,right,b,stamp,bar,vert,box,wash,list,widget,ivory,mist,gold,pine,warm,black,fade,rule,parchment,act,field,pager,map,active}){
    const edition=layer(0,0,w,h,'@BattleEdit43',
        box(0,0,w,h,'020908B9')+widget(493,229,814,538,{},
        box(0,0,814,538,'BD9D5CFF')+box(2,2,810,534,'102724FF')+wash('ridge',3,3,808,99)+
        stamp(36,24,57,'战',30)+title(112,17,534,73,'@EditHeading43',35,ivory)+
        b('CancelName43',652,27,123,50,'取消','Night',22)+bar(36,100,742)+
        t(49,110,699,52,'@GradeNote43',22,mist)+
        map(['Ordinary','Major','Key'],(s,i)=>b(s+'43',44+246*i,180,233,61,['普通战役','重大战役','关键战役'][i],'Slate',23,'','','@Draft'+s+'43'))+
        box(47,286,718,76,parchment)+field(47,286,718,76,'@NameDraft43','战役名',18,12,'',28)+
        t(49,366,706,48,'@EditionError43',20,'FFBF93FF')+bar(38,422,737)+
        b('Suggest43',43,444,170,62,'依地名题写','Slate',21)+t(232,446,280,58,'@DefaultName43',20,mist)+
        b('SaveName43',548,437,227,78,'载入军报','Jade',25,'@ValidEdition43')))
    // Overlay lists advance one pixel per cell. Position bindings compensate for
    // this stride. All drawing is clipped to the map frame, never to one cell.
    const strokes=(key,kids)=>list(key,0,0,870,960,widget(0,0,1,960,{ClipContents:false,DoNotAcceptEvents:true},kids),
        true,'',{DoNotAcceptEvents:true,DoNotPassEventsToChildren:true})
    const rot=(angle)=>({Rotation:angle,PivotX:0,PivotY:.5})
    const roads=strokes('AtlasRows43',layer(0,0,1,960,'@Plotted43',
        box('@DotX43','@DotY43','@Road43',3,'894126E1','@Arrow43',rot('@Reverse43'))+
        box('@ArrowX43','@ArrowY43',14,4,warm,'@Arrow43',rot('@WingA43'))+
        box('@ArrowX43','@ArrowY43',14,4,warm,'@Arrow43',rot('@WingB43'))+
        box('@DotX43','@DotY43','@Stem43',2,'48341CF2','',rot('@Bearing43'))+
        layer('@DotX43','@DotY43',1,1,'',box(-5,-5,10,10,'492E1EFF','',{Rotation:45,PivotX:.5,PivotY:.5})+
            box(-3,-3,6,6,parchment,'@Approximate43'))))
    const pins=strokes('AtlasRows43',layer('@PinX43','@PinY43',42,42,'@Plotted43',
        box(0,0,42,42,black,'@Active')+box(2,2,38,38,parchment)+
        box(4,4,34,34,pine,'@JadePin43')+box(4,4,34,34,'925811FF','@Major43')+
        box(4,4,34,34,warm,'@Key43')+title(0,0,42,42,'@Mark',25,ivory,'Center')+
        box(9,35,24,2,gold,'@Active')))
    const places=strokes('PlaceLabels43',
        layer('@DotX43','@DotY43',10,10,'',box(0,0,10,10,pine,'@City43')+box(1,1,8,8,fade,'@Fort43')+
            box(0,0,10,10,warm,'@Pass43',{Rotation:45,PivotX:.5,PivotY:.5})+box(3,3,4,4,parchment)))+
        strokes('PlaceLabels43',layer('@VillageX43','@VillageY43',170,35,'@VillageText43',box(0,0,170,35,warm,'@Active')+
            center(0,0,170,35,'@Title',20,black)+center(0,0,170,35,'@Title',21,ivory,'@Active')))
    const paper=widget(18,18,870,960,{Id:'World43',ClipContents:true,ClipHorizontalContent:true},
        box(0,0,870,960,parchment)+wash('atlas',0,0,870,960,'@MapWide43')+
        wash('atlasdetail','@MapX43','@MapY43','@MapWidth43','@MapHeight43','@MapDetail43')+
        layer(0,0,870,960,'@Travel43',strokes('AtlasCloud43',box('@DotX43','@DotY43',7,7,'7D351897','',{Rotation:45,PivotX:.5,PivotY:.5})))+
        places+layer(0,0,870,960,'@Travel43',roads+pins)+bar(0,0,870,fade)+bar(0,959,870,fade)+vert(0,0,960,fade)+vert(869,0,960,fade))
    const timeline=layer(915,112,853,864,'@Travel43',
        map([['Fought','亲历','ShowFought'],['Noted','重大及以上','ShowNoted'],['Key','关键','ShowKey'],['Marches','含随军','ShowMarches']],
            ([cmd,label,on],i)=>b('Atlas'+cmd+'43',i*166,2,159,52,label,'Night',22,'','','@'+on+'43'))+
        b('Finder43',687,2,159,52,'查地名','Slate',22)+bar(5,64,840,'CFAE7188')+
        list('AtlasRows43',2,70,846,504,act('Choose',0,0,846,72,active(846,72)+bar(5,71,832,'B3996937')+
            box(13,16,40,40,'335D53FF','@JadePin43')+box(13,16,40,40,'925811FF','@Major43')+box(13,16,40,40,warm,'@Key43')+
            center(13,14,40,43,'@Mark',23,ivory)+
            t(70,3,349,35,'@Title',22,ivory)+t(70,38,325,30,'@RouteDay43',18,mist)+
            t(411,0,196,71,'@Subtitle',19,mist)+center(611,2,68,68,'@RouteStat43',19,gold)+
            center(680,2,85,68,'@Status',19,ivory)+right(765,2,73,68,'@Count',19,gold)),false,'YgmStops43')+
        center(0,212,845,88,'@RouteEmpty43',28,mist,'@AtlasEmpty43')+
        layer(0,582,849,278,'@HasStop43',
            pager(153,0,541,49,'AtlasPrev43','AtlasNext43','@RouteRange43','@AtlasPrev43','@AtlasNext43','Night','较早','较近',105)+
            box(1,58,847,218,parchment)+wash('scroll',1,58,847,218)+stamp(22,79,53,'战',28)+
            ink(94,69,709,68,'@RouteCaption43',26,pine)+bar(26,141,790,rule)+
            ink(30,150,604,53,'@RouteDetail43',20,fade)+ink(30,203,605,59,'@RouteCredit43',20,black)+
            b('AtlasReport43',642,170,181,69,'查阅军报','Jade',22)))
    const lookup=layer(915,112,853,864,'@Finder43',
        field(4,0,540,58,'@PlaceText43','查城镇、城堡或关隘',20,30,'',22,true)+b('PlaceClear43',549,1,99,56,'清空','Night',21)+
        b('Finder43',664,1,182,56,'返回战历','Slate',21)+
        map(['All','City','Fort','Pass'],(key,i)=>b('Place'+key+'43',6+210*i,75,202,53,['全部','城镇','城堡','关隘'][i],
            'Night',22,'','','@'+['AllPlaces','CityList','FortList','PassList'][i]+'43'))+bar(6,139,834)+
        list('PlaceMatches43',3,146,844,584,act('Choose',0,0,844,73,active(844,73)+
            center(16,4,108,64,'@Subtitle',21,gold)+t(151,5,571,62,'@Title',23,ivory)+right(721,0,98,71,'定位',20,mist)+bar(12,71,817)),false,'YgmPlaces43')+
        center(0,271,849,94,'未查到此地',28,mist,'@NoMatches43')+
        pager(120,742,604,53,'PlacePrev43','PlaceNext43','@PlaceRange43','@PlacePrev43','@PlaceNext43','Night','上页','下页',125)+
        center(0,801,846,57,'@FocusPlace43',26,gold))
    const atlas=layer(0,0,w,h,'@AtlasOpen43',paper+
        title(923,9,375,52,'@Traveller43',29,ivory)+t(925,54,376,39,'@RouteTotals43',20,mist)+
        b('ZoomOut43',1314,20,76,61,'缩小','Night',20,'@MapDetail43')+center(1391,20,74,61,'@Zoom43',19,mist)+
        b('ZoomIn43',1467,20,76,61,'放大','Night',20,'@MapZoom43')+b('ZoomReset43',1547,20,76,61,'全图','Night',20)+
        b('AtlasBack43',1629,20,144,61,'返回军籍','Slate',21)+timeline+lookup)
    return atlas+edition
}
