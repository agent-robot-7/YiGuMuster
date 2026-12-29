using System;
using System.Collections.Generic;

namespace YiGuMuster
{
    internal static class Stories
    {
        private static readonly string[] Family = "陈 赵 孙 李 王 张 徐 蒋 梁 冯 何 周 郑 崔 杨 卫 蔡 马 韩 姜 许 杜 孟 秦 高 曹 陆 袁 文 戴 范 柳 吕 鲁 田 邓 董 方 韦 翟 钟 谢 钱 段 丁 宋 沈 武 侯 朱 史 唐 罗 石 郭 章 宗 雷 任 彭 魏 薛 程 夏 吴 鲍 顾 严".Split(' ');
        private static readonly string[] Male = "仲 毅 进 义 康 岑 川 宁 岩 元 邈 获 朗 澄 宣 寅 定 良 成 茂 望 安 守 敬 迁 宏 敏 修 勇 明 珩 沛 朔 平 强 泰 章 允 丰 立 恭 初 远 庆 奉 俭 大山 伯宁 子良 孝直 季安 延年".Split(' ');
        private static readonly string[] Female = "素 芝 彤 颖 婉 宁 瑾 韶 瑶 兰 桑 芷 微 昭 琰 映 令仪 惠娘 阿蕙 采薇 秋娘 佩兰".Split(' ');
        private static readonly string[] Extra = "元 仲 孟 和 令 子 明 孝 怀 伯 文 长 永 季 景 仲 敬 安 清 弘".Split(' ');
        private static readonly HashSet<string> Famous = new HashSet<string>("刘备 曹操 孙权 关羽 张飞 赵云 马超 孙策 吕布 典韦 周瑜 董卓 袁绍 黄忠 曹丕 魏延 诸葛亮 刘禅 张辽 公孙瓒 司马懿 曹仁 夏侯惇 夏侯渊 陆逊 张角".Split(' '));

        // The places and vignettes below are fictional background, never used
        // as proof of where a recruitment event actually occurred.
        private static readonly Dictionary<string,string[]> Local = new Dictionary<string,string[]> {
            {"youzhou", new[]{"幽州·渔阳|在渔阳驿舍牵过马，能听着蹄声认出哪匹马少了掌钉。","幽州·涿郡|从小给涿郡的集市送草席，能扛着整捆席子走完十里坡。","幽州·上谷|曾给守塞的烽卒送柴，闭着眼也知道山口的风从哪边来。","幽州·右北平|冬日替邻人把羊赶进背风的山坳，一身旧皮袄缀了三色补丁。"}},
            {"yongliang",new[]{"凉州·武威|少年时跟着驮队走河西，缺水时会辨认沙地里的湿草根。","凉州·张掖|替养马人守过一冬草料，落雪最深的夜里靠唱歌熬过长更。","雍州·扶风|家里守着一方麦田，最熟的声音是麦子过石磨的沙沙声。","凉州·陇西|早年替皮匠鞣革，手中一根细带，转眼就能结成牢靠的马络。"}},
            {"jingzhou",new[]{"荆州·南郡|在江陵渡头替客人收缆，单看岸边的水痕就知道夜里是否涨水。","荆州·南阳|曾跟乡人挖渠引水，分水时总让下游几户先灌田。","荆州·江夏|自小在船上长大，听橹声就能分辨空船和重船。","荆州·长沙|随舅父在山里采药，走夜路时会折一段竹枝给后来人指路。"}},
            {"yizhou",new[]{"益州·蜀郡|在成都学过织锦，能从百根乱丝中理出断头。","益州·广汉|长在栈道脚下，常替过山的脚夫换草鞋、扎行囊。","益州·汉中|家里种桑养蚕，小时候常被派去赶走啄桑果的雀儿。","益州·巴郡|跟着老船工放过木排，峡中每一处险滩都有个熟悉的小名。"}},
            {"yangzhou",new[]{"扬州·吴郡|曾在吴县的船坊做工，第一笔工钱换了一条能载人的小舟。","扬州·会稽|从小随长辈入山伐竹，学会了用竹篾缝补裂开的斗笠。","扬州·丹阳|在山中烧过木炭，凭烟的颜色便能估出开窑的时辰。","扬州·豫章|家住水泽边，初夏总要划一叶小舟替乡邻摘菱。"}},
            {"jizhou",new[]{"冀州·魏郡|在邺城粮仓替人记过斗数，识得几百个常用字。","冀州·中山|常为往来的商旅修车，凭响声就能找出松动的车辖。","冀州·河间|连年河涨，曾和同乡守了七天堤，脚上的水泡磨成了茧。"}},
            {"qingzhou",new[]{"青州·东莱|长在海边盐灶旁，凭风里的咸味猜明日的天气。","青州·北海|曾替乡塾先生磨墨，趁着课间学会写全家人的名字。","青州·平原|自幼赶牛拉犁，一眼能看出哪块地刚落过雨。"}},
            {"bingzhou",new[]{"并州·雁门|小时住在烽台下，最怕半夜听见接连响起的角声。","并州·太原|曾替铁匠拉风箱，手背上还留着两点火星烫的疤。","并州·上党|赶过运粟的牛车，摸黑也能从山里找到一条下坡的缓路。"}},
            {"yanzhou",new[]{"兖州·陈留|在陈留替人修过木轮，一双手总有新添的木刺。","兖州·东郡|幼时随父撑渡，能把涨水时的暗流一处处指出来。","兖州·山阳|在磨坊里长大，听着牛车碾过门槛的动静就能估出一车的粮重。"}},
            {"xuzhou",new[]{"徐州·下邳|曾在沂水边编柳筐，手指比说话还快。","徐州·东海|跟船去过几次海边，回乡后靠修补渔网贴补家用。","徐州·彭城|在集市替客人挑过行李，认得四乡八里的口音。"}},
            {"sili",new[]{"司隶·河南尹|小时在洛阳旧市帮人抄信，至今记得街口卖饼人的吆喝。","司隶·河东|曾替盐队牵骡，翻山遇雨时总把最后一张油布盖在货上。","司隶·京兆|在长安城外做过瓦工，砌出的灶台从不倒烟。"}},
            {"yuzhou",new[]{"豫州·汝南|跟着乡亲在陂塘边种稻，最拿手的是赤脚捉鱼。","豫州·颍川|曾替乡塾晒过简册，偷偷读完了半卷兵书。","豫州·沛国|从小帮家里酿醋，走到哪都能认出故乡的曲香。"}},
            {"jiaozhou",new[]{"交州·合浦|常为采珠人看船，练出在晃动的甲板上挑水的本领。","交州·南海|跟着商船来往番禺，能用几种乡音讨价还价。","交州·苍梧|在林里认过草木，知道哪种阔叶能做临时的雨披。"}},
            {"lz201_caoyuan",new[]{"河套草原|常随家人逐水草换牧场，夜里循着星位也寻得回毡帐。","塞外牧场|很早便会照料新生的小马，身上常有一股干草香。"}},
            {"lz201_donghu",new[]{"辽西草原|骑马走过辽西的长冬，能在冻土上辨出兽群的去向。","北地牧场|幼时跟长辈制弓，学到的头一件事是耐心等角胶干透。"}},
            {"lz201_huangjin",new[]{"中原乡里|年少遇荒，跟着乡人辗转几郡，一路学会了替人接骨包扎。","河北乡里|曾在流民营里看守粥锅，记得每家孩子各有几口。"}}
        };
        private static readonly string[] Elsewhere={"乡里未详|少年赶过集，能从车辙里猜出商队离开了几日。","乡里未详|在乡里做过木工，榫卯合得严密，拆屋时邻里都来请教。","乡里未详|长在官道边的茶棚，来往客商的故事能讲上一整夜。","乡里未详|替人种过几季粟，手心的老茧比鞋底还硬。"};
        private static readonly string[] Choices={
            "辞家时把一半盘缠留在了灶边。","乡人相送，走到渡口才想起没有告别。","离家前一晚，把漏了两年的屋顶补好了。","行囊里有半截断梳，是幼妹送的。","家中托人带来一封信，折痕已磨得发白。","从军前同旧友约定，来年麦熟时再会。","当初报名只为吃饱，如今已能给家里捎些余钱。","一同离乡的几人约好，谁先回去就替大家报平安。","把头一份军饷托过路商人捎给了家中。","母亲在衣襟里缝了三枚铜钱，一枚也没舍得花。","口袋里揣着家门口拾来的一颗圆石。","每到一地，先问有没有人顺路回乡。","曾在雨夜背着受伤的同乡走了十里。","出门时只向老父讨了家中那把磨得发亮的小刀。","原打算攒钱开间铺子，乱世里先来投军。","临行把自家那头老牛托付给了邻舍。","阿兄托人捎来一双布鞋，尺码还和五年前一样。","跟着一队难民走了很远，才下定决心拿起兵器。","只带了一包家里的土，缝进贴身衣袋。","在村口老树上刻了个小记号，盼着回来时还能找到。"};
        private static readonly string[] Camp={
            "夜里值更，喜欢对着星斗默算归程。","最乐意替新兵把家书念上两遍。","说话慢，遇事却常是第一个伸手。","逢初一总给同袍煮一锅热汤。","每领新粮，都会匀出一小袋留作应急。","说好等战事平息，就回乡教孩子认字。","最怕同袍问起家事，一问便笑着岔开。","夜深时常拿草叶吹一段乡调。","行军途中爱拾好看的石头，攒够一袋就分给沿途孩童。","习惯睡在帐口，遇有急令好叫醒众人。","每逢下雨就会替全伍查一遍粮袋。","入夜后常和同帐的人拿石子摆棋。","闲下来便削木鸟，送给辎重队的孩子。","每次拔营都会回头数一遍同行的人。","过河时总把包裹举过头顶，生怕打湿了信纸。","嫌军粮淡，腰间总藏着一小撮盐。","常说，能把全伍平安带回家才算本事。","能学得一口好鸟鸣，常把守夜的新兵逗笑。","有个心愿，回乡后要给村口的渡船换块新跳板。","总把多余的一床毡子留给伤员。","从没输过掰腕子，却不好意思当众唱歌。","每学会一个新字就刻在竹片上。","愿有朝一日把走过的山川画成一张图。","听说书人讲古最入神，连添柴都能忘记。"};
        private static readonly string[] Horse={"最爱替马梳鬃，连隔营的马也认得脚步声。","出发前一定亲手摸遍马腿，怕有暗伤。","习惯把缰绳盘成双圈，在马上也能单手解开。","骑术是跟牧童学的，至今也不肯用鞭。","会在休整时把旧鞍垫补得软软的。"};
        private static readonly string[] Shot={"每箭射出都记得落点，操练完总能多捡回几支。","校准弓弩前，总要先看一眼旗角。","常帮同袍挑出弯曲的箭杆。","箭囊里留着第一次射中靶心的那支箭。","遇雨先用油布裹好弓弦，再找地方避雨。"};
        private static readonly string[] Foot={"扎营时常挑最靠外的一排，方便接应掉队的人。","操练时步子最稳，新兵都爱跟在身后。","鞋底磨穿了也舍不得换，自己又缝了一层。","盾墙合拢时，最留心身旁同袍的空隙。","赶远路从不抱怨，只在落脚时悄悄揉膝。"};
        private static readonly string[] Blade={"在洛阳看过一次舞剑，从此日日拿着竹枝练步。","幼时随乐工走过许多城，听得出鼓点里藏着的变招。","曾在宴席上以剑舞佐酒，如今一柄剑也能护住同袍。"};

        private static string Pick(Random r,string[] items) { return items[r.Next(items.Length)]; }
        // Keep consecutive entries varied even for a large batch of one unit.
        // Each pair ties a memory of home to a related present-day detail.
        private static readonly string[] Memories={
            "曾替乡里的木匠打下手，头一回独自做凳子就锯短了一条腿。|如今营里有折了的矛杆，大家都拿来请这位木匠接。",
            "家里三代守着一座陶窑，每一窑都留只小碗给自家用。|行囊深处那只缺了口的青碗，行军千里也没舍得丢。",
            "小时常跟着父亲给邻舍掘井，知道哪一层土底下能见水。|安营时总先去找水，找到了便在树上挂个草环。",
            "少年时在集市上卖饼，摊子就摆在城门洞旁。|一到雪天便想起炉壁上那一圈焦黄的饼。",
            "以前替过路人写家书，一封信只收两枚钱。|如今轮到自己动笔，写了半夜也只有一句平安。",
            "家里有一头犟驴，拉磨时非得有人在身旁哼歌。|辎重队有牲口闹脾气，伙计们总来讨那支调子。",
            "往年替县中看守仓廪，入夜了还要挨个摸一遍门闩。|如今临睡前也要把同帐人的行囊数上一遭。",
            "幼时最爱蹲在铜匠铺门口，跟着锤响打拍子。|入营没几天，就学会了靠鼓点分辨全军的进退。",
            "七岁那年走丢在庙会上，靠一支乡谣找回了家人。|夜行时常低声哼起旧曲，让落在后面的乡亲跟上。",
            "在乡塾旁边放过几年牛，隔着篱笆学了半部《诗》。|行军路长，常拿背得出的几句逗同伍的人猜下文。",
            "给县里的画工研过墨，曾偷偷照着壁画描下一匹马。|如今替同袍画家乡，常有人拿半块饼来求画。",
            "曾跟人学补鞋，把第一双缝好的鞋送给了母亲。|连走几日山路后，帐中总有人等着借那把小锥子。",
            "家里种过一小片瓜，兄妹几个每年都争头一个熟的。|每逢暑热，最惦记的便是井水里浸着的凉瓜。",
            "幼时跟着货郎走村串户，会学十里八乡的口音。|新兵想家时，常能听到一句熟悉的乡音。",
            "幼时帮长辈辨药，最先记住的是几种不能混用的草叶。|赶路时常给随军的医者带一把新采的草药。",
            "曾给织户染过布，指甲缝里的靛青隔了很久才褪。|一看军旗褪色的深浅，就猜得出哪支队伍走得最远。",
            "从前在家给人修屋顶，没少被主人家的狗追着跑。|落雨前最先爬上粮车，把每一处漏缝都堵好。",
            "曾替街坊照管一群孩子，讲的故事能从日落讲到月上树梢。|如今帐里的人等着听下文，反倒催着早些扎营。",
            "和兄长合用过一张弓，约好一人练一天。|每到换防那天，总想知道兄长这回又能射出多远。",
            "以前在驿舍添草喂马，最盼来人带一封远方的信。|如今碰上返乡的驿卒，必先问一句归路是否还通。",
            "家门前原有一株老梨树，每年结果都分给左邻右舍。|途中吃到甜梨，会把籽儿包好留着回乡再种。",
            "家中世代养蜂，小时挨了蜇也舍不得松开蜜罐。|走进山谷便能叫出许多花名，连老猎户也佩服。",
            "幼时患过一场重病，乡邻凑了几斗粟才请来医者。|发下军饷后，总单留一份给营中伤病的同乡。",
            "在河滩替人烧过几季砖，最怕晾坯时忽然落雨。|如今看见西边浮起黑云，便招呼同伍先收衣裳。",
            "早年在磨坊赶过夜工，困极了便拿冷水抹脸。|夜里值更从不误事，只是总要在手边放一瓢清水。",
            "家中有位耳背的祖父，祖孙俩靠手势也能谈上半日。|斥候出身的同袍很快就学会了其中几个手势。",
            "曾在野地里追过三天走失的牛，最后循着断草找了回来。|行路时总低着头看土，偶尔能认出前队留下的痕迹。",
            "原在县城打理一间小食肆，记得几十位熟客的口味。|伙夫忙不过来时，能把一锅粟粥熬得格外稠香。",
            "少年时帮舅父抬过棺木，知道一段山路要换几回肩。|抬送伤兵时，总会先把担架上的绳索勒紧一遍。",
            "给猎户缝过几冬皮衣，袖口从来不肯省针脚。|北风一起，同伍就知道该找谁补那件旧披风。"
        };
        internal static void Compose(Person man,UnitKind k,Book book,IncidentStory story=null)
        {
            var rng=new Random(unchecked(book.Seed+man.No*1000003));
            string[] surnames=k.Surnames!=null && k.Surnames.Length>0 ? k.Surnames : Family;
            string[] names=k.Given!=null && k.Given.Length>0 ? k.Given : (k.Female ? Female : Male);
            for(int attempt=0;attempt<160;attempt++)
            {
                string name=Pick(rng,attempt<40?surnames:Family)+(attempt<24?"":Pick(rng,Extra))+
                    Pick(rng,attempt<40?names:(k.Female?Female:Male));
                if(!book.Names.Contains(name) && !Famous.Contains(name)) { man.Name=name; break; }
            }
            if (man.Name==null) man.Name=Pick(rng,Family)+Pick(rng,names)+"（"+man.Number+"）";
            string[] options;
            if(!Local.TryGetValue(k.Culture??"",out options)) options=Elsewhere;
            var work=k.Mounted ? Horse : (k.Ranged ? Shot : Foot);
            bool tavern=man.Source!=null && man.Source.StartsWith("酒馆招募",StringComparison.Ordinal);
            for(int i=0;i<32;i++)
            {
                var place=Pick(rng,options).Split('|');
                man.Origin=place[0];
                string first=place[1];
                if(k.Id.EndsWith("peijianwuji",StringComparison.Ordinal)) first=Pick(rng,Blade);
                if(k.Id.EndsWith("baimayicong",StringComparison.Ordinal) && rng.Next(3)==0)
                    first="小时候替边郡马场看过白马，隔着一场雪也能认出自家那匹。";
                string habit=rng.Next(3)==0 ? Pick(rng,work) : Pick(rng,Camp);
                if(rng.Next(3)==0 || i>=3)
                {
                    var pair=Pick(rng,Memories).Split('|');
                    first=pair[0];habit=pair[1];
                }
                string middle=Pick(rng,Choices);
                // Give witnessed arrivals a matching account and a personal detail.
                if(story!=null)
                {
                    first=story.Opening;
                    middle="";
                    habit=Pick(rng,Camp);
                }
                else if(tavern)middle="在酒馆受雇，编入军中。";
                man.Bio=first+middle+habit;
                if(book.UsedStories.Contains(man.Bio)) continue;
                bool repeat=false;
                for(int j=book.All.Count-1;story==null && j>=Math.Max(0,book.All.Count-12) && i<24;j--)
                {
                    string recent=book.All[j].Bio;
                    if(recent.StartsWith(first,StringComparison.Ordinal) || recent.EndsWith(habit,StringComparison.Ordinal)
                        || (j>=book.All.Count-5 && !tavern && recent.Contains(middle))) { repeat=true;break; }
                }
                if(!repeat) break;
            }
        }
    }
}
