// Official Simplified Chinese item names, taken from the client's own Simplified Chinese
// BaseItemTypes table (3.29.3d layout) paired row by row with Data/client.db, read with the
// .datc64 layout the server's own DatFile uses. Only the base types the Sentinel can show.
// Keys are the Metadata path and the English name.

namespace GameServer.Mods.Sentinel;

/// <summary>Official Chinese item names, for replies that print one.</summary>
internal static class NamesZh
{
    const string Raw = @"
Abyssal Axe	深渊巨斧
Abyssal Sceptre	深渊短杖
Accumulator Wand	蓄能法杖
Aetherwind Gloves	灵风手套
Agate Amulet	玛瑙护身符
Alder Spiked Shield	桤木刺盾
Alloyed Spiked Shield	合金刺盾
Alternating Sceptre	变化短杖
Amber Amulet	琥珀护身符
Ambush Boots	伏击之靴
Ambush Mitts	伏击护手
Ambusher	伏击刺刃
Amethyst Ring	紫晶戒指
Amplifying Power Core	放大力量核心
Anarchic Spiritblade	无序魂刃
Ancestral Club	祖灵之杵
Ancient Apex Sentinel	远古巅峰护卫
Ancient Gauntlets	远古护手
Ancient Greaves	远古胫甲
Ancient Mask	上古之面
Ancient Pandemonium Sentinel	远古魔域护卫
Ancient Spirit Shield	远古魔盾
Ancient Stalker Sentinel	远古追猎护卫
Ancient Sword	远古之剑
Angelic Kite Shield	天使鸢盾
Antique Gauntlets	古钢护手
Antique Greaves	古钢胫甲
Antique Rapier	古代细剑
Ape Talisman	猿猴魔符
Apex Cleaver	锋锐砍刀
Apex Rapier	锐锋细剑
Apothecary's Gloves	药剂师手套
Apprentice Gloves	学徒手套
Arcane Vestment	秘法长衣
Arcanist Gloves	秘术手套
Arcanist Slippers	秘术便鞋
Archdemon Crown	大恶魔之冠
Archon Kite Shield	威能鸢盾
Arena Plate	斗者之铠
Arming Axe	长柄斧
Armour Recombinator	护甲重组器
Artillery Quiver	火炮箭袋
Ashscale Talisman	灰烬魔符
Assassin Bow	刺客弓
Assassin's Boots	刺客之靴
Assassin's Garb	刺客之装
Assassin's Mitts	刺客护手
Assembler Wand	装配法杖
Astral Leather	星界皮甲
Astral Plate	星芒战铠
Astrolabe Amulet	星盘项链
Atonement Mask	赎罪面具
Augmenting Power Core	增强力量核心
Auric Mace	圣约之锤
Aventail Helmet	战意之盔
Avian Slippers	飞羽便鞋
Avian Twins Talisman	双子魔符
Awl	凿钉
Banishing Blade	放逐刀
Barbed Club	锐刺木棒
Barbute Helmet	轻骑盔
Baroque Round Shield	古代圆盾
Baselard	冷光长剑
Basemetal Treads	劣金之履
Basket Rapier	练武者细剑
Bastard Sword	重剑
Battered Foil	钝刃细剑
Battered Helm	残破之盔
Battery Staff	蓄能长杖
Battle Buckler	斗者轻盾
Battle Hammer	强化战锤
Battle Lamellar	争战鳞甲
Battle Plate	战铠
Battle Sword	士兵长剑
Behemoth Mace	巴哈姆特
Black Maw Talisman	黑牙魔符
Black Widow Talisman	黑寡妇魔符
Bladed Mace	多刃锤
Blasting Blade	爆破刀
Blasting Wand	爆破法杖
Blazing Arrow Quiver	燃矢箭袋
Blinder	袭眼钩
Blizzard Crown	暴雪之冠
Blood Raiment	血色之衣
Blood Sceptre	血色短杖
Blood Viper Talisman	毒血蛇魔符
Blue Pearl Amulet	碧珠护身符
Blunt Arrow Quiver	钝矢箭袋
Blunt Force Condenser	钝击之力凝聚器
Boarding Axe	万用手斧
Bone Armour	骨制战甲
Bone Bow	骨制弓
Bone Circlet	灵骨之冠
Bone Helmet	唤骨头盔
Bone Ring	骨环
Bone Spirit Shield	骨制魔盾
Bonespire Talisman	脊骨魔符
Boom Mace	风雷锤
Boot Blade	窃者短匕
Boot Knife	窃者短刃
Branded Kite Shield	圣记鸢盾
Brass Maul	铜影巨锤
Brass Spirit Shield	铜锻魔盾
Breach Ring	裂隙戒指
Breakrib Talisman	碎骨魔符
Brimstone Apex Sentinel	硫石巅峰护卫
Brimstone Pandemonium Sentinel	硫石魔域护卫
Brimstone Stalker Sentinel	硫石追猎护卫
Brimstone Treads	踏烟之履
Broad Axe	阔斧
Broad Sword	阔剑
Broadhead Arrow Quiver	宽矢箭袋
Bronze Apex Sentinel	青铜巅峰护卫
Bronze Gauntlets	青铜护手
Bronze Pandemonium Sentinel	青铜魔域护卫
Bronze Plate	青铜铠甲
Bronze Sceptre	铜锻短杖
Bronze Stalker Sentinel	青铜追猎护卫
Bronze Tower Shield	青铜塔盾
Bronzescale Boots	铜影长靴
Bronzescale Gauntlets	铜影手套
Buckskin Tower Shield	鹿皮塔盾
Buckskin Tunic	鹿皮外套
Burnished Foil	冷芒刺剑
Burnished Spiked Shield	冷芒刺盾
Butcher Axe	屠戮之斧
Butcher Knife	屠兽利刃
Butcher Sword	冷血巨剑
Cabalist Regalia	秘术法衣
Calling Wand	召唤法杖
Callous Mask	无情之面
Capacity Rod	载荷之杖
Capricious Spiritblade	莫测魂刃
Cardinal Round Shield	祭者圆盾
Carnal Armour	禁礼之甲
Carnal Boots	禁礼之靴
Carnal Mitts	禁礼护手
Carnal Sceptre	禁礼短杖
Carrion Queen Talisman	食腐虫后魔符
Carved Wand	粗纹法杖
Carving Knife	刻骨刀
Cat's Paw	猫爪刃
Cedar Tower Shield	松木塔盾
Ceremonial Axe	血仪之斧
Ceremonial Kite Shield	祭仪鸢盾
Ceremonial Mace	祭礼之锤
Cerulean Ring	天蓝之戒
Chain Belt	扣链腰带
Chain Boots	链甲长靴
Chain Gloves	链甲手套
Chain Hauberk	锁子长甲
Chainmail Doublet	护体锁甲
Chainmail Tunic	链甲外衣
Chainmail Vest	锁链背心
Champion Kite Shield	斗士鸢盾
Charan's Sword	查兰之剑
Chest Splitter	开膛利刃
Chestplate	胸甲
Chieftain Talisman	酋长魔符
Chimeral Talisman	龙蜥魔符
Chimerascale Boots	奇美拉鳞长靴
Chimerascale Gauntlets	奇美拉鳞手套
Chiming Spirit Shield	魂相魔盾
Chrysalis Talisman	虫蛹魔符
Citadel Bow	城塞战弓
Citrine Amulet	黄晶护身符
Clasped Boots	环带长靴
Clasped Mitts	环带护手
Cleaver	切割者
Close Helmet	护面盔
Cloth Belt	饰布腰带
Cloudwhisper Boots	唤云之靴
Clutching Talisman	咒箍魔符
Cobalt Apex Sentinel	钴蓝巅峰护卫
Cobalt Pandemonium Sentinel	钴蓝魔域护卫
Cobalt Stalker Sentinel	钴蓝追猎护卫
Cobra Talisman	眼镜蛇魔符
Cogwork Ring	齿轮戒指
Coiled Staff	强化长杖
Coiled Wand	盘曲法杖
Cold-attuned Buckler	适寒型轻盾
Colossal Tower Shield	巨型塔盾
Colosseum Plate	决斗之铠
Colossus Mallet	巨型重锤
Commander's Brigandine	指挥者锁甲
Composite Bow	合成弓
Composite Ring	复合戒指
Compound Bow	复合弓
Compound Spiked Shield	复合刺盾
Conductive Quiver	电光箭袋
Cone Helmet	锥顶盔
Congregator Wand	集合法杖
Conjurer Boots	咒者长靴
Conjurer Gloves	咒者手套
Conjurer's Vestment	咒者长衣
Conqueror's Helmet	霸王战盔
Conquest Chainmail	征战锁甲
Conquest Helmet	征服之盔
Conquest Lamellar	征服盔甲
Convening Wand	召集法杖
Convoking Wand	召集法杖
Copper Kris	铜锻波刃
Copper Plate	铜锻板甲
Copper Sword	青铜短剑
Copper Tower Shield	铜锻塔盾
Coral Amulet	珊瑚护身符
Coral Ring	珊瑚戒指
Cord Belt	细线腰带
Coronal Leather	光耀皮甲
Coronal Maul	花冠重锤
Corroded Blade	锈斑巨剑
Corroded Tower Shield	斑驳塔盾
Corrugated Buckler	波纹轻盾
Corsair Sword	海贼长刀
Cosmic Apex Sentinel	宇宙巅峰近卫
Courtesan Sword	花魁之剑
Crack Mace	开裂锤
Craicic Talisman	深海魔符
Crescent Staff	新月长杖
Crested Tower Shield	荣冠塔盾
Crimson Raiment	绯红之衣
Crimson Round Shield	绯红圆盾
Croaker Talisman	鸣蛙魔符
Crude Bow	粗制弓
Crusader Boots	圣战长靴
Crusader Buckler	圣战轻盾
Crusader Chainmail	圣战锁甲
Crusader Gloves	圣战手套
Crusader Helmet	圣战之盔
Crusader Plate	征战重铠
Crushing Force Magnifier	破坏之力放大器
Cryonic Ring	冰凝戒指
Crypt Armour	地穴战甲
Cryptic Apex Sentinel	神秘巅峰护卫
Cryptic Pandemonium Sentinel	神秘魔域护卫
Cryptic Stalker Sentinel	神秘追猎护卫
Crystal Belt	水晶腰带
Crystal Sceptre	水晶短杖
Crystal Wand	水晶法杖
Cured Quiver	火焰箭袋
Curved Blade	弯刃
Cutlass	军用长刃
Cutthroat's Garb	死神之装
Dagger Axe	匕斧
Darksteel Treads	乌钢之履
Darkwood Sceptre	乌木短杖
Deadhand Talisman	亡手魔符
Death Bow	死亡之弓
Decimation Bow	猎魂之弓
Decorative Axe	富贵之斧
Decurve Bow	直弓
Deep One Talisman	深渊魔符
Deerskin Boots	鹿皮短靴
Deerskin Gloves	鹿皮手套
Deicide Mask	弑神之面
Demon Crown	恶魔之冠
Demon Dagger	魔灵短匕
Demon's Horn	魔角法杖
Desert Brigandine	荒野锁铠
Despot Axe	霸主巨斧
Destiny Leather	命运皮甲
Destroyer Regalia	灭世法衣
Devourer Talisman	吞噬者魔符
Devout Chainmail	虔诚链甲
Diamond Ring	宝钻戒指
Dire Pelt	恐兽皮盔
Disapprobation Axe	否认斧
Divine Crown	神启头冠
Double Axe	双刃巨斧
Double Claw	双刃爪
Dragon Mace	龙之锤
Dragonbone Rapier	龙骨细剑
Dragonscale Boots	龙鳞长靴
Dragonscale Doublet	龙鳞护甲
Dragonscale Gauntlets	龙鳞手套
Dragoon Sword	骑兵军刀
Dread Maul	威权巨锤
Dream Mace	梦境之锤
Dreamquest Slippers	探梦之鞋
Driftwood Club	朽木之棒
Driftwood Maul	朽木巨锤
Driftwood Sceptre	朽木短杖
Driftwood Spiked Shield	朽木刺盾
Driftwood Wand	朽木法杖
Dusk Blade	暮色之刃
Dusk Ring	戒指：暮色
Duskwalk Slippers	踏暮之鞋
Eagle Claw	鹰爪刃
Ebony Tower Shield	乌木塔盾
Eclipse Staff	月蚀长杖
Eelskin Boots	鳗皮短靴
Eelskin Gloves	鳗皮手套
Eelskin Tunic	鳗皮之衣
Elder Sword	智者长剑
Elegant Foil	贵族细剑
Elegant Ringmail	权贵环甲
Elegant Round Shield	权贵圆盾
Elegant Sword	贵族之剑
Emberstone Apex Sentinel	余烬巅峰护卫
Emberstone Pandemonium Sentinel	余烬魔域护卫
Emberstone Stalker Sentinel	余烬追猎护卫
Embroidered Gloves	刺绣手套
Enameled Buckler	釉彩轻盾
Endothermic Buckler	吸热型轻盾
Energy Blade	能量之刃
Engraved Greatsword	符文巨剑
Engraved Hatchet	雕文战斧
Engraved Wand	符文法杖
Enthalpic Ring	炽能戒指
Estoc	穿甲刺剑
Etched Greatsword	术雕巨剑
Etched Hatchet	蚀刻战斧
Etched Kite Shield	刻文鸢盾
Eternal Burgonet	永恒坚盔
Eternal Sword	永恒之剑
Ethereal Blade	虚空飞刃
Ethereal Bow	虚灵之弓
Eventuality Rod	潜能之杖
Exhausting Spirit Shield	力竭魔盾
Exothermic Tower Shield	排热型塔盾
Exquisite Blade	精致之刃
Exquisite Leather	精制皮甲
Eye Gouger	刺眼钩
Ezomyte Axe	艾兹麦巨斧
Ezomyte Blade	艾兹麦巨剑
Ezomyte Burgonet	艾兹麦坚盔
Ezomyte Dagger	艾兹麦之匕
Ezomyte Spiked Shield	艾兹麦刺盾
Ezomyte Staff	艾兹麦长杖
Ezomyte Tower Shield	艾兹麦塔盾
Faithful Helmet	信仰之盔
Fancy Foil	华丽细剑
Fangjaw Talisman	齿鲨魔符
Farric Talisman	大地魔符
Faun's Horn	兽角法杖
Feathered Arrow Quiver	飞羽箭袋
Fencer Helm	击剑士之盔
Fenumal Talisman	暗夜魔符
Festival Mask	节庆之面
Fickle Spiritblade	无常魂刃
Field Lamellar	野战薄甲
Fiend Dagger	兽血短匕
Fingerless Silk Gloves	丝绸手套
Fir Round Shield	杉木圆盾
Fire Arrow Quiver	火灵箭袋
Fishscale Gauntlets	鱼鳞手套
Flame Hellion Talisman	烈炎地狱犬魔符
Flanged Mace	护体之锤
Flare Mace	明亮锤
Flashfire Blade	闪火刀
Flaying Knife	残体利刃
Fleshripper	裂肉者
Flickerflame Blade	火焰刀
Fluted Bascinet	全罩战盔
Focused Amulet	聚焦项链
Footman Sword	士兵巨剑
Formless Ring	无形戒指
Fossilised Spirit Shield	石化魔盾
Foul Staff	恶灵长杖
Foundry Bow	铸造弓
Fright Claw	恐惧之爪
Fright Maul	恐惧重锤
Frontier Leather	边戍皮甲
Frost Hellion Talisman	冰霜地狱犬魔符
Fugitive Boots	逃亡之靴
Fugitive Ring	逃亡戒指
Full Chainmail	连身锁甲
Full Dragonscale	连身龙鳞铠
Full Leather	连身皮甲
Full Plate	连身铠甲
Full Ringmail	连身环甲
Full Scale Armour	连身鳞甲
Full Wyrmscale	连身龙鳞战甲
Full Wyvernscale	连身腾龙鳞甲
Gale Crown	飓风之冠
Gargantuan Talisman	巨像魔符
Gavel	坚锤
Gemini Claw	双子战爪
Gemstone Sword	宝石之剑
General's Brigandine	将军铠甲
General's Helmet	将军战盔
Geodesic Ring	地线戒指
Ghostflame Blade	鬼火长剑
Giantslayer Helmet	巨人屠夫战盔
Gilded Axe	金柄之斧
Gilded Buckler	金面轻盾
Gilded Sallet	金面护盔
Girded Tower Shield	征战塔盾
Gladiator Helmet	角斗者之盔
Gladiator Plate	角斗重铠
Gladius	斗士长剑
Glass Shank	玻璃利片
Gloam Ring	戒指：薄暮
Glorious Leather	荣耀皮甲
Glorious Plate	荣耀战铠
Gnarled Branch	朽木之干
Goat's Horn	羊角法杖
Goathide Boots	羊皮短靴
Goathide Buckler	羊皮轻盾
Goathide Gloves	羊皮手套
Goatman Talisman	羊人魔符
Gold Amulet	帝金护身符
Gold Ring	金光戒指
Golden Blade	金色之刃
Golden Bracers	黄金臂甲
Golden Buckler	金阳轻盾
Golden Caligae	黄金缠鞋
Golden Flame	黄金圣炎
Golden Hoop	金环
Golden Kris	金光波刃
Golden Mantle	黄金战甲
Golden Mask	黄金之面
Golden Obi	金羽腰带
Golden Plate	金耀之铠
Golden Visage	金色面具
Golden Wreath	金黄花环
Goliath Gauntlets	巨灵护手
Goliath Greaves	巨灵胫甲
Goliath Talisman	巨人魔符
Gouger	穿体凿
Graceful Sword	权贵之剑
Grand Ringmail	雄壮环甲
Grappler	捕捉者
Grasping Mail	扼杀链甲
Great Crown	强化巨盔
Great Helmet	巨盔
Great Mallet	刚猛巨锤
Great Maw Talisman	巨大裂齿兽魔符
Great White Claw	白灵之爪
Greatwolf Talisman	狼王魔符
Grinning Fetish	远古之祭
Gripped Gloves	擒拿手套
Grizzly Pelt	灰熊皮盔
Grove Bow	丛林猎弓
Guarding Gauntlets	护卫手甲
Gut Ripper	裂脏钩
Gutting Knife	重伤短刀
Hammered Buckler	铆钉轻盾
Harbinger Bow	先驱者之弓
Harlequin Mask	鹰喙之面
Harmonic Spirit Shield	和谐魔盾
Harpy Rapier	魔喙细剑
Harpyskin Boots	鹰妖皮靴
Harpyskin Gloves	鹰妖皮手套
Haunted Bascinet	魂萦战盔
Headman's Sword	行刑巨剑
Headsman Axe	行刑巨斧
Heat-attuned Tower Shield	适热型塔盾
Heathen Wand	异徒法杖
Heavy Arrow Quiver	重矢箭袋
Heavy Belt	重革腰带
Heavy Quiver	重矢箭袋
Hedron Bow	多面弓
Helical Ring	螺纹戒指
Hellion's Paw	魔爪刃
Hexclaw Talisman	幻爪魔符
Highborn Bow	贵族之弓
Highborn Staff	贵族长杖
Highland Blade	高山重刃
Hollowpoint Dagger	折叠匕首
Holy Chainmail	圣语锁甲
Honed Cleaver	磨利砍刀
Hook Sword	钩爪剑
Horned Sceptre	犄角短杖
Horned Talisman	尖角魔符
Hubris Circlet	灵主之环
Hunter Hood	猎者之兜
Hussar Brigandine	轻骑锁甲
Hybrid Arachnid Talisman	混血异蛛魔符
Hydrascale Boots	火蝮鳞长靴
Hydrascale Gauntlets	火蝮鳞手套
Imbued Wand	魔性法杖
Imp Crown	小鬼之冠
Imp Dagger	魔性之刃
Impact Force Propagator	冲击之力扩散器
Imperial Bow	帝国之弓
Imperial Buckler	帝国轻盾
Imperial Claw	帝国战爪
Imperial Maul	帝国重锤
Imperial Skean	帝国短匕
Imperial Staff	帝国长杖
Infantry Brigandine	步兵锁甲
Infernal Axe	狱火之刃
Infernal Blade	炼狱刀
Infernal Sword	狱炎重剑
Infiltrator Boots	渗透者长靴
Infiltrator Mitts	渗透者护手
Iolite Ring	青石戒指
Iron Circlet	铁锻之冠
Iron Gauntlets	铁锻护手
Iron Greaves	铁锻胫甲
Iron Hat	粗铁盔
Iron Mask	铁锻之面
Iron Ring	锻铁戒指
Iron Sceptre	冷铁短杖
Iron Staff	铁锻长杖
Ironscale Boots	铁影长靴
Ironscale Gauntlets	铁影手套
Ironwood Buckler	钢木轻盾
Ivory Bow	象牙弓
Ivory Spirit Shield	象牙魔盾
Jade Amulet	翠玉护身符
Jade Chopper	碎玉大斧
Jade Hatchet	碎玉斧
Jagged Foil	锯状薄刃
Jagged Maul	狼牙重锤
Jasper Axe	灵玉斧
Jasper Chopper	灵玉巨斧
Jester Mask	弄臣之面
Jet Amulet	杰特护身符
Jet Ring	杰特戒指
Jewelled Foil	宝饰细剑
Jewellery Recombinator	珠宝重组器
Jingling Spirit Shield	灵相魔盾
Judgement Staff	审判长杖
Kaom's Greaves	冈姆胫甲
Kaom's Plate	冈姆的重铠
Karui Axe	卡鲁古斧
Karui Chopper	卡鲁巨斧
Karui Maul	卡鲁重锤
Karui Sceptre	卡鲁短杖
Keyblade	宝钥之刃
Kinetic Wand	念动法杖
Knight Helm	骑士之盔
Labrys	双影巨斧
Lacewood Spirit Shield	软橡魔盾
Lacquered Buckler	漆彩轻盾
Lacquered Garb	漆彩束衣
Lacquered Helmet	漆彩之盔
Laminated Kite Shield	合板鸢盾
Lapis Amulet	海玉护身符
Lathi	武术长杖
Latticed Ringmail	精制环甲
Layered Kite Shield	层板鸢盾
Lead Sceptre	铅铸短杖
Leather Belt	皮革腰带
Leather Cap	皮帽
Leather Hood	革兜
Leatherscale Boots	粗鳞皮靴
Legion Boots	军团长靴
Legion Gloves	军团手套
Legion Hammer	军团之锤
Legion Plate	军团战铠
Legion Sword	军团长剑
Leviathan Gauntlets	海怪护手
Leviathan Greaves	海怪胫甲
Leyline Gloves	雷线手套
Lich's Circlet	巫妖之冠
Light Brigandine	轻锁甲
Light Quiver	轻巧箭袋
Linden Kite Shield	椴木鸢盾
Lion Pelt	狮首皮盔
Lion Sword	狮爪巨剑
Lithe Blade	细刃
Lone Antler Talisman	孤角魔符
Long Bow	长弓
Long Staff	长杖
Longsword	大剑
Longtooth Talisman	长牙魔符
Lordly Plate	领主护铠
Loricated Ringmail	覆体环甲
Lunaris Circlet	月影之冠
Lynx Talisman	猞猁魔符
Maelström Staff	风暴长杖
Mage's Vestment	博学长衣
Magistrate Crown	行政者战冠
Magma Hound Talisman	熔岩猎犬魔符
Magmatic Tower Shield	熔岩塔盾
Mahogany Tower Shield	桃木塔盾
Majestic Pelt	威武皮盔
Majestic Plate	庄严之铠
Malign Fangs	恶毒之牙
Mallet	千斤锤
Maltreatment Axe	凌虐斧
Mandible Talisman	巨颚魔符
Manifold Ring	集成戒指
Maple Round Shield	枫木圆盾
Maraketh Bow	马拉克斯弓
Marble Amulet	大理石护身符
Marshall's Brigandine	元帅锁铠
Martyr Boots	先烈长靴
Martyr Gloves	先烈手套
Meatgrinder	戮魂重锤
Mechalarm Belt	警戒腰带
Mechanical Belt	机关腰带
Mesh Boots	网眼长靴
Mesh Gloves	网眼手套
Metadata/Items/Amulet/AmuletAtlas1	碧珠护身符
Metadata/Items/Amulet/AmuletAtlas2	大理石护身符
Metadata/Items/Amulet/AmuletAtlas3	海晶护符
Metadata/Items/Amulet/AmuletVictor1	杰特护身符
Metadata/Items/Amulets/Amulet1	海灵护身符
Metadata/Items/Amulets/Amulet10	黄晶护身符
Metadata/Items/Amulets/Amulet11	血色护身符
Metadata/Items/Amulets/Amulet12	潜能项链
Metadata/Items/Amulets/Amulet13	珠光项链
Metadata/Items/Amulets/Amulet2	珊瑚护身符
Metadata/Items/Amulets/Amulet3	琥珀护身符
Metadata/Items/Amulets/Amulet4	翠玉护身符
Metadata/Items/Amulets/Amulet5	海玉护身符
Metadata/Items/Amulets/Amulet6	帝金护身符
Metadata/Items/Amulets/Amulet7	黑曜护身符
Metadata/Items/Amulets/Amulet8	青玉护身符
Metadata/Items/Amulets/Amulet9	玛瑙护身符
Metadata/Items/Amulets/AmuletE1	星盘项链
Metadata/Items/Amulets/AmuletE2	朴实项链
Metadata/Items/Amulets/AmuletE3	聚焦项链
Metadata/Items/Amulets/AmuletRoyale1	黑曜护身符
Metadata/Items/Amulets/Talismans/Talisman1_1	黑牙魔符
Metadata/Items/Amulets/Talismans/Talisman1_10	巨颚魔符
Metadata/Items/Amulets/Talismans/Talisman1_11	虫蛹魔符
Metadata/Items/Amulets/Talismans/Talisman1_12	狂癫魔符
Metadata/Items/Amulets/Talismans/Talisman1_2	脊骨魔符
Metadata/Items/Amulets/Talismans/Talisman1_3	灰烬魔符
Metadata/Items/Amulets/Talismans/Talisman1_4	孤角魔符
Metadata/Items/Amulets/Talismans/Talisman1_5	深渊魔符
Metadata/Items/Amulets/Talismans/Talisman1_6	碎骨魔符
Metadata/Items/Amulets/Talismans/Talisman1_7	亡手魔符
Metadata/Items/Amulets/Talismans/Talisman1_8	不朽魔符
Metadata/Items/Amulets/Talismans/Talisman1_9	腐首魔符
Metadata/Items/Amulets/Talismans/Talisman2_1	幻爪魔符
Metadata/Items/Amulets/Talismans/Talisman2_2	皇骨魔符
Metadata/Items/Amulets/Talismans/Talisman2_3	亡爪魔符
Metadata/Items/Amulets/Talismans/Talisman2_4	断螈魔符
Metadata/Items/Amulets/Talismans/Talisman2_5	咒箍魔符
Metadata/Items/Amulets/Talismans/Talisman2_6_1	双子魔符
Metadata/Items/Amulets/Talismans/Talisman2_6_2	双子魔符
Metadata/Items/Amulets/Talismans/Talisman2_6_3	双子魔符
Metadata/Items/Amulets/Talismans/Talisman2_6_4	双子魔符
Metadata/Items/Amulets/Talismans/Talisman2_6_5	双子魔符
Metadata/Items/Amulets/Talismans/Talisman2_6_6	双子魔符
Metadata/Items/Amulets/Talismans/Talisman2_7	齿鲨魔符
Metadata/Items/Amulets/Talismans/Talisman2_8	尖角魔符
Metadata/Items/Amulets/Talismans/Talisman3_1	潜能魔符
Metadata/Items/Amulets/Talismans/Talisman3_2	三鼠魔符
Metadata/Items/Amulets/Talismans/Talisman3_3	双猴魔符
Metadata/Items/Amulets/Talismans/Talisman3_4	长牙魔符
Metadata/Items/Amulets/Talismans/Talisman3_5	死羽魔符
Metadata/Items/Amulets/Talismans/Talisman3_6_1	猴掌魔符
Metadata/Items/Amulets/Talismans/Talisman3_6_2	猴掌魔符
Metadata/Items/Amulets/Talismans/Talisman3_6_3	猴掌魔符
Metadata/Items/Amulets/Talismans/Talisman3_7	三手魔符
Metadata/Items/Amulets/Talismans/Talisman4	狼王魔符
Metadata/Items/Amulets/Talismans/TalismanBeast	巨像魔符
Metadata/Items/Amulets/Talismans/TalismanBlackMaw	黑牙魔符
Metadata/Items/Amulets/Talismans/TalismanBossBird	苍空魔符
Metadata/Items/Amulets/Talismans/TalismanBossCrab	深海魔符
Metadata/Items/Amulets/Talismans/TalismanBossSpider	暗夜魔符
Metadata/Items/Amulets/Talismans/TalismanBossTiger	大地魔符
Metadata/Items/Amulets/Talismans/TalismanBull	金牛魔符
Metadata/Items/Amulets/Talismans/TalismanCarrionQueen	食腐虫后魔符
Metadata/Items/Amulets/Talismans/TalismanChieftain	酋长魔符
Metadata/Items/Amulets/Talismans/TalismanCrab	野蛮巨蟹魔符
Metadata/Items/Amulets/Talismans/TalismanCrab2	蜘蛛蟹魔符
Metadata/Items/Amulets/Talismans/TalismanDevourer	吞噬者魔符
Metadata/Items/Amulets/Talismans/TalismanForestSnake	眼镜蛇魔符
Metadata/Items/Amulets/Talismans/TalismanFrog	巨大裂齿兽魔符
Metadata/Items/Amulets/Talismans/TalismanGemFrog	鸣蛙魔符
Metadata/Items/Amulets/Talismans/TalismanGoatman	羊人魔符
Metadata/Items/Amulets/Talismans/TalismanGreatwolf	狼王魔符
Metadata/Items/Amulets/Talismans/TalismanHellionFire	烈炎地狱犬魔符
Metadata/Items/Amulets/Talismans/TalismanHellionIce	冰霜地狱犬魔符
Metadata/Items/Amulets/Talismans/TalismanHound	熔岩猎犬魔符
Metadata/Items/Amulets/Talismans/TalismanIguana	龙蜥魔符
Metadata/Items/Amulets/Talismans/TalismanKiweth	反刍鸟魔符
Metadata/Items/Amulets/Talismans/TalismanLynx	猞猁魔符
Metadata/Items/Amulets/Talismans/TalismanMonkey	猿猴魔符
Metadata/Items/Amulets/Talismans/TalismanParasiticSquid	章鱼魔符
Metadata/Items/Amulets/Talismans/TalismanPitbull	斗牛犬魔符
Metadata/Items/Amulets/Talismans/TalismanPlagueSpider	瘟疫异蛛魔符
Metadata/Items/Amulets/Talismans/TalismanPlatedSpider	混血异蛛魔符
Metadata/Items/Amulets/Talismans/TalismanRhex	凶鸟魔符
Metadata/Items/Amulets/Talismans/TalismanRhoa	恐喙鸟魔符
Metadata/Items/Amulets/Talismans/TalismanSandLeaper	爬虫魔符
Metadata/Items/Amulets/Talismans/TalismanSandSnake	毒血蛇魔符
Metadata/Items/Amulets/Talismans/TalismanSandSpitter	喷砂爪蟹魔符
Metadata/Items/Amulets/Talismans/TalismanScorpion	毒蝎魔符
Metadata/Items/Amulets/Talismans/TalismanShieldCrab	附壳巨蟹魔符
Metadata/Items/Amulets/Talismans/TalismanSirenSpawn	乌贼魔符
Metadata/Items/Amulets/Talismans/TalismanSpider	黑寡妇魔符
Metadata/Items/Amulets/Talismans/TalismanSpiker	巨人魔符
Metadata/Items/Amulets/Talismans/TalismanSquid	守望者魔符
Metadata/Items/Amulets/Talismans/TalismanTiger	猛虎魔符
Metadata/Items/Amulets/Talismans/TalismanUrsa	熊战士魔符
Metadata/Items/Amulets/Talismans/TalismanVulture	秃鹫魔符
Metadata/Items/Amulets/Talismans/TalismanWolf	头狼魔符
Metadata/Items/Armours/BodyArmours/BodyDemigods1	黄金战甲
Metadata/Items/Armours/BodyArmours/BodyDex1	破旧外套
Metadata/Items/Armours/BodyArmours/BodyDex10	荣耀皮甲
Metadata/Items/Armours/BodyArmours/BodyDex11	光耀皮甲
Metadata/Items/Armours/BodyArmours/BodyDex12	死神之装
Metadata/Items/Armours/BodyArmours/BodyDex13	鲨皮之衣
Metadata/Items/Armours/BodyArmours/BodyDex14	命运皮甲
Metadata/Items/Armours/BodyArmours/BodyDex15	精制皮甲
Metadata/Items/Armours/BodyArmours/BodyDex16	星辰皮甲
Metadata/Items/Armours/BodyArmours/BodyDex17	刺客之装
Metadata/Items/Armours/BodyArmours/BodyDex18	至尊皮甲
Metadata/Items/Armours/BodyArmours/BodyDex19	星界皮甲
Metadata/Items/Armours/BodyArmours/BodyDex2	扣环皮甲
Metadata/Items/Armours/BodyArmours/BodyDex20	辛迪加之装
Metadata/Items/Armours/BodyArmours/BodyDex3	鹿皮外套
Metadata/Items/Armours/BodyArmours/BodyDex4	狂野部族皮甲
Metadata/Items/Armours/BodyArmours/BodyDex5	连身皮甲
Metadata/Items/Armours/BodyArmours/BodyDex6	日光皮甲
Metadata/Items/Armours/BodyArmours/BodyDex7	窃贼之装
Metadata/Items/Armours/BodyArmours/BodyDex8	鳗皮之衣
Metadata/Items/Armours/BodyArmours/BodyDex9	边戍皮甲
Metadata/Items/Armours/BodyArmours/BodyDexInt1	薄衬衣
Metadata/Items/Armours/BodyArmours/BodyDexInt10	绯红之衣
Metadata/Items/Armours/BodyArmours/BodyDexInt11	漆彩束衣
Metadata/Items/Armours/BodyArmours/BodyDexInt12	地穴战甲
Metadata/Items/Armours/BodyArmours/BodyDexInt13	哨兵之衣
Metadata/Items/Armours/BodyArmours/BodyDexInt14	映彩外套
Metadata/Items/Armours/BodyArmours/BodyDexInt15	血色之衣
Metadata/Items/Armours/BodyArmours/BodyDexInt16	狂虐者束衣
Metadata/Items/Armours/BodyArmours/BodyDexInt17	禁礼之甲
Metadata/Items/Armours/BodyArmours/BodyDexInt18	血痕之衣
Metadata/Items/Armours/BodyArmours/BodyDexInt19	刑罚者束衣
Metadata/Items/Armours/BodyArmours/BodyDexInt2	防水背心
Metadata/Items/Armours/BodyArmours/BodyDexInt20	幽魂之甲
Metadata/Items/Armours/BodyArmours/BodyDexInt3	长袖棉袄
Metadata/Items/Armours/BodyArmours/BodyDexInt4	防水外衣
Metadata/Items/Armours/BodyArmours/BodyDexInt5	炽红之衣
Metadata/Items/Armours/BodyArmours/BodyDexInt6	蜡封束衣
Metadata/Items/Armours/BodyArmours/BodyDexInt7	骨制战甲
Metadata/Items/Armours/BodyArmours/BodyDexInt8	菱纹外衣
Metadata/Items/Armours/BodyArmours/BodyDexInt9	滑布外套
Metadata/Items/Armours/BodyArmours/BodyInt1	简易之袍
Metadata/Items/Armours/BodyArmours/BodyInt10	咒者长衣
Metadata/Items/Armours/BodyArmours/BodyInt11	蛛丝之袍
Metadata/Items/Armours/BodyArmours/BodyInt12	灭世法衣
Metadata/Items/Armours/BodyArmours/BodyInt13	智者之袍
Metadata/Items/Armours/BodyArmours/BodyInt14	操灵者背心
Metadata/Items/Armours/BodyArmours/BodyInt15	秘术长衣
Metadata/Items/Armours/BodyArmours/BodyInt16	毒蛛丝之袍
Metadata/Items/Armours/BodyArmours/BodyInt17	瓦尔法衣
Metadata/Items/Armours/BodyArmours/BodyInt18	秘法长衣
Metadata/Items/Armours/BodyArmours/BodyInt19	夜纹之袍
Metadata/Items/Armours/BodyArmours/BodyInt2	绸缎背心
Metadata/Items/Armours/BodyArmours/BodyInt20	暮光法衣
Metadata/Items/Armours/BodyArmours/BodyInt3	学者之袍
Metadata/Items/Armours/BodyArmours/BodyInt4	丝绸之衣
Metadata/Items/Armours/BodyArmours/BodyInt5	博学长衣
Metadata/Items/Armours/BodyArmours/BodyInt6	丝质之袍
Metadata/Items/Armours/BodyArmours/BodyInt7	秘术法衣
Metadata/Items/Armours/BodyArmours/BodyInt8	贤者之袍
Metadata/Items/Armours/BodyArmours/BodyInt9	丝绒背心
Metadata/Items/Armours/BodyArmours/BodyStr1	铁制背心
Metadata/Items/Armours/BodyArmours/BodyStr10	日光之铠
Metadata/Items/Armours/BodyArmours/BodyStr11	决斗之铠
Metadata/Items/Armours/BodyArmours/BodyStr12	庄严之铠
Metadata/Items/Armours/BodyArmours/BodyStr13	金耀之铠
Metadata/Items/Armours/BodyArmours/BodyStr14	征战重铠
Metadata/Items/Armours/BodyArmours/BodyStr15	星芒战铠
Metadata/Items/Armours/BodyArmours/BodyStr16	角斗重铠
Metadata/Items/Armours/BodyArmours/BodyStr17	荣耀战铠
Metadata/Items/Armours/BodyArmours/BodyStr18	泰坦战铠
Metadata/Items/Armours/BodyArmours/BodyStr19	军团战铠
Metadata/Items/Armours/BodyArmours/BodyStr2	胸甲
Metadata/Items/Armours/BodyArmours/BodyStr20	皇家战铠
Metadata/Items/Armours/BodyArmours/BodyStr3	铜锻板甲
Metadata/Items/Armours/BodyArmours/BodyStr4	战争之铠
Metadata/Items/Armours/BodyArmours/BodyStr5	连身铠甲
Metadata/Items/Armours/BodyArmours/BodyStr6	斗者之铠
Metadata/Items/Armours/BodyArmours/BodyStr7	领主护铠
Metadata/Items/Armours/BodyArmours/BodyStr8	青铜铠甲
Metadata/Items/Armours/BodyArmours/BodyStr9	战铠
Metadata/Items/Armours/BodyArmours/BodyStrDex1	细鳞背心
Metadata/Items/Armours/BodyArmours/BodyStrDex10	连身龙鳞战甲
Metadata/Items/Armours/BodyArmours/BodyStrDex11	指挥者锁甲
Metadata/Items/Armours/BodyArmours/BodyStrDex12	争战鳞甲
Metadata/Items/Armours/BodyArmours/BodyStrDex13	龙鳞护甲
Metadata/Items/Armours/BodyArmours/BodyStrDex14	荒野锁铠
Metadata/Items/Armours/BodyArmours/BodyStrDex15	连身龙鳞铠
Metadata/Items/Armours/BodyArmours/BodyStrDex16	将军铠甲
Metadata/Items/Armours/BodyArmours/BodyStrDex17	胜利盔甲
Metadata/Items/Armours/BodyArmours/BodyStrDex18	连身腾龙鳞甲
Metadata/Items/Armours/BodyArmours/BodyStrDex19	元帅锁铠
Metadata/Items/Armours/BodyArmours/BodyStrDex2	轻锁甲
Metadata/Items/Armours/BodyArmours/BodyStrDex20	征服盔甲
Metadata/Items/Armours/BodyArmours/BodyStrDex3	合身鳞甲
Metadata/Items/Armours/BodyArmours/BodyStrDex4	步兵锁甲
Metadata/Items/Armours/BodyArmours/BodyStrDex5	连身鳞甲
Metadata/Items/Armours/BodyArmours/BodyStrDex6	战士锁甲
Metadata/Items/Armours/BodyArmours/BodyStrDex7	野战薄甲
Metadata/Items/Armours/BodyArmours/BodyStrDex8	龙鳞战甲
Metadata/Items/Armours/BodyArmours/BodyStrDex9	轻骑锁甲
Metadata/Items/Armours/BodyArmours/BodyStrDexInt1	祭礼束衣
Metadata/Items/Armours/BodyArmours/BodyStrDexInt2	扼杀链甲
Metadata/Items/Armours/BodyArmours/BodyStrInt1	锁链背心
Metadata/Items/Armours/BodyArmours/BodyStrInt10	华丽环甲
Metadata/Items/Armours/BodyArmours/BodyStrInt11	锁子长甲
Metadata/Items/Armours/BodyArmours/BodyStrInt12	虔诚链甲
Metadata/Items/Armours/BodyArmours/BodyStrInt13	覆体环甲
Metadata/Items/Armours/BodyArmours/BodyStrInt14	征战锁甲
Metadata/Items/Armours/BodyArmours/BodyStrInt15	权贵环甲
Metadata/Items/Armours/BodyArmours/BodyStrInt16	圣者链甲
Metadata/Items/Armours/BodyArmours/BodyStrInt17	圣洁锁甲
Metadata/Items/Armours/BodyArmours/BodyStrInt18	雄壮环甲
Metadata/Items/Armours/BodyArmours/BodyStrInt19	圣骑士链甲
Metadata/Items/Armours/BodyArmours/BodyStrInt2	链甲外衣
Metadata/Items/Armours/BodyArmours/BodyStrInt20	神圣锁甲
Metadata/Items/Armours/BodyArmours/BodyStrInt3	环甲外套
Metadata/Items/Armours/BodyArmours/BodyStrInt4	护体锁甲
Metadata/Items/Armours/BodyArmours/BodyStrInt5	连身环甲
Metadata/Items/Armours/BodyArmours/BodyStrInt6	连身锁甲
Metadata/Items/Armours/BodyArmours/BodyStrInt7	圣语锁甲
Metadata/Items/Armours/BodyArmours/BodyStrInt8	精制环甲
Metadata/Items/Armours/BodyArmours/BodyStrInt9	圣战锁甲
Metadata/Items/Armours/BodyArmours/BodyStrTemp	冈姆的重铠
Metadata/Items/Armours/Boots/BootsAtlas1	异色鞋(冰闪)
Metadata/Items/Armours/Boots/BootsAtlas2	异色鞋 (火冰)
Metadata/Items/Armours/Boots/BootsAtlas3	异色鞋 (火闪)
Metadata/Items/Armours/Boots/BootsAtlas4	逃亡之靴
Metadata/Items/Armours/Boots/BootsDemigods1	黄金缠鞋
Metadata/Items/Armours/Boots/BootsDescent1	飞羽便鞋
Metadata/Items/Armours/Boots/BootsDex1	生皮短靴
Metadata/Items/Armours/Boots/BootsDex10	鹰妖皮靴
Metadata/Items/Armours/Boots/BootsDex11	丝绒之靴
Metadata/Items/Armours/Boots/BootsDex2	羊皮短靴
Metadata/Items/Armours/Boots/BootsDex3	鹿皮短靴
Metadata/Items/Armours/Boots/BootsDex4	砂影短靴
Metadata/Items/Armours/Boots/BootsDex5	鳗皮短靴
Metadata/Items/Armours/Boots/BootsDex6	鲨皮短靴
Metadata/Items/Armours/Boots/BootsDex7	粗革短靴
Metadata/Items/Armours/Boots/BootsDex8	匿踪短靴
Metadata/Items/Armours/Boots/BootsDex9	迷踪短靴
Metadata/Items/Armours/Boots/BootsDexInt1	裹趾凉鞋
Metadata/Items/Armours/Boots/BootsDexInt10	渗透者长靴
Metadata/Items/Armours/Boots/BootsDexInt11	幻影长靴
Metadata/Items/Armours/Boots/BootsDexInt2	扣环短靴
Metadata/Items/Armours/Boots/BootsDexInt3	环带长靴
Metadata/Items/Armours/Boots/BootsDexInt4	缚足长靴
Metadata/Items/Armours/Boots/BootsDexInt5	猎人之靴
Metadata/Items/Armours/Boots/BootsDexInt6	伏击之靴
Metadata/Items/Armours/Boots/BootsDexInt7	禁礼之靴
Metadata/Items/Armours/Boots/BootsDexInt8	刺客之靴
Metadata/Items/Armours/Boots/BootsDexInt9	暗影者长靴
Metadata/Items/Armours/Boots/BootsDexRitual1	唤云之靴
Metadata/Items/Armours/Boots/BootsDexRitual2	破风之靴
Metadata/Items/Armours/Boots/BootsDexRitual3	御风之靴
Metadata/Items/Armours/Boots/BootsExpedition1	符文胫甲
Metadata/Items/Armours/Boots/BootsExpedition2	符文护腿
Metadata/Items/Armours/Boots/BootsExpedition3	符文战靴
Metadata/Items/Armours/Boots/BootsInt1	羊毛之鞋
Metadata/Items/Armours/Boots/BootsInt10	贤者便鞋
Metadata/Items/Armours/Boots/BootsInt11	咒士之靴
Metadata/Items/Armours/Boots/BootsInt2	丝绒便鞋
Metadata/Items/Armours/Boots/BootsInt3	丝绸便鞋
Metadata/Items/Armours/Boots/BootsInt4	学者长靴
Metadata/Items/Armours/Boots/BootsInt5	缎布便鞋
Metadata/Items/Armours/Boots/BootsInt6	绣布便鞋
Metadata/Items/Armours/Boots/BootsInt7	咒者长靴
Metadata/Items/Armours/Boots/BootsInt8	秘术便鞋
Metadata/Items/Armours/Boots/BootsInt9	术士长靴
Metadata/Items/Armours/Boots/BootsIntRitual1	踏暮之鞋
Metadata/Items/Armours/Boots/BootsIntRitual2	夜风之鞋
Metadata/Items/Armours/Boots/BootsIntRitual3	探梦之鞋
Metadata/Items/Armours/Boots/BootsStr1	铁锻胫甲
Metadata/Items/Armours/Boots/BootsStr10	先驱胫甲
Metadata/Items/Armours/Boots/BootsStr11	海怪胫甲
Metadata/Items/Armours/Boots/BootsStr2	冷钢胫甲
Metadata/Items/Armours/Boots/BootsStr3	坚铁胫甲
Metadata/Items/Armours/Boots/BootsStr4	强化胫甲
Metadata/Items/Armours/Boots/BootsStr5	古钢胫甲
Metadata/Items/Armours/Boots/BootsStr6	远古胫甲
Metadata/Items/Armours/Boots/BootsStr7	巨灵胫甲
Metadata/Items/Armours/Boots/BootsStr8	瓦尔胫甲
Metadata/Items/Armours/Boots/BootsStr9	巨人胫甲
Metadata/Items/Armours/Boots/BootsStrDex1	粗鳞皮靴
Metadata/Items/Armours/Boots/BootsStrDex10	腾龙鳞长靴
Metadata/Items/Armours/Boots/BootsStrDex2	铁影长靴
Metadata/Items/Armours/Boots/BootsStrDex3	铜影长靴
Metadata/Items/Armours/Boots/BootsStrDex4	钢影长靴
Metadata/Items/Armours/Boots/BootsStrDex5	蛇鳞长靴
Metadata/Items/Armours/Boots/BootsStrDex6	地蝮鳞长靴
Metadata/Items/Armours/Boots/BootsStrDex7	火蝮鳞长靴
Metadata/Items/Armours/Boots/BootsStrDex8	龙鳞长靴
Metadata/Items/Armours/Boots/BootsStrDex9	奇美拉鳞长靴
Metadata/Items/Armours/Boots/BootsStrInt1	链甲长靴
Metadata/Items/Armours/Boots/BootsStrInt10	圣骑士长靴
Metadata/Items/Armours/Boots/BootsStrInt2	环甲筒靴
Metadata/Items/Armours/Boots/BootsStrInt3	网眼长靴
Metadata/Items/Armours/Boots/BootsStrInt4	仪式短靴
Metadata/Items/Armours/Boots/BootsStrInt5	狂热者长靴
Metadata/Items/Armours/Boots/BootsStrInt6	战士之靴
Metadata/Items/Armours/Boots/BootsStrInt7	军团长靴
Metadata/Items/Armours/Boots/BootsStrInt8	圣战长靴
Metadata/Items/Armours/Boots/BootsStrInt9	先烈长靴
Metadata/Items/Armours/Boots/BootsStrRitual1	劣金之履
Metadata/Items/Armours/Boots/BootsStrRitual2	乌钢之履
Metadata/Items/Armours/Boots/BootsStrRitual3	踏烟之履
Metadata/Items/Armours/Boots/BootsStrTemp	冈姆胫甲
Metadata/Items/Armours/Gloves/GlovesAtlasDex	擒拿手套
Metadata/Items/Armours/Gloves/GlovesAtlasInt	丝绸手套
Metadata/Items/Armours/Gloves/GlovesAtlasStr	扣钉手套
Metadata/Items/Armours/Gloves/GlovesAtlasStrInt	药剂师手套
Metadata/Items/Armours/Gloves/GlovesDemigods1	黄金臂甲
Metadata/Items/Armours/Gloves/GlovesDex1	生皮手套
Metadata/Items/Armours/Gloves/GlovesDex10	鹰妖皮手套
Metadata/Items/Armours/Gloves/GlovesDex11	丝绒手套
Metadata/Items/Armours/Gloves/GlovesDex2	羊皮手套
Metadata/Items/Armours/Gloves/GlovesDex3	鹿皮手套
Metadata/Items/Armours/Gloves/GlovesDex4	砂影手套
Metadata/Items/Armours/Gloves/GlovesDex5	鳗皮手套
Metadata/Items/Armours/Gloves/GlovesDex6	鲨皮手套
Metadata/Items/Armours/Gloves/GlovesDex7	粗革手套
Metadata/Items/Armours/Gloves/GlovesDex8	匿踪手套
Metadata/Items/Armours/Gloves/GlovesDex9	迷踪手套
Metadata/Items/Armours/Gloves/GlovesDexInt1	裹趾护手
Metadata/Items/Armours/Gloves/GlovesDexInt10	幻影护手
Metadata/Items/Armours/Gloves/GlovesDexInt2	扣环护手
Metadata/Items/Armours/Gloves/GlovesDexInt3	环带护手
Metadata/Items/Armours/Gloves/GlovesDexInt4	猎人护手
Metadata/Items/Armours/Gloves/GlovesDexInt5	伏击护手
Metadata/Items/Armours/Gloves/GlovesDexInt6	禁礼护手
Metadata/Items/Armours/Gloves/GlovesDexInt7	刺客护手
Metadata/Items/Armours/Gloves/GlovesDexInt8	暗影者护手
Metadata/Items/Armours/Gloves/GlovesDexInt9	渗透者护手
Metadata/Items/Armours/Gloves/GlovesDexRitual1	工匠手套
Metadata/Items/Armours/Gloves/GlovesDexRitual2	学徒手套
Metadata/Items/Armours/Gloves/GlovesDexRitual3	布陷者手套
Metadata/Items/Armours/Gloves/GlovesExpedition1	符文手套
Metadata/Items/Armours/Gloves/GlovesExpedition2	符文笼手
Metadata/Items/Armours/Gloves/GlovesExpedition3	符文手甲
Metadata/Items/Armours/Gloves/GlovesInt1	羊毛手套
Metadata/Items/Armours/Gloves/GlovesInt10	贤者手套
Metadata/Items/Armours/Gloves/GlovesInt11	咒士手套
Metadata/Items/Armours/Gloves/GlovesInt2	丝绒手套
Metadata/Items/Armours/Gloves/GlovesInt3	丝绸手套
Metadata/Items/Armours/Gloves/GlovesInt4	刺绣手套
Metadata/Items/Armours/Gloves/GlovesInt5	缎布手套
Metadata/Items/Armours/Gloves/GlovesInt6	绣布手套
Metadata/Items/Armours/Gloves/GlovesInt7	咒者手套
Metadata/Items/Armours/Gloves/GlovesInt8	秘术手套
Metadata/Items/Armours/Gloves/GlovesInt9	术士手套
Metadata/Items/Armours/Gloves/GlovesIntRitual1	雷线手套
Metadata/Items/Armours/Gloves/GlovesIntRitual2	灵风手套
Metadata/Items/Armours/Gloves/GlovesIntRitual3	枢纽手套
Metadata/Items/Armours/Gloves/GlovesStr1	铁锻护手
Metadata/Items/Armours/Gloves/GlovesStr10	先驱护手
Metadata/Items/Armours/Gloves/GlovesStr11	海怪护手
Metadata/Items/Armours/Gloves/GlovesStr2	坚铁护手
Metadata/Items/Armours/Gloves/GlovesStr3	青铜护手
Metadata/Items/Armours/Gloves/GlovesStr4	冷钢护手
Metadata/Items/Armours/Gloves/GlovesStr5	古钢护手
Metadata/Items/Armours/Gloves/GlovesStr6	远古护手
Metadata/Items/Armours/Gloves/GlovesStr7	巨灵护手
Metadata/Items/Armours/Gloves/GlovesStr8	瓦尔护手
Metadata/Items/Armours/Gloves/GlovesStr9	巨人护手
Metadata/Items/Armours/Gloves/GlovesStrDex1	鱼鳞手套
Metadata/Items/Armours/Gloves/GlovesStrDex10	腾龙鳞手套
Metadata/Items/Armours/Gloves/GlovesStrDex2	铁影手套
Metadata/Items/Armours/Gloves/GlovesStrDex3	铜影手套
Metadata/Items/Armours/Gloves/GlovesStrDex4	钢影护手
Metadata/Items/Armours/Gloves/GlovesStrDex5	蛇鳞手套
Metadata/Items/Armours/Gloves/GlovesStrDex6	蝮鳞手套
Metadata/Items/Armours/Gloves/GlovesStrDex7	火蝮鳞手套
Metadata/Items/Armours/Gloves/GlovesStrDex8	龙鳞手套
Metadata/Items/Armours/Gloves/GlovesStrDex9	奇美拉鳞手套
Metadata/Items/Armours/Gloves/GlovesStrInt1	链甲手套
Metadata/Items/Armours/Gloves/GlovesStrInt10	圣骑士手套
Metadata/Items/Armours/Gloves/GlovesStrInt2	环甲手套
Metadata/Items/Armours/Gloves/GlovesStrInt3	网眼手套
Metadata/Items/Armours/Gloves/GlovesStrInt4	仪式手套
Metadata/Items/Armours/Gloves/GlovesStrInt5	狂热者手套
Metadata/Items/Armours/Gloves/GlovesStrInt6	战士手套
Metadata/Items/Armours/Gloves/GlovesStrInt7	军团手套
Metadata/Items/Armours/Gloves/GlovesStrInt8	圣战手套
Metadata/Items/Armours/Gloves/GlovesStrInt9	先烈手套
Metadata/Items/Armours/Gloves/GlovesStrRitual1	历战手甲
Metadata/Items/Armours/Gloves/GlovesStrRitual2	护卫手甲
Metadata/Items/Armours/Gloves/GlovesStrRitual3	御敌护手
Metadata/Items/Armours/Helmets/HelmetAtlas1	唤骨头盔
Metadata/Items/Armours/Helmets/HelmetDemigods1	金色面具
Metadata/Items/Armours/Helmets/HelmetDex1	皮帽
Metadata/Items/Armours/Helmets/HelmetDex10	狮首皮盔
Metadata/Items/Armours/Helmets/HelmetDex11	恐兽皮盔
Metadata/Items/Armours/Helmets/HelmetDex12	灰熊皮盔
Metadata/Items/Armours/Helmets/HelmetDex13	威武皮盔
Metadata/Items/Armours/Helmets/HelmetDex2	三角帽
Metadata/Items/Armours/Helmets/HelmetDex3	革兜
Metadata/Items/Armours/Helmets/HelmetDex4	狼首皮盔
Metadata/Items/Armours/Helmets/HelmetDex5	猎者之兜
Metadata/Items/Armours/Helmets/HelmetDex6	贵族三角帽
Metadata/Items/Armours/Helmets/HelmetDex7	熊首皮盔
Metadata/Items/Armours/Helmets/HelmetDex8	绸缎之兜
Metadata/Items/Armours/Helmets/HelmetDex9	罪者之帽
Metadata/Items/Armours/Helmets/HelmetDexInt1	幽惧之面
Metadata/Items/Armours/Helmets/HelmetDexInt10	瓦尔之面
Metadata/Items/Armours/Helmets/HelmetDexInt11	弑神之面
Metadata/Items/Armours/Helmets/HelmetDexInt12	弄臣之面
Metadata/Items/Armours/Helmets/HelmetDexInt13	上古之面
Metadata/Items/Armours/Helmets/HelmetDexInt14	刑罚者之面
Metadata/Items/Armours/Helmets/HelmetDexInt2	疫灾之面
Metadata/Items/Armours/Helmets/HelmetDexInt3	铁锻之面
Metadata/Items/Armours/Helmets/HelmetDexInt4	节庆之面
Metadata/Items/Armours/Helmets/HelmetDexInt5	黄金之面
Metadata/Items/Armours/Helmets/HelmetDexInt6	祸鸦之面
Metadata/Items/Armours/Helmets/HelmetDexInt7	无情之面
Metadata/Items/Armours/Helmets/HelmetDexInt8	弑君之面
Metadata/Items/Armours/Helmets/HelmetDexInt9	鹰喙之面
Metadata/Items/Armours/Helmets/HelmetDexIntRitual1	飓风之冠
Metadata/Items/Armours/Helmets/HelmetDexIntRitual2	寒冬之冠
Metadata/Items/Armours/Helmets/HelmetDexIntRitual3	暴雪之冠
Metadata/Items/Armours/Helmets/HelmetExpedition1	符文头盔
Metadata/Items/Armours/Helmets/HelmetExpedition2	符文之冠
Metadata/Items/Armours/Helmets/HelmetExpedition3	符文王冠
Metadata/Items/Armours/Helmets/HelmetInt1	藤蔓之冠
Metadata/Items/Armours/Helmets/HelmetInt10	灵能之笼
Metadata/Items/Armours/Helmets/HelmetInt11	灵主之环
Metadata/Items/Armours/Helmets/HelmetInt12	月辉之冠
Metadata/Items/Armours/Helmets/HelmetInt13	阳炎之冠
Metadata/Items/Armours/Helmets/HelmetInt14	巫妖之冠
Metadata/Items/Armours/Helmets/HelmetInt2	铁锻之冠
Metadata/Items/Armours/Helmets/HelmetInt3	刑罚头笼
Metadata/Items/Armours/Helmets/HelmetInt4	祭仪之冠
Metadata/Items/Armours/Helmets/HelmetInt5	灵骨之冠
Metadata/Items/Armours/Helmets/HelmetInt6	月影之冠
Metadata/Items/Armours/Helmets/HelmetInt7	冷钢之冠
Metadata/Items/Armours/Helmets/HelmetInt8	操灵者之冠
Metadata/Items/Armours/Helmets/HelmetInt9	日耀之冠
Metadata/Items/Armours/Helmets/HelmetStr1	粗铁盔
Metadata/Items/Armours/Helmets/HelmetStr10	皇室坚盔
Metadata/Items/Armours/Helmets/HelmetStr11	永恒坚盔
Metadata/Items/Armours/Helmets/HelmetStr12	将军战盔
Metadata/Items/Armours/Helmets/HelmetStr13	霸王战盔
Metadata/Items/Armours/Helmets/HelmetStr14	巨人屠夫战盔
Metadata/Items/Armours/Helmets/HelmetStr2	锥顶盔
Metadata/Items/Armours/Helmets/HelmetStr3	轻骑盔
Metadata/Items/Armours/Helmets/HelmetStr4	护面盔
Metadata/Items/Armours/Helmets/HelmetStr5	角斗者之盔
Metadata/Items/Armours/Helmets/HelmetStr6	掠夺者之盔
Metadata/Items/Armours/Helmets/HelmetStr7	破城之盔
Metadata/Items/Armours/Helmets/HelmetStr8	萨姆尼盔
Metadata/Items/Armours/Helmets/HelmetStr9	艾兹麦坚盔
Metadata/Items/Armours/Helmets/HelmetStrDex1	残破之盔
Metadata/Items/Armours/Helmets/HelmetStrDex10	梦魇战盔
Metadata/Items/Armours/Helmets/HelmetStrDex11	骑士之盔
Metadata/Items/Armours/Helmets/HelmetStrDex12	征服之盔
Metadata/Items/Armours/Helmets/HelmetStrDex13	魂萦战盔
Metadata/Items/Armours/Helmets/HelmetStrDex2	轻铁护盔
Metadata/Items/Armours/Helmets/HelmetStrDex3	清视护盔
Metadata/Items/Armours/Helmets/HelmetStrDex4	金面护盔
Metadata/Items/Armours/Helmets/HelmetStrDex5	精兵之盔
Metadata/Items/Armours/Helmets/HelmetStrDex6	击剑士之盔
Metadata/Items/Armours/Helmets/HelmetStrDex7	漆彩之盔
Metadata/Items/Armours/Helmets/HelmetStrDex8	全罩战盔
Metadata/Items/Armours/Helmets/HelmetStrDex9	猪面头盔
Metadata/Items/Armours/Helmets/HelmetStrDexRitual1	悲伤面具
Metadata/Items/Armours/Helmets/HelmetStrDexRitual2	赎罪面具
Metadata/Items/Armours/Helmets/HelmetStrDexRitual3	忏悔面具
Metadata/Items/Armours/Helmets/HelmetStrInt1	锈铁链盔
Metadata/Items/Armours/Helmets/HelmetStrInt10	领主战冠
Metadata/Items/Armours/Helmets/HelmetStrInt11	信仰之盔
Metadata/Items/Armours/Helmets/HelmetStrInt12	圣骑士头冠
Metadata/Items/Armours/Helmets/HelmetStrInt13	神启头冠
Metadata/Items/Armours/Helmets/HelmetStrInt2	士兵之盔
Metadata/Items/Armours/Helmets/HelmetStrInt3	巨盔
Metadata/Items/Armours/Helmets/HelmetStrInt4	圣战之盔
Metadata/Items/Armours/Helmets/HelmetStrInt5	战意之盔
Metadata/Items/Armours/Helmets/HelmetStrInt6	热战之盔
Metadata/Items/Armours/Helmets/HelmetStrInt7	强化巨盔
Metadata/Items/Armours/Helmets/HelmetStrInt8	行政者战冠
Metadata/Items/Armours/Helmets/HelmetStrInt9	箴言战冠
Metadata/Items/Armours/Helmets/HelmetStrIntRitual1	小鬼之冠
Metadata/Items/Armours/Helmets/HelmetStrIntRitual2	恶魔之冠
Metadata/Items/Armours/Helmets/HelmetStrIntRitual3	大恶魔之冠
Metadata/Items/Armours/Helmets/HelmetWreath1	金黄花环
Metadata/Items/Armours/Shields/ShieldDemigods	黄金圣炎
Metadata/Items/Armours/Shields/ShieldDex1	羊皮轻盾
Metadata/Items/Armours/Shields/ShieldDex10	斗者轻盾
Metadata/Items/Armours/Shields/ShieldDex11	金阳轻盾
Metadata/Items/Armours/Shields/ShieldDex12	钢木轻盾
Metadata/Items/Armours/Shields/ShieldDex13	漆彩轻盾
Metadata/Items/Armours/Shields/ShieldDex14	瓦尔轻盾
Metadata/Items/Armours/Shields/ShieldDex15	圣战轻盾
Metadata/Items/Armours/Shields/ShieldDex16	帝国轻盾
Metadata/Items/Armours/Shields/ShieldDex2	松木轻盾
Metadata/Items/Armours/Shields/ShieldDex3	彩绘轻盾
Metadata/Items/Armours/Shields/ShieldDex4	铆钉轻盾
Metadata/Items/Armours/Shields/ShieldDex5	战争轻盾
Metadata/Items/Armours/Shields/ShieldDex6	金面轻盾
Metadata/Items/Armours/Shields/ShieldDex7	橡木轻盾
Metadata/Items/Armours/Shields/ShieldDex8	釉彩轻盾
Metadata/Items/Armours/Shields/ShieldDex9	波纹轻盾
Metadata/Items/Armours/Shields/ShieldDexE1	吸热型轻盾
Metadata/Items/Armours/Shields/ShieldDexE2	极地轻盾
Metadata/Items/Armours/Shields/ShieldDexE3	适寒型轻盾
Metadata/Items/Armours/Shields/ShieldDexInt1	尖木刺盾
Metadata/Items/Armours/Shields/ShieldDexInt10	桤木刺盾
Metadata/Items/Armours/Shields/ShieldDexInt11	艾兹麦刺盾
Metadata/Items/Armours/Shields/ShieldDexInt12	钢镜刺盾
Metadata/Items/Armours/Shields/ShieldDexInt13	霸者刺盾
Metadata/Items/Armours/Shields/ShieldDexInt2	朽木刺盾
Metadata/Items/Armours/Shields/ShieldDexInt3	合金刺盾
Metadata/Items/Armours/Shields/ShieldDexInt4	冷芒刺盾
Metadata/Items/Armours/Shields/ShieldDexInt5	华丽刺盾
Metadata/Items/Armours/Shields/ShieldDexInt6	红木刺盾
Metadata/Items/Armours/Shields/ShieldDexInt7	复合刺盾
Metadata/Items/Armours/Shields/ShieldDexInt8	光辉刺盾
Metadata/Items/Armours/Shields/ShieldDexInt9	王权刺盾
Metadata/Items/Armours/Shields/ShieldInt1	残枝魔盾
Metadata/Items/Armours/Shields/ShieldInt10	魂相魔盾
Metadata/Items/Armours/Shields/ShieldInt11	暗金魔盾
Metadata/Items/Armours/Shields/ShieldInt12	软橡魔盾
Metadata/Items/Armours/Shields/ShieldInt13	石化魔盾
Metadata/Items/Armours/Shields/ShieldInt14	瓦尔魔盾
Metadata/Items/Armours/Shields/ShieldInt15	和谐魔盾
Metadata/Items/Armours/Shields/ShieldInt16	巨人魔盾
Metadata/Items/Armours/Shields/ShieldInt2	紫衫魔盾
Metadata/Items/Armours/Shields/ShieldInt3	骨制魔盾
Metadata/Items/Armours/Shields/ShieldInt4	环形魔盾
Metadata/Items/Armours/Shields/ShieldInt5	灵相魔盾
Metadata/Items/Armours/Shields/ShieldInt6	铜锻魔盾
Metadata/Items/Armours/Shields/ShieldInt7	桃木魔盾
Metadata/Items/Armours/Shields/ShieldInt8	象牙魔盾
Metadata/Items/Armours/Shields/ShieldInt9	远古魔盾
Metadata/Items/Armours/Shields/ShieldIntE1	力竭魔盾
Metadata/Items/Armours/Shields/ShieldIntE2	归纳魔盾
Metadata/Items/Armours/Shields/ShieldIntE3	适应型魔盾
Metadata/Items/Armours/Shields/ShieldStr1	朽木塔盾
Metadata/Items/Armours/Shields/ShieldStr10	青铜塔盾
Metadata/Items/Armours/Shields/ShieldStr11	征战塔盾
Metadata/Items/Armours/Shields/ShieldStr12	荣冠塔盾
Metadata/Items/Armours/Shields/ShieldStr13	粗革塔盾
Metadata/Items/Armours/Shields/ShieldStr14	乌木塔盾
Metadata/Items/Armours/Shields/ShieldStr15	艾兹麦塔盾
Metadata/Items/Armours/Shields/ShieldStr16	巨型塔盾
Metadata/Items/Armours/Shields/ShieldStr17	坚毅塔盾
Metadata/Items/Armours/Shields/ShieldStr2	斑驳塔盾
Metadata/Items/Armours/Shields/ShieldStr3	生皮塔盾
Metadata/Items/Armours/Shields/ShieldStr4	松木塔盾
Metadata/Items/Armours/Shields/ShieldStr5	铜锻塔盾
Metadata/Items/Armours/Shields/ShieldStr6	强化塔盾
Metadata/Items/Armours/Shields/ShieldStr7	彩绘塔盾
Metadata/Items/Armours/Shields/ShieldStr8	鹿皮塔盾
Metadata/Items/Armours/Shields/ShieldStr9	桃木塔盾
Metadata/Items/Armours/Shields/ShieldStrDex1	朽木圆盾
Metadata/Items/Armours/Shields/ShieldStrDex10	柚木圆盾
Metadata/Items/Armours/Shields/ShieldStrDex11	棘刺圆盾
Metadata/Items/Armours/Shields/ShieldStrDex12	祭者圆盾
Metadata/Items/Armours/Shields/ShieldStrDex13	权贵圆盾
Metadata/Items/Armours/Shields/ShieldStrDex2	杉木圆盾
Metadata/Items/Armours/Shields/ShieldStrDex3	铆钉圆盾
Metadata/Items/Armours/Shields/ShieldStrDex4	炽红圆盾
Metadata/Items/Armours/Shields/ShieldStrDex5	光辉圆盾
Metadata/Items/Armours/Shields/ShieldStrDex6	枫木圆盾
Metadata/Items/Armours/Shields/ShieldStrDex7	尖刺圆盾
Metadata/Items/Armours/Shields/ShieldStrDex8	绯红圆盾
Metadata/Items/Armours/Shields/ShieldStrDex9	古代圆盾
Metadata/Items/Armours/Shields/ShieldStrE1	排热型塔盾
Metadata/Items/Armours/Shields/ShieldStrE2	熔岩塔盾
Metadata/Items/Armours/Shields/ShieldStrE3	适热型塔盾
Metadata/Items/Armours/Shields/ShieldStrInt1	朽木鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt10	圣记鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt11	斗士鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt12	厚装鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt13	威能鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt2	椴木鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt3	强化鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt4	层板鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt5	祭仪鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt6	刻文鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt7	冷钢鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt8	合板鸢盾
Metadata/Items/Armours/Shields/ShieldStrInt9	天使鸢盾
Metadata/Items/Belts/Belt1	素布腰带
Metadata/Items/Belts/Belt2	扣链腰带
Metadata/Items/Belts/Belt3	皮革腰带
Metadata/Items/Belts/Belt4	重革腰带
Metadata/Items/Belts/Belt5	饰布腰带
Metadata/Items/Belts/Belt6	扣钉腰带
Metadata/Items/Belts/BeltAbyss	深渊腰带
Metadata/Items/Belts/BeltAtlas1	先锋腰带
Metadata/Items/Belts/BeltAtlas2	水晶腰带
Metadata/Items/Belts/BeltDemigods1	金羽腰带
Metadata/Items/Belts/BeltE1	低酿腰带
Metadata/Items/Belts/BeltE2	警戒腰带
Metadata/Items/Belts/BeltE3	机关腰带
Metadata/Items/Belts/BeltFaridun	细线腰带
Metadata/Items/Belts/BeltRoyale1	皮革腰带
Metadata/Items/Belts/BeltRoyale2	重革腰带
Metadata/Items/Belts/BeltRoyale3	饰布腰带
Metadata/Items/Currency/SentinelCurrencyAddMod	增强力量核心
Metadata/Items/Currency/SentinelCurrencyArmour	护甲重组器
Metadata/Items/Currency/SentinelCurrencyBasic	力量核心
Metadata/Items/Currency/SentinelCurrencyJewellery	珠宝重组器
Metadata/Items/Currency/SentinelCurrencyMutate	变换力量核心
Metadata/Items/Currency/SentinelCurrencyUpgradeMod	放大力量核心
Metadata/Items/Currency/SentinelCurrencyWeapon	武器重组器
Metadata/Items/Quivers/Quiver1	火焰箭袋
Metadata/Items/Quivers/Quiver10	火灵箭袋
Metadata/Items/Quivers/Quiver11	宽矢箭袋
Metadata/Items/Quivers/Quiver12	穿射箭袋
Metadata/Items/Quivers/Quiver13	刺锋箭袋
Metadata/Items/Quivers/Quiver14	华美箭袋
Metadata/Items/Quivers/Quiver2	冰晶箭袋
Metadata/Items/Quivers/Quiver3	电光箭袋
Metadata/Items/Quivers/Quiver4	重矢箭袋
Metadata/Items/Quivers/Quiver5	轻巧箭袋
Metadata/Items/Quivers/Quiver6	锯齿箭袋
Metadata/Items/Quivers/Quiver7	双锋箭袋
Metadata/Items/Quivers/Quiver8	鲨齿箭袋
Metadata/Items/Quivers/Quiver9	钝矢箭袋
Metadata/Items/Quivers/QuiverAtlas1	火炮箭袋
Metadata/Items/Quivers/QuiverDescent	锯齿箭袋
Metadata/Items/Quivers/QuiverNew1	锯齿箭袋
Metadata/Items/Quivers/QuiverNew10	宽矢箭袋
Metadata/Items/Quivers/QuiverNew11	恶矢箭袋
Metadata/Items/Quivers/QuiverNew12	重矢箭袋
Metadata/Items/Quivers/QuiverNew13	原矢箭袋
Metadata/Items/Quivers/QuiverNew2	火灵箭袋
Metadata/Items/Quivers/QuiverNew3	鲨齿箭袋
Metadata/Items/Quivers/QuiverNew4	飞羽箭袋
Metadata/Items/Quivers/QuiverNew5	穿射箭袋
Metadata/Items/Quivers/QuiverNew6	钝矢箭袋
Metadata/Items/Quivers/QuiverNew7	双锋箭袋
Metadata/Items/Quivers/QuiverNew8	刺锋箭袋
Metadata/Items/Quivers/QuiverNew9	燃矢箭袋
Metadata/Items/Rings/BreachRing	裂隙戒指
Metadata/Items/Rings/MirrorRing	戒指
Metadata/Items/Rings/Ring1	锻铁戒指
Metadata/Items/Rings/Ring10	紫晶戒指
Metadata/Items/Rings/Ring11	宝钻戒指
Metadata/Items/Rings/Ring12	双玉戒指
Metadata/Items/Rings/Ring13	双玉戒指
Metadata/Items/Rings/Ring14	双玉戒指
Metadata/Items/Rings/Ring15	潜能之戒
Metadata/Items/Rings/Ring16	骨环
Metadata/Items/Rings/Ring2	珊瑚戒指
Metadata/Items/Rings/Ring3	海灵戒指
Metadata/Items/Rings/Ring4	金光戒指
Metadata/Items/Rings/Ring5	黄玉戒指
Metadata/Items/Rings/Ring6	蓝玉戒指
Metadata/Items/Rings/Ring7	红玉戒指
Metadata/Items/Rings/Ring8	三相戒指
Metadata/Items/Rings/Ring9	月光石戒指
Metadata/Items/Rings/RingAtlas1	合金戒指
Metadata/Items/Rings/RingAtlas2	蛋白石戒指
Metadata/Items/Rings/RingAtlas3	朱砂之戒
Metadata/Items/Rings/RingAtlas4	天蓝之戒
Metadata/Items/Rings/RingAtlas5	青石戒指
Metadata/Items/Rings/RingB1	冰凝戒指
Metadata/Items/Rings/RingB2	炽能戒指
Metadata/Items/Rings/RingB3	突触戒指
Metadata/Items/Rings/RingB4	有机戒指
Metadata/Items/Rings/RingB5	逃亡戒指
Metadata/Items/Rings/RingB6	无形戒指
Metadata/Items/Rings/RingDemigods1	金环
Metadata/Items/Rings/RingE1	齿轮戒指
Metadata/Items/Rings/RingE2	地线戒指
Metadata/Items/Rings/RingE3	复合戒指
Metadata/Items/Rings/RingE4	集成戒指
Metadata/Items/Rings/RingE5	渐变戒指
Metadata/Items/Rings/RingE6	螺纹戒指
Metadata/Items/Rings/RingK1	戒指：暮色
Metadata/Items/Rings/RingK2	戒指：半影
Metadata/Items/Rings/RingK3	戒指：薄暮
Metadata/Items/Rings/RingK4	戒指：暗黑
Metadata/Items/Rings/RingK5a	戒指：暗影
Metadata/Items/Rings/RingK5b	戒指：暗影
Metadata/Items/Rings/RingK5c	戒指：暗影
Metadata/Items/Rings/RingR1	无名戒指
Metadata/Items/Rings/RingRoyale1	蛋白石戒指
Metadata/Items/Rings/RingRoyale2	三相戒指
Metadata/Items/Rings/RingRoyale3	晶钻戒指
Metadata/Items/Rings/RingRoyale4	海灵戒指
Metadata/Items/Rings/RingVictor1	杰特戒指
Metadata/Items/Sentinel/SentinelA1	锈迹追猎护卫
Metadata/Items/Sentinel/SentinelA2	青铜追猎护卫
Metadata/Items/Sentinel/SentinelA3	钴蓝追猎护卫
Metadata/Items/Sentinel/SentinelA4	硫石追猎护卫
Metadata/Items/Sentinel/SentinelA5	余烬追猎护卫
Metadata/Items/Sentinel/SentinelA6	黑曜追猎护卫
Metadata/Items/Sentinel/SentinelB1	青铜魔域护卫
Metadata/Items/Sentinel/SentinelB2	钴蓝魔域护卫
Metadata/Items/Sentinel/SentinelB3	硫石魔域护卫
Metadata/Items/Sentinel/SentinelB4	余烬魔域护卫
Metadata/Items/Sentinel/SentinelB5	黑曜魔域护卫
Metadata/Items/Sentinel/SentinelC1	青铜巅峰护卫
Metadata/Items/Sentinel/SentinelC2	钴蓝巅峰护卫
Metadata/Items/Sentinel/SentinelC3	硫石巅峰护卫
Metadata/Items/Sentinel/SentinelC4	余烬巅峰护卫
Metadata/Items/Sentinel/SentinelC5	黑曜巅峰护卫
Metadata/Items/Sentinel/SentinelCraftedA1	神秘追猎护卫
Metadata/Items/Sentinel/SentinelCraftedA2	原始追猎护卫
Metadata/Items/Sentinel/SentinelCraftedA3	远古追猎护卫
Metadata/Items/Sentinel/SentinelCraftedB1	神秘魔域护卫
Metadata/Items/Sentinel/SentinelCraftedB2	原始魔域护卫
Metadata/Items/Sentinel/SentinelCraftedB3	远古魔域护卫
Metadata/Items/Sentinel/SentinelCraftedC1	神秘巅峰护卫
Metadata/Items/Sentinel/SentinelCraftedC2	原始巅峰护卫
Metadata/Items/Sentinel/SentinelCraftedC3	远古巅峰护卫
Metadata/Items/Sentinel/SentinelUniqueMapBossC1	宇宙巅峰近卫
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw1	拳钉
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw10	穿体凿
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw11	虎爪刃
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw12	裂脏钩
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw13	史前战爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw14	贵族战爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw15	鹰爪刃
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw16	白灵之爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw17	刺喉刃
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw18	魔爪刃
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw19	刺眼钩
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw2	鲨颚爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw20	瓦尔战爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw21	帝国战爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw22	恐惧之牙
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw3	凿钉
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw4	猫爪刃
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw5	袭眼钩
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw6	远古战爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw7	眩目爪刃
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw8	恐惧之爪
Metadata/Items/Weapons/OneHandWeapons/Claws/Claw9	撕裂尖爪
Metadata/Items/Weapons/OneHandWeapons/Claws/ClawE1	暗影之牙
Metadata/Items/Weapons/OneHandWeapons/Claws/ClawE2	恶毒之牙
Metadata/Items/Weapons/OneHandWeapons/Claws/ClawE3	虚空之牙
Metadata/Items/Weapons/OneHandWeapons/Claws/ClawM1	双刃爪
Metadata/Items/Weapons/OneHandWeapons/Claws/ClawM2	重刃爪
Metadata/Items/Weapons/OneHandWeapons/Claws/ClawM3	双子战爪
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger1	玻璃利片
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger10	屠兽利刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger11	夺命刺
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger12	窃者短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger13	金光波刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger14	皇家短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger15	兽血短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger16	重伤短刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger17	猎者之刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger18	伏击刺刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger19	艾兹麦之匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger2	剥皮刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger20	白金波刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger21	帝国短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger22	魔灵短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger3	刻骨刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger4	锐利刺匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger5	窃者短刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger6	铜锻波刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger7	双刃匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger8	魔性之刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger9	残体利刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerE1	折叠匕首
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerE2	冲压匕首
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerE3	气动匕首
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerM1	尖耙短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerM2	三叉短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerM3	战叉
Metadata/Items/Weapons/OneHandWeapons/Daggers/EtherealBlade1	虚空飞刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerE1	火焰刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerE2	闪火刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerE3	炼狱刀
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe1	锈斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe10	征战之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe11	断腕之刃
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe12	行军斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe13	开膛利刃
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe14	血仪之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe15	凶灵之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe16	卡鲁古斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe17	破城斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe18	残暴之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe19	屠戮之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe2	碎玉斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe20	瓦尔战斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe21	皇家之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe22	狱火之刃
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe3	万用手斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe4	切割者
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe5	阔斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe6	长柄斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe7	富贵之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe8	幽魂之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxe9	灵玉斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeE1	凌虐斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeE2	否认斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeE3	癫狂斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeM1	蚀刻战斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeM2	雕文战斧
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeM3	密文之斧
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace1	朽木之棒
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace10	锐刺木棒
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace11	破岩锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace12	强化战锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace13	护体之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace14	华丽之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace15	幻象之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace16	祖灵之杵
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace17	裂肉之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace18	坚锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace19	军团之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace2	祭仪之杵
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace20	锋刃重锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace21	圣约之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace22	梦魇之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace3	钝钉木棒
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace4	石锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace5	战锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace6	多刃锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace7	祭礼之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace8	梦境之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMace9	坚石木棒
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceE1	明亮锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceE2	开裂锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceE3	风雷锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceM1	古龙之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceM2	龙之锤
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceM3	巴哈姆特
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre1	朽木短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre10	威能短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre11	水晶短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre12	铅铸短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre13	血色短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre14	皇家短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre15	深渊短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre16	卡鲁短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre17	暴君之统
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre18	灵石短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre19	白金短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre2	乌木短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre20	瓦尔短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre21	禁礼短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre22	虚影短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre3	铜锻短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre4	石英短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre5	冷铁短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre6	赤色短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre7	祭仪短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre8	影语短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/Sceptre9	远古之祭
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreE1	摇摆短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreE2	平稳短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreE3	变化短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreM1	犄角短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreM2	灵鹿短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreM3	恶魔短杖
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword1	锈剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword10	军用长刃
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword11	冷光长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword12	士兵长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword13	智者长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword14	权贵之剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword15	暮光长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword16	宝石之剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword17	海贼长刀
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword18	斗士长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword19	军团长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword2	青铜短剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword20	瓦尔军刃
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword21	永恒之剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword22	夜语长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword3	旧军刀
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword4	阔剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword5	征战之剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword6	远古之剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword7	贵族之剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword8	暮色之刃
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword9	碧铜短剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordD1	鬼火长剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordE1	无常魂刃
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordE2	莫测魂刃
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordE3	无序魂刃
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordM1	钩爪剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordM2	捕捉者
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordM3	虎钩
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/StormBladeOneHand	能量之刃
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier1	锈刺剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier10	冷芒刺剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier11	穿甲刺剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier12	锯齿细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier13	古典刺剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier14	华丽细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier15	锐锋细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier16	龙骨细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier17	强化细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier18	寒光刺剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier19	螺纹细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier2	鲸骨细刃
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier20	瓦尔细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier21	宝饰细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier22	魔喙细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier3	钝刃细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier4	练武者细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier5	锯状薄刃
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier6	古代细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier7	贵族细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier8	棘刺细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/Rapier9	龙骨细剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/RapierM1	小剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/RapierM2	花魁之剑
Metadata/Items/Weapons/OneHandWeapons/OneHandThrustingSwords/RapierM3	骑兵军刀
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand1	朽木法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand10	盘曲法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand11	灵兆法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand12	魔角法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand13	魔性法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand14	灵石法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand15	狂风法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand16	箴言法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand1Royale	朽木法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand2	羊角法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand3	粗纹法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand4	石英法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand5	螺纹法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand6	贤者法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand7	兽角法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand8	符文法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/Wand9	水晶法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandAtlas1	召集法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandE1	装配法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandE2	集合法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandE3	蓄能法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandK1	肉体法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandK2	爆破法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandK3	念动法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandM1	异教法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandM2	异徒法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandM3	亵渎法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandMinion1	召唤法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandMinion2	召集法杖
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow1	粗制弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow10	直弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow11	复合弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow12	狙击弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow13	象牙弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow14	贵族之弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow15	猎魂之弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow16	林野猎弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow17	城塞战弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow18	游侠弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow19	刺客弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow1Royale	粗制弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow2	短弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow20	脊弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow21	帝国之弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow22	先驱者之弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow3	长弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow4	合成弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow5	反曲弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow6	骨制弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow7	皇家猎弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow8	死亡之弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow9	丛林猎弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/BowE1	多面弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/BowE2	铸造弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/BowE3	日裔弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/BowM1	反射弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/BowM2	钢木之弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/BowM3	马拉克斯弓
Metadata/Items/Weapons/TwoHandWeapons/Bows/EtherealBow1	虚灵之弓
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff1	朽木之干
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff10	军用长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff11	蛇纹长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff12	贵族长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff13	恶灵长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff14	史典长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff15	武术长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff16	艾兹麦长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff17	风暴长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff18	帝国长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff19	审判长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff2	粗制长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff3	长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff4	铁锻长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff5	强化长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff6	皇家长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff7	毒牙长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff8	坚木长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff9	细柄长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffE1	变形长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffE2	交换长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffE3	蓄能长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffM1	新月长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffM2	月神长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffM3	月蚀长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffE1	载荷之杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffE2	潜力之杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffE3	潜能之杖
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe1	石斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe10	行刑巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe11	双影巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe12	权贵巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe13	深渊巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe14	卡鲁巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe15	裂甲巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe16	艾兹麦巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe17	瓦尔巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe18	霸主巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe19	虚影巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe2	碎玉大斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe3	柴斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe4	巨战斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe5	双刃巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe6	金柄之斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe7	幽影巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe8	灵玉巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxe9	裂木巨斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeE1	首要砍刀
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeE2	磨利砍刀
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeE3	锋锐砍刀
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeM1	匕斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeM2	猛禽爪斧
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeM3	裂肉者
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace1	朽木巨锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace10	沉钢重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace11	凶刺巨锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace12	华丽重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace13	威权巨锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace14	卡鲁重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace15	巨型重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace16	扫荡者
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace17	戮魂重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace18	帝国重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace19	惧灵重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace2	祭仪巨锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace3	千斤锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace4	冷铁重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace5	狼牙重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace6	铜影巨锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace7	恐惧重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace8	图腾巨锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMace9	刚猛巨锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceE1	钝击之力凝聚器
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceE2	破坏之力放大器
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceE3	冲击之力扩散器
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceM1	晨星
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceM2	日光锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceM3	花冠重锤
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/StormBladeTwoHand	能量之刃
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword1	锈斑巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword10	高山重刃
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword11	符文巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword12	虎牙巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword13	凶灵巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword14	行刑巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword15	残暴巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword16	艾兹麦巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword17	瓦尔巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword18	狮爪巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword19	狱炎重剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword2	大剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword3	重剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword4	双手剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword5	术雕巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword6	名贵巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword7	幽魂巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword8	冷血巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword9	士兵巨剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordDev	宝钥之刃
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordE1	责难刀
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordE2	爆破刀
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordE3	放逐刀
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordM1	弯刃
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordM2	细刃
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordM3	精致之刃
Metadata/items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordC	查兰之剑
Metadata/items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordDemigods1	金色之刃
Micro-Distillery Belt	低酿腰带
Midnight Blade	夜语长剑
Military Staff	军用长杖
Mind Cage	灵能之笼
Mirrored Spiked Shield	钢镜刺盾
Monkey Paw Talisman	猴掌魔符
Monkey Twins Talisman	双猴魔符
Moon Staff	月神长杖
Moonlit Circlet	月辉之冠
Moonstone Ring	月光石戒指
Morning Star	晨星
Mosaic Kite Shield	厚装鸢盾
Murder Boots	暗影者长靴
Murder Mitts	暗影者护手
Nailed Fist	拳钉
Nameless Ring	无名戒指
Necromancer Circlet	操灵者之冠
Necromancer Silks	操灵者背心
Necrotic Armour	幽魂之甲
Nexus Gloves	枢纽手套
Nightmare Bascinet	梦魇战盔
Nightmare Mace	梦魇之锤
Nightweave Robe	夜纹之袍
Nightwind Slippers	夜风之鞋
Noble Axe	权贵巨斧
Noble Claw	贵族战爪
Noble Tricorne	贵族三角帽
Nubuck Boots	砂影短靴
Nubuck Gloves	砂影手套
Oak Buckler	橡木轻盾
Obsidian Apex Sentinel	黑曜巅峰护卫
Obsidian Pandemonium Sentinel	黑曜魔域护卫
Obsidian Stalker Sentinel	黑曜追猎护卫
Occultist's Vestment	秘术长衣
Ochre Sceptre	赤色短杖
Octopus Talisman	章鱼魔符
Oiled Coat	防水外衣
Oiled Vest	防水背心
Omen Wand	灵兆法杖
Onyx Amulet	黑曜护身符
Opal Ring	蛋白石戒指
Opal Sceptre	灵石短杖
Opal Wand	灵石法杖
Organic Ring	有机戒指
Ornate Mace	华丽之锤
Ornate Quiver	华美箭袋
Ornate Ringmail	华丽环甲
Ornate Spiked Shield	华丽刺盾
Ornate Sword	名贵巨剑
Oscillating Sceptre	摇摆短杖
Padded Jacket	长袖棉袄
Padded Vest	薄衬衣
Pagan Wand	异教法杖
Painted Buckler	彩绘轻盾
Painted Tower Shield	彩绘塔盾
Paladin Boots	圣骑士长靴
Paladin Crown	圣骑士头冠
Paladin Gloves	圣骑士手套
Paladin's Hauberk	圣骑士链甲
Paua Amulet	海灵护身符
Paua Ring	海灵戒指
Pearlescent Amulet	珠光项链
Pecoraro	寒光刺剑
Penetrating Arrow Quiver	穿射箭袋
Penitent Mask	忏悔面具
Penumbra Ring	戒指：半影
Pernach	锋刃重锤
Petrified Club	坚石木棒
Phantom Boots	幻影长靴
Phantom Mace	幻象之锤
Phantom Mitts	幻影护手
Pig-Faced Bascinet	猪面头盔
Piledriver	扫荡者
Pine Buckler	松木轻盾
Pinnacle Tower Shield	坚毅塔盾
Pitbull Talisman	斗牛犬魔符
Plague Mask	疫灾之面
Plagued Arachnid Talisman	瘟疫异蛛魔符
Plank Kite Shield	朽木鸢盾
Plate Vest	铁制背心
Plated Gauntlets	坚铁护手
Plated Greaves	坚铁胫甲
Plated Maul	华丽重锤
Platinum Kris	白金波刃
Platinum Sceptre	白金短杖
Pneumatic Dagger	气动匕首
Poignard	夺命刺
Polar Buckler	极地轻盾
Poleaxe	巨战斧
Polished Spiked Shield	光辉刺盾
Potentiality Rod	潜力之杖
Power Core	力量核心
Praetor Crown	领主战冠
Precursor Gauntlets	先驱护手
Precursor Greaves	先驱胫甲
Prehistoric Claw	史前战爪
Preserving Gauntlets	历战手甲
Pressurised Dagger	冲压匕首
Primal Arrow Quiver	原矢箭袋
Primal Skull Talisman	皇骨魔符
Prime Cleaver	首要砍刀
Primeval Apex Sentinel	原始巅峰护卫
Primeval Pandemonium Sentinel	原始魔域护卫
Primeval Rapier	古典刺剑
Primeval Stalker Sentinel	原始追猎护卫
Primitive Staff	粗制长杖
Primordial Staff	史典长杖
Prismatic Ring	三相戒指
Profane Wand	亵渎法杖
Prong Dagger	尖耙短匕
Prophecy Wand	箴言法杖
Prophet Crown	箴言战冠
Psychotic Axe	癫狂斧
Quarterstaff	细柄长杖
Quartz Sceptre	石英短杖
Quartz Wand	石英法杖
Quilted Jacket	菱纹外衣
Ranger Bow	游侠弓
Ratcheting Ring	渐变戒指
Raven Mask	祸鸦之面
Rawhide Boots	生皮短靴
Rawhide Gloves	生皮手套
Rawhide Tower Shield	生皮塔盾
Reaver Axe	残暴之斧
Reaver Helmet	掠夺者之盔
Reaver Sword	残暴巨剑
Rebuking Blade	责难刀
Reciprocation Staff	交换长杖
Recurve Bow	反曲弓
Redwood Spiked Shield	红木刺盾
Reflex Bow	反射弓
Regicide Mask	弑君之面
Reinforced Greaves	强化胫甲
Reinforced Kite Shield	强化鸢盾
Reinforced Tower Shield	强化塔盾
Retch Talisman	反刍鸟魔符
Rhex Talisman	凶鸟魔符
Rhoa Talisman	恐喙鸟魔符
Ring	戒指
Ringmail Boots	环甲筒靴
Ringmail Coat	环甲外套
Ringmail Gloves	环甲手套
Ritual Sceptre	祭仪短杖
Riveted Boots	仪式短靴
Riveted Gloves	仪式手套
Rock Breaker	破岩锤
Rot Head Talisman	腐首魔符
Rotfeather Talisman	死羽魔符
Rotted Round Shield	朽木圆盾
Royal Axe	皇家之斧
Royal Bow	皇家猎弓
Royal Burgonet	皇室坚盔
Royal Plate	皇家战铠
Royal Sceptre	皇家短杖
Royal Skean	皇家短匕
Royal Staff	皇家长杖
Ruby Amulet	血色护身符
Ruby Ring	红玉戒指
Rugged Quiver	冰晶箭袋
Runic Crest	符文之冠
Runic Crown	符文王冠
Runic Gages	符文笼手
Runic Gauntlets	符文手甲
Runic Gloves	符文手套
Runic Greaves	符文胫甲
Runic Hatchet	密文之斧
Runic Helm	符文头盔
Runic Sabatons	符文战靴
Runic Sollerets	符文护腿
Rusted Coif	锈铁链盔
Rusted Hatchet	锈斧
Rusted Spike	锈刺剑
Rusted Stalker Sentinel	锈迹追猎护卫
Rusted Sword	锈剑
Rustic Sash	素布腰带
Sabre	旧军刀
Sacred Chainmail	神圣锁甲
Sacrificial Garb	祭礼束衣
Sadist Garb	狂虐者束衣
Sage Gloves	贤者手套
Sage Slippers	贤者便鞋
Sage Wand	贤者法杖
Sage's Robe	贤者之袍
Sai	战叉
Saint's Hauberk	圣者链甲
Saintly Chainmail	圣洁锁甲
Sallet	轻铁护盔
Sambar Sceptre	恶魔短杖
Samite Gloves	绣布手套
Samite Slippers	绣布便鞋
Samnite Helmet	萨姆尼盔
Sand Spitter Talisman	喷砂爪蟹魔符
Sanguine Raiment	血痕之衣
Sapphire Ring	蓝玉戒指
Saqawine Talisman	苍空魔符
Satin Gloves	缎布手套
Satin Slippers	缎布便鞋
Savage Crab Talisman	野蛮巨蟹魔符
Savant's Robe	智者之袍
Scale Doublet	合身鳞甲
Scale Vest	细鳞背心
Scare Mask	幽惧之面
Scarlet Raiment	炽红之衣
Scarlet Round Shield	炽红圆盾
Scholar Boots	学者长靴
Scholar's Robe	学者之袍
Scorpion Talisman	毒蝎魔符
Scrabbler Talisman	爬虫魔符
Seaglass Amulet	海晶护符
Secutor Helm	精兵之盔
Sekhem	威能短杖
Sentinel Jacket	哨兵之衣
Serpentine Staff	蛇纹长杖
Serpentscale Boots	蛇鳞长靴
Serpentscale Gauntlets	蛇鳞手套
Serrated Arrow Quiver	锯齿箭袋
Serrated Foil	锯齿细剑
Shabby Jerkin	破旧外套
Shackled Boots	缚足长靴
Shadow Axe	幽影巨斧
Shadow Fangs	暗影之牙
Shadow Sceptre	影语短杖
Shadowed Ring	戒指：暗影
Shagreen Boots	粗革短靴
Shagreen Gloves	粗革手套
Shagreen Tower Shield	粗革塔盾
Sharkskin Boots	鲨皮短靴
Sharkskin Gloves	鲨皮手套
Sharkskin Tunic	鲨皮之衣
Sharktooth Arrow Quiver	鲨齿箭袋
Sharktooth Claw	鲨颚爪
Shield Crab Talisman	附壳巨蟹魔符
Short Bow	短弓
Siege Axe	破城斧
Siege Helmet	破城之盔
Silk Gloves	丝绸手套
Silk Robe	丝质之袍
Silk Slippers	丝绸便鞋
Silken Garb	丝绸之衣
Silken Hood	绸缎之兜
Silken Vest	绸缎背心
Silken Wrap	丝绒背心
Simple Robe	简易之袍
Simplex Amulet	朴实项链
Sinner Tricorne	罪者之帽
Skean	双刃匕
Skinning Knife	剥皮刀
Slaughter Knife	猎者之刃
Sledgehammer	冷铁重锤
Sleek Coat	滑布外套
Slink Boots	迷踪短靴
Slink Gloves	迷踪手套
Smallsword	小剑
Sniper Bow	狙击弓
Solar Maul	日光锤
Solarine Bow	日裔弓
Solaris Circlet	日耀之冠
Soldier Boots	战士之靴
Soldier Gloves	战士手套
Soldier Helmet	士兵之盔
Soldier's Brigandine	战士锁甲
Somatic Wand	肉体法杖
Sorcerer Boots	术士长靴
Sorcerer Gloves	术士手套
Sorrow Mask	悲伤面具
Sovereign Spiked Shield	王权刺盾
Sparkling Claw	眩目爪刃
Spectral Axe	幽魂之斧
Spectral Sword	幽魂巨剑
Spider Crab Talisman	蜘蛛蟹魔符
Spidersilk Robe	蛛丝之袍
Spike-Point Arrow Quiver	刺锋箭袋
Spiked Bundle	尖木刺盾
Spiked Club	钝钉木棒
Spiked Gloves	扣钉手套
Spiked Round Shield	尖刺圆盾
Spine Bow	脊弓
Spinefuse Talisman	潜能魔符
Spiny Maul	凶刺巨锤
Spiny Round Shield	棘刺圆盾
Spiraled Foil	螺纹细剑
Spiraled Wand	螺纹法杖
Splendid Round Shield	光辉圆盾
Splintered Tower Shield	朽木塔盾
Splitnewt Talisman	断螈魔符
Squid Talisman	乌贼魔符
Stabilising Sceptre	平稳短杖
Stag Sceptre	灵鹿短杖
Stealth Boots	匿踪短靴
Stealth Gloves	匿踪手套
Steel Circlet	冷钢之冠
Steel Gauntlets	冷钢护手
Steel Greaves	冷钢胫甲
Steel Kite Shield	冷钢鸢盾
Steel Ring	合金戒指
Steelhead	沉钢重锤
Steelscale Boots	钢影长靴
Steelscale Gauntlets	钢影护手
Steelwood Bow	钢木之弓
Stiletto	锐利刺匕
Stone Axe	石斧
Stone Hammer	石锤
Stormrider Boots	御风之靴
Strapped Boots	扣环短靴
Strapped Leather	扣环皮甲
Strapped Mitts	扣环护手
Studded Belt	扣钉腰带
Studded Round Shield	铆钉圆盾
Stygian Vise	深渊腰带
Subsuming Spirit Shield	归纳魔盾
Sun Leather	日光皮甲
Sun Plate	日光之铠
Sundering Axe	裂甲巨斧
Sunfire Circlet	阳炎之冠
Supreme Leather	至尊皮甲
Supreme Spiked Shield	霸者刺盾
Synaptic Ring	突触戒指
Syndicate's Garb	辛迪加之装
Talon Axe	猛禽爪斧
Tarnished Spirit Shield	环形魔盾
Taurus Talisman	金牛魔符
Teak Round Shield	柚木圆盾
Tempered Foil	强化细剑
Tenderizer	裂肉之锤
Tenebrous Ring	戒指：暗黑
Terror Claw	恐惧之牙
Terror Maul	惧灵重锤
Thicket Bow	林野猎弓
Thief's Garb	窃贼之装
Thorium Spirit Shield	暗金魔盾
Thorn Rapier	棘刺细剑
Three Hands Talisman	三手魔符
Three Rat Talisman	三鼠魔符
Thresher Claw	撕裂尖爪
Throat Stabber	刺喉刃
Thwarting Gauntlets	御敌护手
Tiger Hook	虎钩
Tiger Sword	虎牙巨剑
Tiger Talisman	猛虎魔符
Tiger's Paw	虎爪刃
Timber Axe	裂木巨斧
Timeworn Claw	远古战爪
Tinker Gloves	工匠手套
Titan Gauntlets	巨人护手
Titan Greaves	巨人胫甲
Titan Plate	泰坦战铠
Titanium Spirit Shield	巨人魔盾
Tomahawk	征战之斧
Topaz Ring	黄玉戒指
Tornado Wand	狂风法杖
Torture Cage	刑罚头笼
Torturer Garb	刑罚者束衣
Torturer's Mask	刑罚者之面
Totemic Maul	图腾巨锤
Transfer-attuned Spirit Shield	适应型魔盾
Transformer Staff	变形长杖
Transforming Power Core	变换力量核心
Trapper Boots	猎人之靴
Trapper Mitts	猎人护手
Trapsetter Gloves	布陷者手套
Tribal Circlet	祭仪之冠
Tribal Club	祭仪之杵
Tribal Maul	祭仪巨锤
Tricorne	三角帽
Trisula	三叉短匕
Triumphant Lamellar	胜利盔甲
Turquoise Amulet	青玉护身符
Twig Spirit Shield	残枝魔盾
Twilight Blade	暮光长剑
Twilight Regalia	暮光法衣
Twin Claw	重刃爪
Two-Handed Sword	双手剑
Two-Point Arrow Quiver	双锋箭袋
Two-Stone Ring	双玉戒指
Two-Toned Boots	异色鞋(冰闪)
Tyrant's Sekhem	暴君之统
Undying Flesh Talisman	不朽魔符
Unset Amulet	潜能项链
Unset Ring	潜能之戒
Ursa Talisman	熊战士魔符
Ursine Pelt	熊首皮盔
Vaal Axe	瓦尔巨斧
Vaal Blade	瓦尔军刃
Vaal Buckler	瓦尔轻盾
Vaal Claw	瓦尔战爪
Vaal Gauntlets	瓦尔护手
Vaal Greatsword	瓦尔巨剑
Vaal Greaves	瓦尔胫甲
Vaal Hatchet	瓦尔战斧
Vaal Mask	瓦尔之面
Vaal Rapier	瓦尔细剑
Vaal Regalia	瓦尔法衣
Vaal Sceptre	瓦尔短杖
Vaal Spirit Shield	瓦尔魔盾
Vanguard Belt	先锋腰带
Variscite Blade	碧铜短剑
Varnished Coat	映彩外套
Velour Boots	丝绒之靴
Velour Gloves	丝绒手套
Velvet Gloves	丝绒手套
Velvet Slippers	丝绒便鞋
Vermillion Ring	朱砂之戒
Vile Arrow Quiver	恶矢箭袋
Vile Staff	毒牙长杖
Vine Circlet	藤蔓之冠
Visored Sallet	清视护盔
Void Axe	虚影巨斧
Void Fangs	虚空之牙
Void Sceptre	虚影短杖
Vulture Talisman	秃鹫魔符
Walnut Spirit Shield	桃木魔盾
War Axe	行军斧
War Buckler	战争轻盾
War Hammer	战锤
War Plate	战争之铠
War Sword	征战之剑
Warlock Boots	咒士之靴
Warlock Gloves	咒士手套
Watcher Talisman	守望者魔符
Waxed Garb	蜡封束衣
Weapon Recombinator	武器重组器
Wereclaw Talisman	亡爪魔符
Whalebone Rapier	鲸骨细刃
Widowsilk Robe	毒蛛丝之袍
Wild Leather	狂野部族皮甲
Windbreak Boots	破风之靴
Winter Crown	寒冬之冠
Wolf Alpha Talisman	头狼魔符
Wolf Pelt	狼首皮盔
Woodful Staff	坚木长杖
Woodsplitter	柴斧
Wool Gloves	羊毛手套
Wool Shoes	羊毛之鞋
Wraith Axe	凶灵之斧
Wraith Sword	凶灵巨剑
Wrapped Boots	裹趾凉鞋
Wrapped Mitts	裹趾护手
Wrist Chopper	断腕之刃
Writhing Talisman	狂癫魔符
Wyrm Mace	古龙之锤
Wyrmbone Rapier	龙骨细剑
Wyrmscale Boots	地蝮鳞长靴
Wyrmscale Doublet	龙鳞战甲
Wyrmscale Gauntlets	蝮鳞手套
Wyvernscale Boots	腾龙鳞长靴
Wyvernscale Gauntlets	腾龙鳞手套
Yew Spirit Shield	紫衫魔盾
Zealot Boots	狂热者长靴
Zealot Gloves	狂热者手套
Zealot Helmet	热战之盔
Zodiac Leather	星辰皮甲
";

    // Lazy: the first reader builds the map once and every later reader sees the finished dictionary, so a
    // concurrent caller can never observe the field set before its entries are in (SentinelModText's caches
    // are cleared the same way, through a field written once).
    static readonly Lazy<Dictionary<string, string>> map = new(() =>
    {
        var m = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in Raw.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            m[line[..tab]] = line[(tab + 1)..];
        }
        return m;
    });

    /// <summary>The name to print: the official Chinese one in Chinese mode, the original otherwise</summary>
    internal static string Name(string name) => Name(null, name, SentinelLang.Zh);

    /// <summary>The name to print for a base type: its Metadata path is tried before the English name
    /// (a few base types share an English name but have different Chinese names). <paramref name="zh"/> is
    /// the language the caller captured, so a hot-reload flip cannot mix languages inside one message.</summary>
    internal static string Name(string? id, string name, bool zh)
    {
        if (!zh) return name;
        var entries = map.Value;
        if (id is not null && entries.TryGetValue(id, out string? zhId)) return zhId;
        return entries.TryGetValue(name, out string? zhName) ? zhName : name;
    }
}
