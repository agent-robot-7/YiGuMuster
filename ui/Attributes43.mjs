// A single leaf for identity and condition, opposite six rows of native skills.
export default function attributes43({w,h,tag,geo,layer,t,title,center,right,b,stamp,bar,vert,box,wash,mug,list,widget,ivory,mist,gold,pine,warm,black,fade,rule,parchment}) {
    const summary=(y,label,value,detail,color)=>
        bar(38,y,454,rule)+t(43,y+11,220,51,label,23,black)+right(263,y+6,221,58,value,34,color)+
        t(43,y+58,449,44,detail,20,fade)
    const identity=layer(26,108,530,864,'',
        box(0,0,530,864,parchment)+wash('scroll',0,0,530,864)+
        wash('portrait',139,14,252,212)+mug(139,12,252,214,'@SubjectPortrait42',true,'@SubjectImage42')+
        title(139,14,252,212,'@HallStamp',72,pine,'Center','@SubjectSeal42')+
        title(34,225,462,62,'@AttributeName43',38,black,'Center')+
        title(34,287,462,47,'@AttributeTitle43',26,warm,'Center')+
        center(34,341,462,45,'@HallRole',23,pine)+
        center(34,389,462,43,'@AttributeService43',22,black)+
        center(34,435,462,43,'@HallTutor',21,fade)+
        center(34,481,462,43,'@SubjectMerit42',22,black)+
        summary(540,'@HealthLabel43','@AttributeHealth43','@HealthState43',warm)+
        summary(642,'临阵生命加成','@HealthGain43','@HealthSources43',pine)+
        summary(744,'入阵士气加成','@MoraleGain43','@MoraleTerm43',pine))
    // SkillIconVisualWidget resolves the localized game's own full-resolution sprites.
    // Labels remain legible even if another mod replaces a sprite or omits its artwork.
    const line=widget(0,0,332,144,{},
        wash('tab',9,12,295,120,'@Active')+
        wash('medallion',34,17,110,110)+
        tag('SkillIconVisualWidget',{...geo(41,24,96,96),SkillId:'@SkillId431',DoNotAcceptEvents:true})+
        t(166,25,149,41,'@Title',23,mist)+
        right(243,65,63,49,'@SkillGain50',22,'9AE3CFFF')+
        t(165,64,155,56,'@Count',37,ivory,'Left','@SkillNormal431')+
        t(165,64,155,56,'@Count',37,gold,'Left','@Active')+
        t(165,64,155,56,'@Count',34,'9DAFA8FF','Left','@SkillMuted431')+
        wash('gold',167,121,77,4,'@Active'))
    const schools=['Vigor','Control','Endurance','Cunning','Social','Intelligence'].map((name,i)=>{
        const y=108+i*144
        return (i?bar(586,y,1174,'DAB97845'):'')+
            title(578,y+36,175,72,'@Attribute'+name+'43',28,gold,'Center')+
            vert(754,y+46,52,'DAB9786B')+
            list(name+'Skills43',766,y,996,144,line,true)
    }).join('')
    return layer(0,0,w,h,'@AttributesOpen43',
        stamp(37,22,57,'籍',32)+title(113,12,187,76,'个人属性',36,ivory)+vert(303,29,43,'DCBE806D')+
        t(332,17,179,68,'@AttributeKind43',24,gold)+t(678,17,600,68,'@AttributeRank43',23,mist)+
        b('Training43',1286,21,232,58,'领兵与传习','Night',22)+
        b('HallBack',1572,20,195,60,'返回军籍','Slate',22)+identity+schools)
}
