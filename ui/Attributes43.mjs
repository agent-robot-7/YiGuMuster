// Each group follows the native character sheet's attribute -> skill order.
// The bar scale is shared by all eighteen skills, expanding past 300 as needed.
export default function attributes43({w,h,layer,t,title,ink,center,right,b,stamp,bar,vert,box,wash,mug,list,widget,ivory,mist,gold,pine,warm,black,fade,rule,parchment}) {
    const identity=layer(28,118,412,851,'',
        wash('portrait',58,1,296,282)+mug(58,1,296,282,'@SubjectPortrait42',true,'@SubjectImage42')+
        title(58,1,296,282,'@HallStamp',72,gold,'Center','@SubjectSeal42')+
        title(6,286,400,66,'@AttributeName43',36,ivory,'Center')+
        center(9,352,394,48,'@AttributeTitle43',25,gold)+
        center(8,416,396,46,'@HallRole',22,mist)+bar(34,481,344,'DCBE806D')+
        center(8,493,396,48,'@AttributeService43',22,ivory)+
        center(8,554,396,48,'@SubjectMerit42',22,mist)+
        center(8,609,396,52,'@HallTutor',21,mist)+wash('mountains',4,680,404,168))
    const summary=(x,label,value,detail,color)=>
        center(x,15,404,43,label,22,fade)+center(x,58,404,60,value,37,color)+
        center(x,119,404,47,detail,20,fade)
    const columns=['Vigor','Control','Endurance','Cunning','Social','Intelligence']
    const line=widget(0,0,340,72,{},
        ink(2,0,192,49,'@Title',23,black)+right(195,0,136,49,'@Count',26,pine)+
        box(3,53,270,4,'8D6B3E36')+box(3,53,'@ProficiencyWidth43',4,pine)+
        box(3,53,'@ProficiencyWidth43',4,warm,'@Active')+
        box(286,51,8,8,warm,'@Active',{Rotation:45,PivotX:.5,PivotY:.5}))
    const schools=columns.map((name,i)=>{
        const x=63+(i%3)*424,y=i<3?201:535
        return box(x,y+13,4,26,warm)+title(x+20,y,312,53,'@Attribute'+name+'43',29,black)+
            list(name+'Skills43',x,y+62,340,216,line)
    }).join('')
    return layer(0,0,w,h,'@AttributesOpen43',
        stamp(37,22,57,'籍',32)+title(113,12,187,76,'个人属性',36,ivory)+vert(303,29,43,'DCBE806D')+
        t(332,17,179,68,'@AttributeKind43',24,gold)+t(711,17,505,68,'@AttributeRank43',23,mist)+
        b('HallBack',1572,20,195,60,'返回军籍','Slate',22)+identity+
        layer(460,108,1314,864,'',box(0,0,1314,864,parchment)+wash('scroll',0,0,1314,864)+
            summary(31,'@HealthLabel43','@AttributeHealth43','@HealthState43',warm)+
            summary(455,'临阵生命加成','@HealthGain43','@HealthSources43',pine)+
            summary(879,'入阵士气加成','@MoraleGain43','@MoraleTerm43',pine)+
            vert(445,33,110,rule)+vert(869,33,110,rule)+bar(38,177,1238,rule)+
            vert(445,212,575,rule)+vert(869,212,575,rule)+bar(57,503,1200,rule)+schools))
}
