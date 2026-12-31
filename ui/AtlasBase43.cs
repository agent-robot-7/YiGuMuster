// Compile-time painting for the campaign route view. One non-interactive sprite.
// North up. City pins use rounded eastings/northings from the installed module.
// The coast, rivers, relief and cartouche are hand-sketched orientation aids,
// not a terrain rip, navmesh, political boundary, or simulated pathfinding.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

public static partial class MusterArt
{
    const int MapWidth43=870, MapHeight43=960;
    static PointF OnChart43(float x,float y) {
        return new PointF((x-1000f)*.6f,(1850f-y)*.6f);
    }
    static PointF[] Trace43(float rough,params int[] xy) {
        var list=new List<PointF>();
        var a=OnChart43(xy[0],xy[1]);
        list.Add(a);
        for(int k=2;k<xy.Length;k+=2){
            var b=OnChart43(xy[k],xy[k+1]);
            float dx=b.X-a.X,dy=b.Y-a.Y;
            int n=Math.Max(1,(int)(Math.Sqrt(dx*dx+dy*dy)*.43));
            for(int z=1;z<n;z++){
                float t=(float)z/n,r=(float)(Rand()-.5)*rough;
                list.Add(new PointF(a.X+dx*t+r,a.Y+dy*t+(float)(Rand()-.5)*rough));
            }
            list.Add(b);a=b;
        }
        return list.ToArray();
    }
    static void Shore43(GraphicsPath sea,params int[] xy) {
        PointF[] points=Trace43(2.6f,xy);
        sea.AddPolygon(points);
    }
    static void Water43(Graphics g,float width,params int[] xy) {
        var pts=new PointF[xy.Length/2];
        for(int i=0;i<pts.Length;i++)pts[i]=OnChart43(xy[2*i],xy[2*i+1]);
        using(var halo=new Pen(C(0xf9efd9,162),width+1.7f))
        using(var p=new Pen(C(0x276964,width>=2?163:105),width)){
            halo.LineJoin=p.LineJoin=LineJoin.Round;
            g.DrawCurve(halo,pts,.35f);
            g.DrawCurve(p,pts,.35f);
        }
    }
    static void Sea43(Graphics g) {
        using(var sea=new GraphicsPath(FillMode.Alternate)){
            Shore43(sea,
                2510,1300,2468,1298,2425,1265,2403,1314,2362,1328,2379,1362,2361,1398,
                2352,1436,2312,1455,2338,1488,2310,1503,2326,1540,2309,1553,2326,1582,2290,1611,
                2281,1624,2240,1644,2219,1622,2216,1601,2183,1572,2176,1550,2151,1541,2162,1573,
                2159,1599,2182,1633,2179,1665,2152,1660,2126,1652,2093,1612,2037,1583,2014,1572,
                1990,1577,1971,1558,1974,1515,1993,1494,2013,1490,2029,1459,2062,1440,2096,1479,
                2139,1486,2157,1474,2198,1470,2203,1451,2221,1444,2210,1429,2168,1415,2156,1394,
                2129,1390,2091,1363,2075,1341,2040,1327,2050,1287,2087,1253,2088,1226,2123,1193,
                2133,1163,2144,1156,2111,1147,2154,1134,2146,1109,2158,1084,2122,1055,2156,1053,
                2186,1031,2180,1011,2204,999,2185,972,2187,961,2165,953,2179,927,2149,916,
                2146,887,2120,866,2118,845,2092,825,2078,787,2057,780,2027,730,2011,726,
                1994,703,1971,692,1931,657,1894,659,1861,634,1820,643,1777,612,1747,615,1754,594,
                1709,572,1693,550,1653,546,1620,515,1598,511,1607,549,1585,558,1560,552,1542,571,
                1520,554,1475,547,1460,532,1427,520,1430,481,1416,459,1441,418,1465,395,1498,379,
                1494,346,1517,319,1529,270,1520,191,2500,188);
            Shore43(sea,1530,466,1562,491,1612,501,1644,478,1629,437,1595,412,1557,429);
            Shore43(sea,2102,702,2116,754,2162,797,2201,779,2190,707,2169,662,2154,623,2138,657);
            Shore43(sea,2341,739,2350,758,2385,783,2376,743,2350,730);
            Shore43(sea,1910,606,1918,614,1928,611,1921,602);
            using(var water=new SolidBrush(C(0x79a6a3,112)))g.FillPath(water,sea);
            var save=g.Save();g.SetClip(sea);
            for(int y=70;y<976;y+=25)for(int x=180;x<890;x+=44) {
                if(Rand()<.40)continue;
                float l=x+random.Next(12),h=y+random.Next(-3,3);
                using(var pen=new Pen(C(0x326765,random.Next(16,49)),.9f)){
                    for(int i=0;i<3;i++)g.DrawBezier(pen,l,h+i*3,l+9,h+i*3-4,l+18,h+i*3+4,l+27,h+i*3);
                }
            }
            using(var p=new Pen(C(0x35716f,54),23)){p.LineJoin=LineJoin.Round;g.DrawPath(p,sea);}
            using(var p=new Pen(C(0xfdf6e0,180),8)){p.LineJoin=LineJoin.Round;g.DrawPath(p,sea);}
            g.Restore(save);
            using(var p=new Pen(C(0x295c5c,185),1.5f)){p.LineJoin=LineJoin.Round;g.DrawPath(p,sea);}
        }
    }
    static void Rivers43(Graphics g) {
        // Upper Yellow, Wei, Fen, Yellow, Huai, the two great lakes and Yangtze.
        Water43(g,2,1182,1411,1210,1373,1266,1348,1290,1360,1321,1347,1355,1362,
            1384,1417,1414,1435,1425,1502,1465,1541,1490,1608,1512,1650,1576,1647,1624,1620,
            1638,1580,1650,1546,1643,1521,1662,1494,1642,1443,1644,1410,1624,1372,1626,1340,1617,1307,
            1650,1312,1679,1297,1703,1306,1758,1301,1780,1314,1808,1337,1827,1359,1852,1357,
            1899,1386,1930,1424,1959,1436,1976,1455,2037,1455);
        Water43(g,1.6f,1354,1294,1428,1281,1468,1268,1504,1284,1543,1282,1588,1296,1617,1307);
        Water43(g,1.2f,1722,1517,1714,1479,1702,1450,1692,1403,1659,1372,1626,1340);
        Water43(g,1.4f,1722,1565,1761,1546,1794,1519,1832,1516,1869,1535,1908,1528,1951,1545,1972,1540);
        Water43(g,1.1f,1848,1632,1880,1607,1908,1602,1942,1571,1976,1564);
        Water43(g,1.4f,2221,1771,2231,1730,2215,1693,2211,1666,2184,1657,2166,1639);
        Water43(g,1.4f,1800,1196,1834,1187,1858,1171,1894,1166,1932,1185,1964,1182,1987,1202,2023,1216,
            2053,1204,2089,1224);
        Water43(g,1.1f,1834,1284,1879,1263,1895,1224,1920,1208,1932,1185);
        Water43(g,1.1f,1933,1349,1944,1299,1952,1266,1988,1244,2023,1216);
        Water43(g,2.6f,1090,1160,1140,1037,1125,978,1168,867,1160,796,1183,784,1204,814,1236,822,
            1260,798,1273,831,1314,872,1324,918,1351,930,1376,977,1394,969,1422,998,1459,1011,1485,1009,
            1517,1044,1578,1088,1608,1083,1638,1092,1679,1058,1720,1030,1767,1010,1803,1024,
            1830,1049,1844,1046,1878,1018,1915,1023,1949,1059,1999,1090,2022,1125,2023,1152,2074,1143,2120,1146);
        Water43(g,1.3f,1095,990,1114,916,1098,880,1112,810,1088,773,1103,705,1106,638);
        Water43(g,1.3f,1306,1157,1315,1101,1314,1056,1320,1014,1330,979,1376,977);
        Water43(g,1.3f,1365,1178,1382,1137,1367,1092,1397,1054,1422,998);
        Water43(g,1.1f,1466,1171,1449,1128,1460,1097,1455,1067,1422,998);
        Water43(g,1.9f,1347,1243,1399,1226,1448,1198,1493,1185,1524,1162,1566,1159,1600,1147,1634,1146,
            1655,1132,1682,1147,1727,1133,1750,1118,1770,1078,1791,1089,1830,1049);
        Water43(g,1.3f,1728,1190,1736,1165,1727,1133);
        Water43(g,1.5f,1650,821,1689,844,1705,886,1742,917,1757,948,1748,991,1767,1010);
        Water43(g,1.1f,1569,891,1632,927,1657,945,1694,949,1748,991);
        Water43(g,1.3f,1915,1023,1905,988,1892,958,1860,939,1846,908,1861,877,1832,840,1827,795);
        Water43(g,1.3f,1888,987,1943,990,1985,1025,2061,1014,2103,1059,2131,1055);
        Water43(g,1.1f,2109,1102,2077,1086,2060,1107,2074,1143);
        Water43(g,1.6f,1356,717,1374,666,1392,626,1464,610,1533,632,1582,659,1633,650,1688,682,1738,631,1776,604);
        Water43(g,1.1f,1611,808,1627,745,1593,702,1582,659);
        Water43(g,1.1f,1709,781,1740,701,1750,657,1738,631);
        Water43(g,1.2f,1222,772,1260,692,1314,671,1358,600,1397,562,1424,534,1450,523);
        using(var b=new SolidBrush(C(0x568a84,172))){
            g.FillPolygon(b,Trace43(2,1766,1019,1775,996,1760,968,1739,987,1711,974,1713,994,1741,1002));
            g.FillPolygon(b,Trace43(2,1901,1024,1912,997,1933,986,1907,970,1891,958,1877,973,1890,986));
            g.FillPolygon(b,Trace43(1,2084,1104,2091,1119,2100,1115,2112,1094,2097,1086,2084,1091));
        }
    }
    static void Range43(Graphics g,float x,float y,float dx,float dy,int count,int height,int alpha) {
        for(int j=0;j<count;j++){
            float h=(float)(height*(Rand()*.83+.3));
            float a=x+dx*j/count+(float)(Rand()-.5)*height*1.8f;
            float b=y+dy*j/count+(float)(Rand()-.5)*height*.9f;
            float left=a-h*(float)(.5+Rand()*.55),right=a+h*(float)(.6+Rand()*.74);
            int k=random.Next(3);
            int tint=k==0?0x567b69:k==1?0x6e784d:0x436461;
            var ridge=new List<PointF>();
            for(float z=left;z<=right;z+=.9f){
                double slope=z<a?(a-z)/(a-left):(z-a)/(right-a);
                double frac=1-slope+(Wash(z/6,b/4)*.16+Wash(z/1.8,a/6)*.09+Rand()*.04)*Math.Sin(slope*Math.PI);
                ridge.Add(new PointF(z,(float)(b-h*frac)));
            }
            var points=ridge.ToArray();
            using(var brush=new LinearGradientBrush(new RectangleF(left,b-h-2,right-left,h+4),C(tint,alpha),C(tint,0),90f))
                g.FillPolygon(brush,points);
            using(var brush=new LinearGradientBrush(new RectangleF(a,b-h-2,right-a,h+4),C(0x374f4a,alpha/2),C(0x374f4a,0),90f)){
                ridge.RemoveAll(p=>p.X<a);
                ridge.Add(new PointF(a-h*.24f,b));ridge.Add(new PointF(a+h*.06f,b-h*.54f));
                g.FillPolygon(brush,ridge.ToArray());
            }
            using(var p=new Pen(C(tint,alpha),.9f))g.DrawLines(p,points);
            for(int i=0;i<points.Length;i+=random.Next(2,5)){
                var p=points[i];
                Ink(g,0x43514b,alpha/3,.6f,p.X,p.Y,p.X-(float)(Rand()*h)*.33f,b);
            }
            if(h>18 && Rand()>.55)Pine(g,a+h*.55f,b+1,h*.38f,tint,alpha);
        }
    }
    static void Relief43(Graphics g) {
        Range43(g,-5,67,380,-18,22,42,40);
        Range43(g,130,70,400,14,38,20,45);
        Range43(g,364,107,478,-75,46,23,52);
        Range43(g,773,78,120,32,15,25,65);
        Range43(g,139,188,130,83,22,25,61);
        Range43(g,15,204,144,94,18,30,54);
        Range43(g,11,308,190,75,24,28,60);
        Range43(g,4,342,156,97,15,42,85);
        Range43(g,15,395,141,108,23,31,61);
        Range43(g,232,389,166,-18,21,15,58);
        Range43(g,335,413,65,18,11,12,45);
        Range43(g,395,162,-16,141,15,20,51);
        Range43(g,475,153,-14,136,18,13,58);
        Range43(g,569,281,46,-4,5,12,51);
        Range43(g,524,409,26,10,5,12,38);
        Range43(g,267,476,120,29,17,19,50);
        Range43(g,208,607,161,-32,18,23,46);
        Range43(g,76,523,49,126,17,28,70);
        Range43(g,62,750,218,19,24,24,68);
        Range43(g,205,652,302,25,22,18,55);
        Range43(g,623,523,-85,167,19,22,60);
        Range43(g,812,201,72,16,7,18,43);
        var save=g.Save();g.TranslateTransform(0,758);
        using(var sky=new SolidBrush(C(0xbf6245,114)))g.FillEllipse(sky,84,54,33,33);
        Ridges(g,235,234,0x35514b,32,218,175,102,3);
        using(var cliff=new GraphicsPath()){
            cliff.AddCurve(new[]{new Point(0,109),new Point(28,115),new Point(37,105),new Point(57,98),
                new Point(76,97),new Point(82,99),new Point(92,125),new Point(100,129),new Point(111,149),
                new Point(136,158),new Point(157,158),new Point(170,176),new Point(199,194),new Point(227,208),
                new Point(0,229)},.24f);
            using(var brush=new LinearGradientBrush(new Rectangle(0,94,246,142),C(0x32524b,139),C(0x24413c,22),90f))
                g.FillPath(brush,cliff);
        }
        Tower(g,73,98,.82f,0x263b36,136);
        Pennant(g,57,109,31,0xa2492a,152);
        for(int k=0;k<23;k++)Pine(g,random.Next(6,104),random.Next(144,185),random.Next(14,52),0x27413b,147);
        Ridges(g,246,234,0x183a37,14,213,84,164,2);
        Geese(g,130,68,4,0x443720,148);
        g.Restore(save);
    }
    static void Type43(Graphics g,string text,float x,float y,float size,string face,int ink,int strength,float spacing=0,bool down=false) {
        using(var font=new Font(face,size,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
        using(var b=new SolidBrush(C(ink,strength))){
            for(int i=0;i<text.Length;i++){
                float pos=(i-(text.Length-1)*.5f)*(size+spacing);
                using(var glyph=new GraphicsPath()){
                    glyph.AddString(text[i].ToString(),font.FontFamily,0,size,new PointF(x+(down?0:pos),y+(down?pos:0)),fmt);
                    if(strength>=160)using(var outline=new Pen(C(0xf9ebd0,207),2.2f){LineJoin=LineJoin.Round})g.DrawPath(outline,glyph);
                    g.FillPath(b,glyph);
                    if(strength>=210)using(var solid=new Pen(C(ink,126),.35f))g.DrawPath(solid,glyph);
                }
            }
        }
    }
    static void City43(Graphics g,string text,int px,int py,int dx,int dy) {
        PointF p=OnChart43(px,py);
        Block(g,0x5b412c,198,p.X-3.5f,p.Y-3.5f,7,7);
        Block(g,0xf9e8c4,255,p.X-1.5f,p.Y-1.5f,3,3);
        Type43(g,text,p.X+dx,p.Y+dy,19,"KaiTi",0x302719,233);
    }
    static void State43(Graphics g,string name,int x,int y) {
        Type43(g,name,x,y,27,"LiSu",0x853716,147,4);
    }
    static void Names43(Graphics g) {
        State43(g,"凉州",219,185); State43(g,"并州",343,181); State43(g,"幽州",604,90);
        State43(g,"冀州",511,238); State43(g,"青州",659,259);
        State43(g,"兖州",522,310); State43(g,"徐州",598,302);
        State43(g,"司隶",413,303); State43(g,"豫州",524,345);
        State43(g,"益州",184,534); State43(g,"荆州",393,520);
        State43(g,"扬州",602,496); State43(g,"交州",344,748);
        City43(g,"敦煌",1093,1597,0,-18); City43(g,"张掖",1182,1588,0,-18);
        City43(g,"武威",1261,1502,0,-18); City43(g,"金城",1333,1355,0,-18);
        City43(g,"天水",1396,1290,-26,0); City43(g,"长安",1558,1273,0,16);
        City43(g,"洛阳",1728,1282,0,16); City43(g,"晋阳",1730,1481,0,18);
        City43(g,"蓟县",1914,1608,0,-17); City43(g,"襄平",2239,1697,0,-17);
        City43(g,"邺县",1822,1390,-26,0); City43(g,"临菑",2012,1426,0,17);
        City43(g,"许都",1807,1257,23,14); City43(g,"宛县",1732,1195,26,0);
        City43(g,"彭城",1959,1270,26,0); City43(g,"寿春",1952,1175,0,-17);
        City43(g,"建业",2034,1132,8,18); City43(g,"吴县",2122,1106,-5,19);
        City43(g,"南昌",1897,956,25,2); City43(g,"江夏",1862,1067,-3,-16);
        City43(g,"长沙",1747,929,-26,0); City43(g,"江陵",1721,1048,-26,0);
        City43(g,"襄阳",1720,1140,-27,0); City43(g,"南郑",1474,1197,0,17);
        City43(g,"成都",1326,1063,-26,0); City43(g,"江州",1438,1015,0,-17);
        City43(g,"滇池",1263,743,0,-16); City43(g,"番禺",1760,647,0,-17);
        City43(g,"龙编",1420,547,-26,0); City43(g,"日南",1447,358,-26,0);
        City43(g,"夷洲",2155,761,0,21);
        Type43(g,"渤海",640,185,17,"KaiTi",0x17433f,146,6);
        Type43(g,"东海",778,507,23,"KaiTi",0x17433f,142,14,true);
        Type43(g,"南海",603,825,23,"KaiTi",0x17433f,148,16);
        Type43(g,"塞外",313,87,21,"KaiTi",0x745b39,151,10);
        Type43(g,"南中",118,707,21,"KaiTi",0x745b39,164,8);
        Type43(g,"黄河",345,145,17,"KaiTi",0x155958,175,3);
        Type43(g,"长江",329,440,17,"KaiTi",0x155958,175,3);
    }
    static void Compass43(Graphics g) {
        float x=57,y=69;
        using(var p=new Pen(C(0x654426,158),1))
        for(int r=26;r<31;r+=4)g.DrawEllipse(p,x-r,y-r,2*r,2*r);
        for(int i=0;i<24;i++){
            double angle=i*Math.PI/12;
            float a=(float)Math.Cos(angle),b=(float)Math.Sin(angle);
            Ink(g,0x654426,156,1,x+a*24,y+b*24,x+a*29,y+b*29);
        }
        var save=g.Save();g.TranslateTransform(x,y);
        for(int j=0;j<4;j++){
            int c=j==0?0x982e19:0x32453e;
            int length=j==0?35:j==2?32:23;
            Polygon(g,c,225,new PointF(0,0),new PointF(-5,-5),new PointF(0,-length));
            Polygon(g,c,124,new PointF(0,0),new PointF(5,-5),new PointF(0,-length));
            g.RotateTransform(90);
        }
        g.Restore(save);
        Type43(g,"北",x,y-46,20,"KaiTi",0x883721,239);
    }
    static void DrawAtlas43() {
        MapPiece43("atlas",4,true);
        MapPiece43("atlasdetail",884,false);
    }
    static void MapPiece43(string sprite,int sheetX,bool overview) {
        // Reuse the same seed and projection, so zooming does not move the relief.
        // At detail scale all labels and city pins come from the active campaign.
        random=new Random(741305);
        Piece(sprite,sheetX,1028,MapWidth43,MapHeight43,g=>{
            for(int j=0;j<680;j++){
                int x=random.Next(MapWidth43),y=random.Next(MapHeight43);
                Ink(g,0x865a36,random.Next(3,15),.5f,x,y,x+random.Next(-45,45),y+random.Next(-4,4));
            }
            Relief43(g); Sea43(g); Rivers43(g);
            for(int x=60;x<MapWidth43;x+=60)Ink(g,0x6f512d,18,.65f,x,0,x,MapHeight43);
            for(int y=30;y<MapHeight43;y+=60)Ink(g,0x6f512d,18,.65f,0,y,MapWidth43,y);
            if(!overview)return;
            Names43(g); Compass43(g);
            using(var p=new Pen(C(0x79502a,156),1f)){
                g.DrawRectangle(p,4,4,861,951);
                g.DrawRectangle(p,7,7,855,945);
            }
        },(x,y)=>{
            double edge=Math.Min(Math.Min(x,869-x),Math.Min(y,959-y));
            double tone=Wash(x/114.0,y/108.0)*6+Wash(x/28.0,y/27.0)*3.4+Wash(x/5.0,y/3.0)*2.3
                +Rand()*7-3.5-18*Ease(1-edge/47.0);
            return Tone(0xf0e3c3,tone).ToArgb();
        });
    }
}
