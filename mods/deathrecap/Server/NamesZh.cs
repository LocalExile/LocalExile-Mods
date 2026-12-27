// Official Simplified Chinese names for the strings this mod prints, taken from the client's own
// Simplified Chinese BaseItemTypes / MonsterVarieties tables paired row by row with Data/client.db.
// Keys are the internal id and the English name, so one call covers both branches of a language pair.

namespace LocalExile.Mods.DeathRecap;

/// <summary>Official Chinese names, with an English fallback.</summary>
internal static class NamesZh
{
    const string Items = @"
""O' Eternal""	《哀哉永恒》
""The Kiss Goodnight""	《良夜之吻》
""The Nameless Play""	《无名大戏》
A Chilling Wind	一股寒风
A Dab of Ink	墨水点滴
A Dusty Memory	尘封记忆
A Familiar Call	熟悉的呼唤
A Fate Worse Than Death	比死亡更悲惨的命运
A Modest Request	微末的请求
A Mother's Parting Gift	母亲的礼物
A Note in the Wind	风中之语
A Sea of Blue	蔚蓝之海
A Stone Perfected	完美之石
Abandoned Wealth	弃财求生
Abberathine Horns	艾贝拉斯之角
Aberrant Fossil	畸变化石
Abomination Map	憎恨之地
Abrasive Catalyst	研磨催化剂
Absolution	赦罪
Abyss Scarab	深渊圣甲虫
Abyss Scarab of Crystals	水晶之深渊圣甲虫
Abyss Scarab of Descending	下降之深渊圣甲虫
Abyss Scarab of Multitudes	结群之深渊圣甲虫
Abyss Scarab of the Consort	配偶之深渊圣甲虫
Abyssal Axe	深渊巨斧
Abyssal Delirium Orb	深渊的雾魇宝珠
Abyssal Incubator	深渊孕育石
Abyssal Sceptre	深渊短杖
Academy Map	恶灵学院
Accelerating Catalyst	加速催化剂
Acclimatisation	气候适应
Accumulator Wand	蓄能法杖
Acid Caverns Map	强酸洞穴
Added Chaos Damage Support	附加混沌伤害（辅）
Added Cold Damage Support	附加冰霜伤害（辅）
Added Fire Damage Support	附加火焰伤害（辅）
Added Lightning Damage Support	附加闪电伤害（辅）
Additional Accuracy Support	额外命中（辅）
Adherent of Zarokh	扎洛卡
Admiral Darnaw	海军上将达诺
Admiral Darnaw's Papers	达诺上将的文件
Admiral Proclar's Pipe	波克莱上将的烟斗
Advanced Traps Support	陷阱冷却（辅）
Aegis Tulgraft	护盾的托沃之嫁接
Aetheric Fossil	以太化石
Aetherwind Gloves	灵风手套
Agate Amulet	玛瑙护身符
Aggregator Charm	聚合魔符
Agility Contract	灵敏合同
Akil's Prophecy	阿凯的预言
Al-Hezmin's Citadel Map	阿尔赫兹敏要塞地图
Al-Hezmin's Crest	阿尔赫兹敏之冠
Albino Crab Claw	白化的蟹爪
Albino Rhoa Feather	白化的羽毛
Alchemical Chalice	炼金杯
Alchemical Exchange	炼金交换器
Alchemical Supplies	炼金工具
Alchemist's Mark	炼金师印记
Alchemy Shard	点金石碎片
Alder Spiked Shield	桤木刺盾
Alira's Amulet	阿莉亚的古灵之记
Alivia's Grace	艾莉薇娅之雅
Alleyways Map	危城巷弄
Allflame	不灭之火
Allflame Ember of Abyss	深渊之不灭余烬
Allflame Ember of Anarchy	混乱之不灭余烬
Allflame Ember of Arohongui	亚欧红古之不灭余烬
Allflame Ember of Artillery Gemlings	炮击古灵之不灭余烬
Allflame Ember of Beidat	贝达特之不灭余烬
Allflame Ember of Berserking Gemlings	狂暴古灵之不灭余烬
Allflame Ember of Brawling Gemlings	争斗古灵之不灭余烬
Allflame Ember of Chayula	夏乌拉之不灭余烬
Allflame Ember of Corpsemage Gemlings	灵法古灵之不灭余烬
Allflame Ember of Esh	艾许之不灭余烬
Allflame Ember of Flesh	血肉之不灭余烬
Allflame Ember of Frogs	蛙群之不灭余烬
Allflame Ember of Frostmage Gemlings	霜法古灵之不灭余烬
Allflame Ember of Ghorr	咕尔之不灭余烬
Allflame Ember of Hinekora	辛格拉之不灭余烬
Allflame Ember of K'Tash	科塔席之不灭余烬
Allflame Ember of Kitava	奇塔弗之不灭余烬
Allflame Ember of Kulemak	库勒马克之不灭余烬
Allflame Ember of Manifested Wealth	具现财富之不灭余烬
Allflame Ember of Meatsacks	血肉皮囊之不灭余烬
Allflame Ember of Ngamahu	努葛玛呼之不灭余烬
Allflame Ember of Propagation	传播之不灭余烬
Allflame Ember of Ramako	雷默科之不灭余烬
Allflame Ember of Rats	鼠群之不灭余烬
Allflame Ember of Resplendence	炫灿之不灭余烬
Allflame Ember of Rongokurai	隆戈库莱之不灭余烬
Allflame Ember of Sulphite	亚硫酸之不灭余烬
Allflame Ember of Syndicate Assassins	辛迪加刺客之不灭余烬
Allflame Ember of Syndicate Escorts	辛迪加护卫队之不灭余烬
Allflame Ember of Syndicate Guards	辛迪加守卫之不灭余烬
Allflame Ember of Syndicate Researchers	辛迪加研究者之不灭余烬
Allflame Ember of Synthetic Fury	融合狂怒之不灭余烬
Allflame Ember of Tasalio	塔萨里奥之不灭余烬
Allflame Ember of Tawhoa	塔赫亚之不灭余烬
Allflame Ember of The Black Scythe	黑镰之不灭余烬
Allflame Ember of The Broken Circle	裂环之不灭余烬
Allflame Ember of The Crusader	圣战者之不灭余烬
Allflame Ember of The Elder	裂界者之不灭余烬
Allflame Ember of The Eternal Legion	永恒军团之不灭余烬
Allflame Ember of The Hunter	猎人之不灭余烬
Allflame Ember of The Karui Legion	卡鲁军团之不灭余烬
Allflame Ember of The Knights of the Sun	烈日骑士之不灭余烬
Allflame Ember of The Maraketh Legion	马拉克斯军团之不灭余烬
Allflame Ember of The Order of the Chalice	圣杯教团之不灭余烬
Allflame Ember of The Redeemer	救赎者之不灭余烬
Allflame Ember of The Shaper	塑界者之不灭余烬
Allflame Ember of The Templar Legion	圣堂军团之不灭余烬
Allflame Ember of The Vaal Legion	瓦尔军团之不灭余烬
Allflame Ember of The Warlord	督军之不灭余烬
Allflame Ember of Toads	蟾蜍之不灭余烬
Allflame Ember of Trial Cores	试炼核心之不灭余烬
Allflame Ember of Trial Guards	试炼守卫之不灭余烬
Allflame Ember of Tukohama	图克哈玛之不灭余烬
Allflame Ember of Tul	托沃之不灭余烬
Allflame Ember of Untainted Apes	纯净灵猿之不灭余烬
Allflame Ember of Untainted Beasts	纯净野兽之不灭余烬
Allflame Ember of Untainted Chimerals	纯净龙蜥之不灭余烬
Allflame Ember of Untainted Devourers	纯净吞噬者之不灭余烬
Allflame Ember of Untainted Maws	纯净裂齿兽之不灭余烬
Allflame Ember of Untainted Rhoas	纯净恐喙鸟之不灭余烬
Allflame Ember of Untainted Spitters	纯净吐沙蟹之不灭余烬
Allflame Ember of Uul-Netol	乌尔尼多之不灭余烬
Allflame Ember of Valako	瓦拉克之不灭余烬
Allflame Ember of Wildwood Beasts	荒林野兽之不灭余烬
Allflame Ember of Wildwood Cultists	荒林教徒之不灭余烬
Allflame Ember of Wildwood Treants	荒林树精之不灭余烬
Allflame Ember of Xoph	索伏之不灭余烬
Allflame Ember of the Ethereal	虚无之不灭余烬
Allflame Ember of the False God	伪神之不灭余烬
Allflame Ember of the Gilded	亮丽之不灭余烬
Allflame Ember of the Wildwood	荒林之不灭余烬
Alloyed Spiked Shield	合金刺盾
Alluring Bounty	诱人的奖赏
Alone in the Darkness	黑暗中独行
Alteration Shard	改造石碎片
Altered Perception	改变知觉
Alternating Sceptre	变化短杖
Alva's Memory	阿尔瓦的回忆
Amber Amulet	琥珀护身符
Amber Oil	琥珀圣油
Ambitious Obsession	执着的野心
Ambush	伏击
Ambush Boots	伏击之靴
Ambush Leaguestone	伏击赛季石
Ambush Mitts	伏击护手
Ambush Scarab	强袭圣甲虫
Ambush Scarab of Containment	收容之强袭圣甲虫
Ambush Scarab of Discernment	鉴赏之强袭圣甲虫
Ambush Scarab of Hidden Compartments	暗格之强袭圣甲虫
Ambush Scarab of Potency	效能之强袭圣甲虫
Ambusher	伏击刺刃
Amethyst Flask	紫晶药剂
Amethyst Ring	紫晶戒指
Ammonite Glyph	雕纹:菊纹
Amplifying Power Core	放大力量核心
An Audience With The King	谒王之约
Anarchic Spiritblade	无序魂刃
Anarchy Leaguestone	混乱赛季石
Anarchy Scarab	混乱圣甲虫
Anarchy Scarab of Gigantification	巨化之混乱圣甲虫
Anarchy Scarab of Partnership	结伴之混乱圣甲虫
Anarchy Scarab of the Exceptional	卓越之混乱圣甲虫
Anarchy's Price	混乱代价
Ancestral Blademaster	先祖大剑师
Ancestral Call Support	先祖召唤（辅）
Ancestral Club	祖灵之杵
Ancestral Cry	先祖战吼
Ancestral Protector	先祖卫士
Ancestral Tattoo of Bloodlines	先祖的血脉文身
Ancestral Warchief	先祖战士长
Ancient Apex Sentinel	远古巅峰护卫
Ancient City Map	远古之城
Ancient Gauntlets	远古护手
Ancient Greaves	远古胫甲
Ancient Mask	上古之面
Ancient Orb	远古石
Ancient Pandemonium Sentinel	远古魔域护卫
Ancient Reliquary Key	古藏秘钥
Ancient Seal	古代封印
Ancient Shard	远古石碎片
Ancient Spirit Shield	远古魔盾
Ancient Stalker Sentinel	远古追猎护卫
Ancient Sword	远古之剑
Ancient Wombgift	远古孕育赠礼
Angelic Kite Shield	天使鸢盾
Anger	愤怒
Animate Guardian	幻化守卫
Animate Weapon	幻化武器
Ankh of Eternity	永恒十字架
Annihilation Support	抹灭（辅）
Annulment Shard	剥离石碎片
Antique Gauntlets	古钢护手
Antique Greaves	古钢胫甲
Antique Rapier	古代细剑
Ape Talisman	猿猴魔符
Apex Cleaver	锋锐砍刀
Apex Rapier	锐锋细剑
Apocalypse	天启
Apothecary's Gloves	药剂师手套
Apprentice Cartographer's Seal	初级封界印
Apprentice Gloves	学徒手套
Aquamarine Flask	海蓝药剂
Arachnid Nest Map	异蛛巢穴
Arachnid Tomb Map	灵虫墓穴
Arc	电弧
Arcade Map	崩坏长廊
Arcane Cloak	奥术斗篷
Arcane Surge Support	秘术增强（辅）
Arcane Vestment	秘法长衣
Arcanist Brand	奥法烙印
Arcanist Gloves	秘术手套
Arcanist Slippers	秘术便鞋
Archdemon Crown	大恶魔之冠
Archive Reliquary Key	圣物厅钥匙：书库
Archmage Support	大法师（辅）
Archnemesis Mod	罪恶枷锁词缀
Archon Kite Shield	威能鸢盾
Arctic Armour	极地装甲
Arena Map	竞技场
Arena Plate	斗者之铠
Arid Lake Map	荒芜湖域
Armageddon Brand	末日烙印
Arming Axe	长柄斧
Armour Recombinator	护甲重组器
Armourer's Scrap	护甲片
Armoursmith's Delirium Orb	铸甲师的雾魇宝珠
Armoury Map	装备库
Arrogance Support	赤嚣（辅）
Arrogance of the Vaal	瓦尔的傲慢
Arrow Nova Support	箭矢新星（辅）
Arsenal Map	古兵工厂
Artillery Ballista	火力弩炮
Artillery Quiver	火炮箭袋
Ashbark Tincture	烬皮酊剂
Ashen Wood Map	旱木林地
Ashscale Talisman	灰烬魔符
Assassin Bow	刺客弓
Assassin's Boots	刺客之靴
Assassin's Favour	刺客恩惠
Assassin's Garb	刺客之装
Assassin's Gift	刺客的馈赠
Assassin's Mark	刺客印记
Assassin's Mitts	刺客护手
Assembled Eye Jewel	聚合之凝珠宝
Assembler Wand	装配法杖
Astragali	骨牌
Astral Leather	星界皮甲
Astral Lich	星界巫妖
Astral Plate	星芒战铠
Astral Protection	星界防护
Astrolabe Amulet	星盘项链
Atlas Book of Skill	异界图鉴技能之书
Atoll Map	滨海山丘
Atonement Mask	赎罪面具
Atziri's Arsenal	阿兹里的武器库
Audacity	胆识
Augmentation Implant	增幅植入体
Augmenting Power Core	增强力量核心
Auric Mace	圣约之锤
Auspicious Ambitions	吉庆雄心
Autoexertion	自动增助
Automation	自动化
Aventail Helmet	战意之盔
Avian Pursuit	猛禽追猎
Avian Slippers	飞羽便鞋
Avian Twins Talisman	双子魔符
Awakened Added Chaos Damage Support	附加混沌伤害（强辅）
Awakened Added Cold Damage Support	附加冰霜伤害（强辅）
Awakened Added Fire Damage Support	附加火焰伤害（强辅）
Awakened Added Lightning Damage Support	附加闪电伤害（强辅）
Awakened Ancestral Call Support	先祖召唤（强辅）
Awakened Arrow Nova Support	箭矢新星（强辅）
Awakened Blasphemy Support	渎神（强辅）
Awakened Brutality Support	残暴（强辅）
Awakened Burning Damage Support	增加燃烧伤害（强辅）
Awakened Cast On Critical Strike Support	暴击时施放（强辅）
Awakened Cast While Channelling Support	吟唱时施放（强辅）
Awakened Chain Support	连锁（强辅）
Awakened Cold Penetration Support	冰霜穿透（强辅）
Awakened Controlled Destruction Support	精准破坏（强辅）
Awakened Deadly Ailments Support	致命异常状态（强辅）
Awakened Elemental Damage with Attacks Support	武器元素伤害（强辅）
Awakened Elemental Focus Support	元素集中（强辅）
Awakened Empower Support	赋予（强辅）
Awakened Enhance Support	增幅（强辅）
Awakened Enlighten Support	启蒙（强辅）
Awakened Fire Penetration Support	火焰穿透（强辅）
Awakened Fork Support	分裂（强辅）
Awakened Generosity Support	和善（强辅）
Awakened Greater Multiple Projectiles Support	高阶多重投射（强辅）
Awakened Hextouch Support	蛊咒（强辅）
Awakened Increased Area of Effect Support	增大范围（强辅）
Awakened Lightning Penetration Support	闪电穿透（强辅）
Awakened Melee Physical Damage Support	近战物理伤害（强辅）
Awakened Melee Splash Support	近战伤害扩散（强辅）
Awakened Minion Damage Support	召唤生物伤害（强辅）
Awakened Multistrike Support	多重打击（强辅）
Awakened Sextant	觉醒六分仪
Awakened Spell Cascade Support	多重范围施法（强辅）
Awakened Spell Echo Support	施法回响（强辅）
Awakened Swift Affliction Support	极速腐化（强辅）
Awakened Unbound Ailments Support	异常爆发（强辅）
Awakened Unleash Support	释出（强辅）
Awakened Vicious Projectiles Support	邪恶投掷（强辅）
Awakened Void Manipulation Support	虚空操纵（强辅）
Awakener's Orb	觉醒者之石
Awakening Fragment	觉醒碎片
Awl	凿钉
Azure Oil	天蓝圣油
Azure Rage	天蓝之怒
Azurite Flashpowder	蓝晶闪光粉
Azyran's Reward	阿祖兰的奖赏
Backstab	背刺
Baffling Blueprints	费解的蓝图
Baited Expectations	前程的诱惑
Baleful Gem	邪影宝石
Ball Lightning	天雷之珠
Ballista Totem Support	弩炮图腾（辅）
Bane	混沌之毒
Bane of the Loyal	忠臣之灾
Banishing Blade	放逐刀
Baran's Citadel Map	巴兰要塞地图
Baran's Crest	巴兰之冠
Barbed Club	锐刺木棒
Barbute Helmet	轻骑盔
Baroque Round Shield	古代圆盾
Barrage	弹幕
Barrage Support	弹幕（辅）
Barrows Map	山林秘穴
Basalt Flask	石化药剂
Baselard	冷光长剑
Basemetal Treads	劣金之履
Basic Disguise Kit	基础易容工具
Basilica Map	神圣大教堂
Basilisk Acid	蛇怪酸液
Basket Rapier	练武者细剑
Bastard Sword	重剑
Battered Foil	钝刃细剑
Battered Helm	残破之盔
Battering Uulgraft	冲撞的乌尔尼多之嫁接
Battery Staff	蓄能长杖
Battle Buckler	斗者轻盾
Battle Hammer	强化战锤
Battle Lamellar	争战鳞甲
Battle Plate	战铠
Battle Sword	士兵长剑
Battlemage's Cry	魔武战号
Bazaar Map	远古市集
Beach Map	危岩海滩
Bear Trap	捕熊陷阱
Beauty Through Death	来生之美
Behead Support	斩首（辅）
Behemoth Mace	巴哈姆特
Belfry Map	钟楼
Berserk	盛怒
Bestel's Manuscript	毕斯特的手稿
Bestiary Orb	封魔之玉
Bestiary Scarab	猎魔圣甲虫
Bestiary Scarab of Duplicating	复制之猎魔圣甲虫
Bestiary Scarab of the Herd	兽群之猎魔圣甲虫
Bestiary Scarab of the Shadowed Crow	暮鸦之猎魔圣甲虫
Betrayal Scarab	背叛者圣甲虫
Betrayal Scarab of Reinforcements	增援之背叛者圣甲虫
Betrayal Scarab of Unbreaking	不破之背叛者圣甲虫
Betrayal Scarab of the Allflame	不灭余烬之背叛者圣甲虫
Beyond Leaguestone	超越赛季石
Beyond Scarab	超越圣甲虫
Beyond Scarab of Corruption	腐化之超越圣甲虫
Beyond Scarab of Haemophilia	放血之超越圣甲虫
Beyond Scarab of Resurgence	复兴之超越圣甲虫
Beyond Scarab of the Invasion	侵袭之超越圣甲虫
Bijoux	地摊货
Binding Shard	高阶点金石碎片
Birth of the Three	三者之诞
Bismuth Flask	灰岩药剂
Black Maw Talisman	黑牙魔符
Black Oil	漆黑圣油
Black Rose of Anarchy	混沌蔷薇
Black Venom	灾厄毒液
Black Widow Talisman	黑寡妇魔符
Blackguard Personnel Files	乌旗守卫私人文件
Blacksmith's Delirium Orb	铁匠的雾魇宝珠
Blacksmith's Whetstone	磨刀石
Blade Blast	乱剑穿心
Blade Flurry	刀刃乱舞
Blade Trap	剑刃陷阱
Blade Vortex	飞刃风暴
Bladed Mace	多刃锤
Bladefall	虚空刀雨
Bladestorm	剑刃风暴
Blasphemer	亵渎者
Blasphemy Support	诅咒光环（辅）
Blast Rain	爆裂箭雨
Blastchain Mine Support	链爆地雷（辅）
Blasting Blade	爆破刀
Blasting Wand	爆破法杖
Blazing Arrow Quiver	燃矢箭袋
Blazing Fragment	焚焰碎片
Blazing Salvo	怒炎穿心
Blessed Call Support	祝福呼唤（辅）
Blessed Orb	祝福石
Blessing of Chayula	夏乌拉的祝福
Blessing of Esh	艾许的祝福
Blessing of God	神佑
Blessing of Tul	托沃的祝福
Blessing of Uul-Netol	乌尔尼多的祝福
Blessing of Xoph	索伏的祝福
Blight	枯萎
Blight Scarab	菌潮圣甲虫
Blight Scarab of Blooming	繁茂之菌潮圣甲虫
Blight Scarab of Bounty	丰饶之菌潮圣甲虫
Blight Scarab of Invigoration	活跃之菌潮圣甲虫
Blight Scarab of the Blightheart	菌心之菌潮圣甲虫
Blight-ravaged Map	菌潮灭绝地图
Blighted Delirium Orb	枯萎的雾魇宝珠
Blighted Incubator	枯化的孕育石
Blighted Map	菌潮地图
Blighted Scouting Report	菌潮侦察报告
Blind Support	致盲（辅）
Blind Venture	盲途
Blinder	袭眼钩
Blinding Aura	盲目光环
Blink Arrow	闪现射击
Blizzard Crown	暴雪之冠
Block Chance Reduction Support	减少格挡几率（辅）
Blood Crucible	赤炼玄炉
Blood Demon	血魔
Blood Offering	生命奉献
Blood Rage	狂野怒火
Blood Raiment	血色之衣
Blood Sap Tincture	血脂酊剂
Blood Sceptre	血色短杖
Blood Viper Talisman	毒血蛇魔符
Blood and Sand	血与沙
Blood of Innocence	纯净之血
Blood-filled Vessel	浸血法器
Bloodlines Leaguestone	血族赛季石
Bloodlust Support	血怒（辅）
Bloodsoaked Banner Support	血染旗帜（辅）
Bloodstained Fossil	溅血化石
Bloodthirst Support	血气（辅）
Blue Pearl Amulet	碧珠护身符
Blueprint	蓝图
Blueprint: Bunker	蓝图：堡垒
Blueprint: Laboratory	蓝图：实验室
Blueprint: Mansion	蓝图：豪宅
Blueprint: Prohibited Library	蓝图：禁断书库
Blueprint: Records Office	蓝图：档案处
Blueprint: Repository	蓝图：储藏库
Blueprint: Smuggler's Den	蓝图：珍宝之地
Blueprint: Tunnels	蓝图：隧道
Blueprint: Underbelly	蓝图：薄弱之地
Blunt Arrow Quiver	钝矢箭袋
Blunt Force Condenser	钝击之力凝聚器
Boarding Axe	万用手斧
Bodyswap	灵体转换
Bog Map	瘴气泥沼
Bone Armour	骨制战甲
Bone Bow	骨制弓
Bone Circlet	灵骨之冠
Bone Crypt Map	古石陵墓
Bone Helmet	唤骨头盔
Bone Offering	装甲奉献
Bone Ring	骨环
Bone Spirit Shield	骨制魔盾
Bonechill Support	彻骨（辅）
Boneshatter	七伤破
Bonespire Support	白骨尖塔（辅）
Bonespire Talisman	脊骨魔符
Book of Reform	抉择之书
Book of Regression	逆行之书
Book of Regrets	后悔之书
Book of Skill	技能之书
Boom Mace	风雷锤
Boon of Justice	司法的恩赐
Boon of the First Ones	先祖赐福
Boot Blade	窃者短匕
Boot Knife	窃者短刃
Borealwood Tincture	冽木酊剂
Bottled Storm	风暴之瓶
Bound Fossil	绑缚化石
Bound Rune	束缚符文
Bound by Flame	烈焰缠身
Boundless Realms	无尽之域
Bounty Rune	富裕符文
Bowyer's Dream	弓匠的梦想
Box of Tripyxis	特里庇希斯之箱
Bramble Valley Map	黑棘谷地
Brand Recall	烙印召回
Branded Kite Shield	圣记鸢盾
Brass Maul	铜影巨锤
Brass Spirit Shield	铜锻魔盾
Breach Leaguestone	裂隙赛季石
Breach Ring	裂隙戒指
Breach Scarab of Instability	不稳之裂隙圣甲虫
Breach Scarab of Resonant Cascade	增涌共鸣之裂隙圣甲虫
Breach Scarab of the Dreamer	逐梦者之圣甲虫
Breach Scarab of the Hive	虫群之裂隙圣甲虫
Breach Scarab of the Incensed Swarm	狂怒虫群之裂隙圣甲虫
Breach Scarab of the Marshal	元帅之裂隙圣甲虫
Breachlord Limbs	裂隙领主肢体
Breakrib Talisman	碎骨魔符
Brimstone Apex Sentinel	硫石巅峰护卫
Brimstone Pandemonium Sentinel	硫石魔域护卫
Brimstone Stalker Sentinel	硫石追猎护卫
Brimstone Treads	踏烟之履
Brinehook's Ducat	布林胡克纪念币
Broad Axe	阔斧
Broad Sword	阔剑
Broadhead Arrow Quiver	宽矢箭袋
Broken Mirror of Kalandra	破碎的卡兰德魔镜
Broken Promises	破灭之诺
Broken Truce	破碎休战
Bronze Apex Sentinel	青铜巅峰护卫
Bronze Gauntlets	青铜护手
Bronze Pandemonium Sentinel	青铜魔域护卫
Bronze Plate	青铜铠甲
Bronze Sceptre	铜锻短杖
Bronze Stalker Sentinel	青铜追猎护卫
Bronze Tower Shield	青铜塔盾
Bronzescale Boots	铜影长靴
Bronzescale Gauntlets	铜影手套
Brother's Gift	兄弟赐福
Brother's Stash	兄弟的秘藏
Brotherhood in Exile	流放兄弟会
Brush, Paint and Palette	笔墨横姿
Brutality Support	残暴（辅）
Brute Force Contract	凶蛮之力合同
Buckskin Tower Shield	鹿皮塔盾
Buckskin Tunic	鹿皮外套
Burial Chambers Map	幽闭墓领
Burial Idol	埋葬雕像
Burial Medallion	葬礼徽章
Buried Treasure	埋葬的宝藏
Burning Arrow	燃烧箭矢
Burning Blood	燃烧之血
Burning Damage Support	增加燃烧伤害（辅）
Burnished Foil	冷芒刺剑
Burnished Spiked Shield	冷芒刺盾
Burst Band	爆破带
Bust of Emperor Caspiro	卡斯皮罗皇帝的胸像
Bust of Gaius Sentari	盖厄斯：山特立的半身像
Bust of Hector Titucius	赫克特：提图瑟的半身像
Bust of Marceus Lioneye	穆希尔斯：狮眼的半身像
Butcher Axe	屠戮之斧
Butcher Knife	屠兽利刃
Butcher Sword	冷血巨剑
Cabalist Regalia	秘术法衣
Cage Map	恶念牢笼
Caldera Map	寂灵之渊
Calendar of Fortune	命运之历
Call the Pyre	苍焰火柱
Call to the First Ones	远古召唤
Calling Wand	召唤法杖
Callous Mask	无情之面
Cameria's Cut	卡梅莉亚的回报
Candlestick Relic	烛台遗物
Canyon Map	炙阳峡谷
Capacity Rod	载荷之杖
Capricious Spiritblade	莫测魂刃
Capture Monster	捕获魔物
Captured Soul of Armala, the Widow	已捕获的寡妇制造者阿玛拉之魂
Captured Soul of Captain Clayborne, The Accursed	已捕获的被诅咒的克莱奔船长之魂
Captured Soul of Captain Tanner Lightfoot	已捕获的幽足坦纳尔队长之魂
Captured Soul of Drek, Apex Hunter	已捕获的权利猎人德里克之魂
Captured Soul of Drought-Maddened Rhoa	已捕获的旱地恐喙鸟之魂
Captured Soul of Erebix, Light's Bane	已捕获的雷吉加候灵魂
Captured Soul of Forest of Flames	已捕获的烈焰之森之魂
Captured Soul of Fragment of Winter	已捕获的冬之碎片之魂
Captured Soul of Glace	已捕获的冻灵之魂
Captured Soul of Gorulis, Will-Thief	已捕获的传奇神盗罗格斯之魂
Captured Soul of Kitava, The Destroyer	已捕获的毁灭者奇塔弗之魂
Captured Soul of Maligaro the Mutilator	已捕获的切断者马雷格罗之魂
Captured Soul of Mephod, the Earth Scorcher	已捕获的撼地者米福德之魂
Captured Soul of Nassar, Lion of the Seas	已捕获的海之雄狮娜萨之魂
Captured Soul of Oak the Mighty	已捕获的巨力欧克之魂
Captured Soul of Shock and Horror	已捕获的恐惧之雷之魂
Captured Soul of Tahsin, Warmaker	已捕获的起乱者塔辛之魂
Captured Soul of Terror of the Infinite Drifts	已捕获的漂泊畏灵之魂
Captured Soul of The Blacksmith	已捕获的恶灵铁匠之魂
Captured Soul of Varhesh, Shimmering Aberration	已捕获的微光巨侍法赫西之魂
Carcass Map	恶臭死域
Cardinal Round Shield	祭者圆盾
Carnal Armour	禁礼之甲
Carnal Boots	禁礼之靴
Carnal Mitts	禁礼护手
Carnal Sceptre	禁礼短杖
Carrion Queen Talisman	食腐虫后魔符
Cartographer's Chisel	制图钉
Cartographer's Delight	制图者的青睐
Cartographer's Delirium Orb	制图师的雾魇宝珠
Cartographer's Incubator	制图师的孕育石
Cartography Scarab of Corruption	腐化之制图者圣甲虫
Cartography Scarab of Escalation	激增之制图者圣甲虫
Cartography Scarab of Risk	险地之制图者圣甲虫
Cartography Scarab of Singularity	奇异之制图者圣甲虫
Cartography Scarab of the Multitude	维度之制图者圣甲虫
Carved Wand	粗纹法杖
Carving Knife	刻骨刀
Cast On Critical Strike Support	暴击时施放（辅）
Cast on Death Support	死亡时施放（辅）
Cast on Melee Kill Support	近战击败时施放（辅）
Cast on Ward Break Support	结界破碎时释放（辅）
Cast when Damage Taken Support	受伤时施放（辅）
Cast when Stunned Support	晕眩时施放（辅）
Cast while Channelling Support	吟唱时施放（辅）
Castle Ruins Map	幽影遗址
Cat's Paw	猫爪刃
Caustic Arrow	腐蚀箭矢
Cedar Tower Shield	松木塔盾
Celestial Armoursmith's Incubator	众星铸甲匠的孕育石
Celestial Blacksmith's Incubator	众星铁匠的孕育石
Celestial Jeweller's Incubator	众星珠宝匠的孕育石
Celestial Stone	天堂之石
Cells Map	幽魂监牢
Cemetery Map	晨曦墓地
Censer Relic	香炉遗物
Census Records	人口普查记录
Ceremonial Axe	血仪之斧
Ceremonial Goblet	庆典酒杯
Ceremonial Kite Shield	祭仪鸢盾
Ceremonial Mace	祭礼之锤
Ceremonial Voidstone	仪庆虚空石
Cerulean Ring	天蓝之戒
Chain Belt	扣链腰带
Chain Boots	链甲长靴
Chain Gloves	链甲手套
Chain Hauberk	锁子长甲
Chain Hook	钩链攻击
Chain Support	连锁（辅）
Chainmail Doublet	护体锁甲
Chainmail Tunic	链甲外衣
Chainmail Vest	锁链背心
Challenging Delirium Orb	艰巨的雾魇宝珠
Challenging Incubator	艰巨的孕育石
Chambers of Impurity Map	不净之殿地图
Champion Kite Shield	斗士鸢盾
Chance to Bleed Support	几率流血（辅）
Chance to Flee Support	几率逃跑（辅）
Chance to Poison Support	低阶毒化（辅）
Channel Map	秘密通道
Chaos Orb	混沌石
Chaos Shard	混沌石碎片
Chaotic Astrolabe	混沌星盘
Chaotic Disposition	浑沌性情
Charan's Sword	查兰之剑
Charged Compass	充能罗盘
Charged Dash	蓄力疾风闪
Charged Mines Support	充能地雷（辅）
Charged Traps Support	充能陷阱（辅）
Chasing Risk	风险追逐
Chateau Map	古堡
Chayula's Breachstone	夏乌拉裂隙石
Chayula's Charged Breachstone	夏乌拉的充能裂隙之石
Chayula's Enriched Breachstone	夏乌拉的强化裂隙之石
Chayula's Flawless Breachstone	夏乌拉的无暇裂隙石
Chayula's Pure Breachstone	夏乌拉的纯净裂隙之石
Checkmate	挫败
Chest Splitter	开膛利刃
Chestplate	胸甲
Chieftain Talisman	酋长魔符
Chimeral Talisman	龙蜥魔符
Chimerascale Boots	奇美拉鳞长靴
Chimerascale Gauntlets	奇美拉鳞手套
Chiming Spirit Shield	魂相魔盾
Chitus' Plum	切特斯的梅果
Choking Guilt	窒息愧疚
Chromatic Orb	幻色石
Chromium Glennach Cairns Watchstone	铬金格伦纳赫石冢守望石
Chromium Haewark Hamlet Watchstone	铬金海沃克村守望石
Chromium Lex Ejoris Watchstone	铬金恩约利斯之律守望石
Chromium Lex Proxima Watchstone	铬金未来之律守望石
Chromium Lira Arthain Watchstone	铬金利拉亚森守望石
Chromium New Vastir Watchstone	铬金新瓦斯蒂尔守望石
Chromium Tirn's End Watchstone	铬金提恩止境守望石
Chromium Valdo's Rest Watchstone	铬金瓦尔多之息守望石
Chronicle of Atzoatl	阿佐亚特编年史
Chrysalis Talisman	虫蛹魔符
Citadel Bow	城塞战弓
Citadel Map	幽闭城塞
Citrine Amulet	黄晶护身符
City Square Map	城中广场
Clarity	清晰
Clasped Boots	环带长靴
Clasped Mitts	环带护手
Clasped Skull	紧扣之颅
Claw Bramble	棘藤之爪
Clear Oil	清澈圣油
Cleave	劈砍
Cleaver	切割者
Close Combat Support	近战（辅）
Close Helmet	护面盔
Cloth Belt	饰布腰带
Cloudwhisper Boots	唤云之靴
Cluster Traps Support	散弹陷阱（辅）
Clutching Talisman	咒箍魔符
Cobalt Apex Sentinel	钴蓝巅峰护卫
Cobalt Jewel	钴蓝珠宝
Cobalt Pandemonium Sentinel	钴蓝魔域护卫
Cobalt Stalker Sentinel	钴蓝追猎护卫
Cobalt Watchstone	钴蓝守望石
Cobra Lash	毒蛇鞭击
Cobra Talisman	眼镜蛇魔符
Coffer Relic	匣柜遗物
Cogs of Disruption	瓦解之轮
Cogwork Ring	齿轮戒指
Coiled Staff	强化长杖
Coiled Wand	盘曲法杖
Coin of Desecration	亵渎硬币
Coin of Knowledge	知识硬币
Coin of Power	力量硬币
Coin of Restoration	回复硬币
Coin of Skill	技能硬币
Cold Penetration Support	冰霜穿透（辅）
Cold River Map	寒霜之河
Cold Snap	霜暴
Cold to Fire Support	寒冰转烈焰（辅）
Cold-attuned Buckler	适寒型轻盾
Colonnade Map	激战柱廊
Colossal Hybrid Flask	高阶复合药剂
Colossal Life Flask	高阶生命药剂
Colossal Mana Flask	高阶魔力药剂
Colossal Tower Shield	巨型塔盾
Colosseum Map	大决斗场
Colosseum Plate	决斗之铠
Colossus Mallet	巨型重锤
Combustion Support	几率点燃（辅）
Commander's Brigandine	指挥者锁甲
Communion Support	神圣宗派（辅）
Companionship Support	忠诚伙伴（辅）
Composite Bow	合成弓
Composite Ring	复合戒指
Compound Bow	复合弓
Compound Spiked Shield	复合刺盾
Comprehensive Scouting Report	综合侦察报告
Concentrated Effect Support	集中效应（辅）
Conductive Quiver	电光箭袋
Conductivity	导电
Conduit Line	导线
Cone Helmet	锥顶盔
Conflagration	燃火箭雨
Confront Nashta	跟纳希塔对峙
Congregation Support	亡灵大军（辅）
Congregator Wand	集合法杖
Conjurer Boots	咒者长靴
Conjurer Gloves	咒者手套
Conjurer's Vestment	咒者长衣
Conjuror of Rot	腐化咒师
Conqueror Idol	征服者雕像
Conqueror's Helmet	霸王战盔
Conquest Chainmail	征战锁甲
Conquest Helmet	征服之盔
Conquest Lamellar	征服盔甲
Consecrated Path	奉献之路
Conservatory Map	古塔内堂
Constrictor-Occupied Map	裂界守卫：绞杀占领的地图
Contagion	顽疾
Contract: A Matter of Honour	契约：事关荣誉
Contract: A Mundane Sample	契约：平凡样本
Contract: Bunker	契约：堡垒
Contract: Credit Where Credit's Due	契约：诚信至上
Contract: Disengagement	契约：分崩离析
Contract: Enoch's Remains	契约：伊诺克的遗骸
Contract: Enoch's Whereabouts	契约：伊诺克的下落
Contract: Finding Opal	契约：寻找欧珀
Contract: Findings for Fidium	契约：借力打力
Contract: Flying False Colours	契约：冒名顶替
Contract: Follow the Paper Trail	契约：来龙去脉
Contract: Grocery List	契约：杂货清单
Contract: Hyrri's Gift	契约：定情之物
Contract: Isla's Designs	契约：伊斯拉设计图
Contract: Isla's Prototypes	契约：伊斯拉的原型机
Contract: Karst's Revenge	契约：为卡斯特复仇
Contract: Laboratory	契约：实验室
Contract: Mansion	契约：豪宅
Contract: Opal's Jewels	契约：欧珀的珠宝
Contract: Prohibited Library	契约：禁断书库
Contract: Rational Tools	契约：理性工具
Contract: Records Office	契约：档案处
Contract: Repository	契约：储藏库
Contract: Slaver's Revenge	契约：奴隶之怒
Contract: Smuggler's Den	契约：珍宝之地
Contract: Stolen Lockpicks	契约：失窃的工具箱
Contract: The Admiral's Records	契约：上将黑料
Contract: The Book of Jamanra	契约：亚曼拉之书
Contract: The Finest Costumes	契约：最佳服饰
Contract: The Nameless Play	契约：无名大戏
Contract: The Negotiation	契约：讨价还价
Contract: The Rescue	契约：救援行动
Contract: The Vinderi Bomb	契约：温氏炸弹
Contract: The Wedding Dress	契约：结婚礼服
Contract: Trial Run	契约：赛跑
Contract: Tunnels	契约：隧道
Contract: Underbelly	契约：薄弱之地
Controlled Blaze Support	精准炽炎（辅）
Controlled Destruction Support	精准破坏（辅）
Convening Wand	召集法杖
Conversion Trap	迷魅陷阱
Convocation	号召
Convoking Wand	召集法杖
Cooldown Recovery Support	冷却回复（辅）
Copper Kris	铜锻波刃
Copper Plate	铜锻板甲
Copper Sword	青铜短剑
Copper Tower Shield	铜锻塔盾
Coral Amulet	珊瑚护身符
Coral Forest Chart	珊瑚密林海图
Coral Reef Chart	珊瑚暗礁海图
Coral Ring	珊瑚戒指
Coral Ruins Map	珊瑚遗迹
Cord Belt	细线腰带
Core Map	核心
Coronal Leather	光耀皮甲
Coronal Maul	花冠重锤
Corroded Blade	锈斑巨剑
Corroded Fossil	腐蚀化石
Corroded Tower Shield	斑驳塔盾
Corrugated Buckler	波纹轻盾
Corrupt	腐化
Corrupting Cry Support	腐化战吼（辅）
Corrupting Fever	腐灼热瘟
Corsair Sword	海贼长刀
Corundum Flask	刚玉药剂
Corvine Charm	暗鸦咒符
Cosmic Apex Sentinel	宇宙巅峰近卫
Cosmic Fragment	寰宇碎片
Cosmic Reliquary Key	圣物厅钥匙：宇宙
Costly Curio	无价之宝
Council of Cats	猫咪议会
Counter-Thaumaturgy Contract	逆向奇术合同
Coursing Current Support	冰电奔涌（辅）
Courtesan Sword	花魁之剑
Courthouse Map	失序教院
Courtyard Map	奇术之庭
Courtyard of Wasting Map	荒废之庭地图
Coves Map	疾风峡湾
Coveted Possession	饥渴之占
Crack Mace	开裂锤
Crackling Lance	霹雳长枪
Craicic Lure	深海之诱
Craicic Talisman	深海魔符
Crater Map	陨坑
Creeping Frost	电光寒霜
Cremation	火葬
Crescent Splinter	新月裂片
Crescent Staff	新月长杖
Crest of Ezomyr	艾兹麦之冠
Crest of the Elderslayers	裂界屠杀者之冠
Crested Golden Idol	金色戴冠神像
Crested Tower Shield	荣冠塔盾
Crimson Jewel	赤红珠宝
Crimson Oil	绯红圣油
Crimson Raiment	绯红之衣
Crimson Round Shield	绯红圆盾
Crimson Temple Map	玫红神殿
Crimson Township Map	绯红小镇
Crimson Watchstone	猩红守望石
Critical Strike Affliction Support	毒化（辅）
Croaker Talisman	鸣蛙魔符
Crude Bow	粗制弓
Crude Sensing Charm	粗制感知魔符
Crude Ward	粗制结界
Cruelty Support	凌厉（辅）
Crusader Boots	圣战长靴
Crusader Buckler	圣战轻盾
Crusader Chainmail	圣战锁甲
Crusader Gloves	圣战手套
Crusader Helmet	圣战之盔
Crusader Plate	征战重铠
Crusader's Exalted Orb	圣战者的崇高石
Crushing Fist	粉碎重拳
Crushing Force Magnifier	破坏之力放大器
Cryonic Ring	冰凝戒指
Crypt Armour	地穴战甲
Cryptic Apex Sentinel	神秘巅峰护卫
Cryptic Pandemonium Sentinel	神秘魔域护卫
Cryptic Stalker Sentinel	神秘追猎护卫
Crystal Belt	水晶腰带
Crystal Ore Map	冰冷通道
Crystal Sceptre	水晶短杖
Crystal Wand	水晶法杖
Crystalfall Support	水晶陨落（辅）
Crystalline Geode	水晶矿簇
Crystallised Rancour	憎恨结晶
Cube Of Absorption	融合方晶
Cull the Weak Support	弱肉强食（辅）
Culling Strike Support	终结（辅）
Cured Quiver	火焰箭袋
Cursed Crypt Map	咒怨陵墓
Cursed Ground Support	诅咒之地（辅）
Cursed Words	恶言诅咒
Curved Blade	弯刃
Cutlass	军用长刃
Cutthroat's Garb	死神之装
Cyaxan's Ducat	西亚克桑纪念币
Cyclone	旋风斩
Dagger Axe	匕斧
Damage Infusion	伤害灌注
Damage on Full Life Support	满血伤害（辅）
Damnation	咒缚
Dance in the White	白霜漫舞
Dancing Sword	舞动之剑
Dark Bargain	黑暗交易
Dark Dreams	黑暗之梦
Dark Forest Map	夜语幽林
Dark Marionette	黑暗木偶
Dark Reaper	黑暗死神
Dark Temptation	黑暗的引诱
Darker Half	黑暗半面
Darksteel Treads	乌钢之履
Darkwood Sceptre	乌木短杖
Dash	冲刺
Dead Man's Sulphur	亡者硫磺
Deadcaller Bellows	招魂风箱
Deadhand Talisman	亡手魔符
Deadly Ailments Support	致命异常状态（辅）
Deadly Joy	致命之愉
Deafening Essence of Anger	愤怒之破空精华
Deafening Essence of Anguish	煎熬之破空精华
Deafening Essence of Contempt	轻视之破空精华
Deafening Essence of Doubt	疑惑之破空精华
Deafening Essence of Dread	忌惮之破空精华
Deafening Essence of Envy	忌妒之破空精华
Deafening Essence of Fear	恐惧之破空精华
Deafening Essence of Greed	贪婪之破空精华
Deafening Essence of Hatred	憎恨之破空精华
Deafening Essence of Loathing	厌恶之破空精华
Deafening Essence of Misery	凄惨之破空精华
Deafening Essence of Rage	肆虐之破空精华
Deafening Essence of Scorn	傲视之破空精华
Deafening Essence of Sorrow	哀惜之破空精华
Deafening Essence of Spite	刻毒之破空精华
Deafening Essence of Suffering	苦难之破空精华
Deafening Essence of Torment	折磨之破空精华
Deafening Essence of Woe	悲痛之破空精华
Deafening Essence of Wrath	雷霆之破空精华
Deafening Essence of Zeal	热情之破空精华
Death	死亡
Death Aura	陨命光环
Death Bow	死亡之弓
Deathly Designs	致命谋划
Decanter Spiritus	聚魂美酒
Decay Support	腐蚀（辅）
Decayed Voidstone	腐坏虚空石
Decaying Fragment	枯败碎片
Decaying Reliquary Key	圣物厅钥匙：腐蚀
Deception Contract	欺诈合同
Deceptive Astrolabe	欺诈星盘
Decimation Bow	猎魂之弓
Decorative Axe	富贵之斧
Decoy Totem	诱饵图腾
Decurve Bow	直弓
Dedication to the Goddess	女神祭献
Deep One Talisman	深渊魔符
Deerskin Boots	鹿皮短靴
Deerskin Gloves	鹿皮手套
Defiance Banner	抗争之旗
Defiled Cathedral Map	不洁教堂
Deft Fossil	机巧化石
Deicide Mask	弑神之面
Dekhara's Resolve	德卡拉的决心
Delirious Scouting Report	亢奋侦察报告
Delirium Orb	雾魇宝珠
Delirium Scarab	惊悸迷雾圣甲虫
Delirium Scarab of Delusions	妄念之惊悸迷雾圣甲虫
Delirium Scarab of Mania	狂躁之惊悸迷雾圣甲虫
Delirium Scarab of Neuroses	神经之惊悸迷雾圣甲虫
Delirium Scarab of Paranoia	偏执之惊悸迷雾圣甲虫
Dementophobia	恐魔症
Demigod's Wager	半神的赌局
Demolition Contract	爆破合同
Demon Crown	恶魔之冠
Demon Dagger	魔灵短匕
Demon's Horn	魔角法杖
Dense Fossil	致密化石
Deregulation Scroll	解除卷轴
Desecrate	亵渎
Desecrated Virtue	被亵渎的美德
Desert Brigandine	荒野锁铠
Desert Map	贫瘠之地
Desert Spring Map	荒漠绿洲
Deshret's Banner	迪虚瑞特的红旗
Despair	绝望
Desperate Crusade	绝望圣战
Despot Axe	霸主巨斧
Destined to Crumble	殒落的命运
Destiny Leather	命运皮甲
Destroyer Regalia	灭世法衣
Destructive Link	毁灭羁绊
Determination	坚定
Detonate Dead	爆灵术
Detonate Mines	引爆地雷
Devour Support	吞噬（辅）
Devourer Talisman	吞噬者魔符
Devouring Fragment	灭界碎片
Devouring Totem	吞噬图腾
Devout Chainmail	虔诚链甲
Dextral Catalyst	右旋催化剂
Dialla's Subjugation	达拉夫人的宝石
Diamond Flask	宝钻药剂
Diamond Ring	宝钻戒指
Dig Map	掘地之牢
Dire Pelt	恐兽皮盔
Disapprobation Axe	否认斧
Discharge	解放
Discipline	纪律
Discorectangle Slam	魔方之击
Disdain	蔑视
Divination Scarab of Pilfering	搜掠之神恩圣甲虫
Divination Scarab of Plenty	充裕之神恩圣甲虫
Divination Scarab of The Cloister	遁世之神恩圣甲虫
Divine Beauty	至美圣容
Divine Blast	神圣冲击
Divine Blessing Support	神圣祝福（辅）
Divine Crown	神启头冠
Divine Ire	圣怨
Divine Justice	神圣的正义
Divine Life Flask	不朽生命药剂
Divine Mana Flask	不朽魔力药剂
Divine Orb	神圣石
Divine Retribution	神圣报应
Divine Sentinel Support	神圣哨兵（辅）
Divine Shard	神性碎片
Divine Vessel	禁灵之瓶
Diviner's Delirium Orb	预言师的雾魇宝珠
Diviner's Incubator	预言者孕育石
Djinn-Touched Vaal Orb	巨灵触碰的瓦尔宝珠
Doedre's Madness	德瑞竞之狂
Dominating Blow	霸气之击
Domination Leaguestone	支配赛季石
Domination Scarab	支配圣甲虫
Domination Scarab of Apparitions	幽灵之支配圣甲虫
Domination Scarab of Evolution	进化之支配圣甲虫
Domination Scarab of Terrors	惊魂之支配圣甲虫
Doryani's Epiphany	多里亚尼的启蒙
Double Axe	双刃巨斧
Double Claw	双刃爪
Double Strike	双重打击
Dragon Mace	龙之锤
Dragonbone Rapier	龙骨细剑
Dragonscale Boots	龙鳞长靴
Dragonscale Doublet	龙鳞护甲
Dragonscale Gauntlets	龙鳞手套
Dragoon Sword	骑兵军刀
Draining Eshgraft	汲取的艾许之嫁接
Draped in Dreams	梦之涟漪
Dread Banner	恐怖之旗
Dread Maul	威权巨锤
Dream Furnace	梦想熔炉
Dream Mace	梦境之锤
Dreamquest Slippers	探梦之鞋
Driftwood Club	朽木之棒
Driftwood Maul	朽木巨锤
Driftwood Sceptre	朽木短杖
Driftwood Spiked Shield	朽木刺盾
Driftwood Wand	朽木法杖
Drox's Citadel Map	狄洛克斯要塞地图
Drox's Crest	狄洛克斯之冠
Druidic Alchemist	德鲁伊炼金师
Dry Sea Map	干枯之海
Dual Strike	双持打击
Duality	二刀流
Ducat of Tsoatha's Gift	索阿萨赠礼之纪念币
Ducat of the Eucarid Isle	魔虾岛之纪念币
Ducat of the Fallen Stars	陨星之纪念币
Ducat of the Foul Kin	邪秽血族之纪念币
Ducat of the Grasping Deep	贪婪深渊之纪念币
Ducat of the Undead Sea	不死之海之纪念币
Dunes Map	暮色沙丘
Dungeon Map	禁魂炎狱
Dusk Blade	暮色之刃
Dusk Ring	戒指：暮色
Duskwalk Slippers	踏暮之鞋
Dying Anguish	消逝之怒
Dying Light	消逝的光芒
Eagle Claw	鹰爪刃
Earth Drinker	大地吞食者
Earthbreaker Support	裂地之灵（辅）
Earthquake	震地
Earthshatter	尖刺战吼
Eber's Key	依波之钥
Ebony Tower Shield	乌木塔盾
Echo of Loneliness	孤寂之回响
Echo of Reverence	敬仰之回响
Echo of Trauma	创伤之回响
Echoes of Love	爱的回音
Eclipse Staff	月蚀长杖
Eclipse Support	月蚀（辅）
Edify Support	启发（辅）
Eelskin Boots	鳗皮短靴
Eelskin Gloves	鳗皮手套
Eelskin Sole	鳗皮鞋底
Eelskin Tunic	鳗皮之衣
Efficacy Support	效能（辅）
Einhar's Memory	伊恩哈尔的回忆
Elder Sword	智者长剑
Elder's Exalted Orb	裂界者的崇高石
Elder's Orb	裂界之玉
Eldritch Blasphemy Support	古神亵渎（辅）
Eldritch Chaos Orb	古灵混沌石
Eldritch Exalted Orb	古灵崇高石
Eldritch Eye	古灵之目
Eldritch Incubator	可怕的孕育石
Eldritch Orb of Annulment	古灵剥离石
Eldritch Perfection	古灵完满
Eldritch Voidstone	古灵虚空石
Electroshock Scroll	电击卷轴
Elegant Foil	贵族细剑
Elegant Ringmail	权贵环甲
Elegant Round Shield	权贵圆盾
Elegant Sword	贵族之剑
Elemental Army Support	元素大军（辅）
Elemental Damage with Attacks Support	武器元素伤害（辅）
Elemental Focus Support	元素集中（辅）
Elemental Hit	元素打击
Elemental Penetration Support	元素穿透（辅）
Elemental Projectiles	元素投掷物
Elemental Proliferation Support	元素扩散（辅）
Elemental Weakness	元素要害
Elevated Sextant	尊崇六分仪
Elixir of Allure	真爱药水
Emberstone Apex Sentinel	余烬巅峰护卫
Emberstone Pandemonium Sentinel	余烬魔域护卫
Emberstone Stalker Sentinel	余烬追猎护卫
Embroidered Gloves	刺绣手套
Emperor of Purity	纯净帝王
Emperor's Luck	帝运
Empower Support	赋予（辅）
Empty Coffin	空棺材
Enamel Brooch	珐琅胸针
Enameled Buckler	釉彩轻盾
Enchant	符咒
Enchanted Incubator	附魔孕育石
Endless Night	无尽夜晚
Endothermic Buckler	吸热型轻盾
Endurance Charge on Melee Stun Support	近战击晕获得耐力球（辅）
Enduring Cry	坚决战吼
Energy Blade	能量之刃
Energy Leech Support	能量偷取（辅）
Energy Sword	能量之刃
Enervating Grasp	虚弱之握
Enfeeble	衰弱
Engineer's Orb	制箱岩
Engineer's Shard	制箱岩碎片
Engineering Contract	工程学合同
Engraved Greatsword	符文巨剑
Engraved Hatchet	雕文战斧
Engraved Ultimatum	符文致命贪婪
Engraved Wand	符文法杖
Enhance Support	增幅（辅）
Enkindling Orb	启明石
Enlighten Support	启蒙（辅）
Enoch's Tags	伊诺克的标牌
Enshrouded Body Armour	雾隐胸甲
Enshrouded Boots	雾隐皮靴
Enshrouded Gloves	雾隐手套
Enshrouded Helmet	雾隐头盔
Enshrouded Shield	雾隐盾牌
Enslaver-Occupied Map	裂界守卫：奴役占领的地图
Ensnaring Arrow	诱捕之箭
Enthalpic Ring	炽能戒指
Envy	嫉妒
Eradicator-Occupied Map	裂界守卫：寂灭占领的地图
Erupting Xophgraft	喷发的索伏之嫁接
Escaped Prototype	逃逸的原型
Esh's Breachstone	艾许裂隙石
Esh's Charged Breachstone	艾许的充能裂隙之石
Esh's Enriched Breachstone	艾许的强化裂隙之石
Esh's Flawless Breachstone	艾许的无暇裂隙石
Esh's Pure Breachstone	艾许的纯净裂隙之石
Espionage Disguise Kit	间谍易容工具
Essence Burner	精华灶台
Essence Drain	精华吸取
Essence Leaguestone	精华赛季石
Essence Scarab	精华圣甲虫
Essence Scarab of Adaptation	应变之精华圣甲虫
Essence Scarab of Ascent	升格之精华圣甲虫
Essence Scarab of Calcification	钙化之精华圣甲虫
Essence Scarab of Stability	稳定之精华圣甲虫
Essence of Delirium	谵妄精华
Essence of Desolation	哀恸精华
Essence of Horror	极恐精华
Essence of Hysteria	浮夸精华
Essence of Insanity	错乱精华
Essential Keyring	普通钥匙环
Estoc	穿甲刺剑
Estuary Map	赤寒河岸
Etched Greatsword	术雕巨剑
Etched Hatchet	蚀刻战斧
Etched Kite Shield	刻文鸢盾
Etched in Blood	以血镌刻
Eternal Blessing Support	永恒祝福 （辅）
Eternal Bonds	永恒羁绊
Eternal Burgonet	永恒坚盔
Eternal Life Flask	永恒生命药剂
Eternal Mana Flask	永恒魔力药剂
Eternal Orb	永恒宝珠
Eternal Sword	永恒之剑
Ethereal Blade	虚空飞刃
Ethereal Bow	虚灵之弓
Ethereal Knives	虚空匕首
Eventuality Rod	潜能之杖
Ever-Changing	变幻无定
Eviscerate	剔骨
Exalted Implant	崇高植入体
Exalted Orb	崇高石
Exalted Shard	崇高石碎片
Excavation Map	挖掘场
Exceptional Black Scythe Artifact	卓越黑镰神器
Exceptional Broken Circle Artifact	卓越裂环神器
Exceptional Eldritch Ember	卓越古灵余烬
Exceptional Eldritch Ichor	卓越古灵溶液
Exceptional Order Artifact	卓越教团神器
Exceptional Sun Artifact	卓越烈日神器
Excommunicate Support	神圣驱逐（辅）
Exemplar Support	英勇典范（辅）
Exhausting Spirit Shield	力竭魔盾
Exothermic Tower Shield	排热型塔盾
Exotic Coinage	异域铸币
Expedition Logbook	先祖秘藏日志
Expedition Scarab	先祖秘藏圣甲虫
Expedition Scarab of Archaeology	考古之先祖秘藏圣甲虫
Expedition Scarab of Infusion	灌注之先祖秘藏圣甲虫
Expedition Scarab of Runefinding	觅符之先祖秘藏圣甲虫
Expedition Scarab of Verisium Powder	维金之先祖秘藏圣甲虫
Expert Retaliation Support	专擅反击（辅）
Explorer's Scouting Report	探索侦察报告
Explosive Arrow	爆炸箭矢
Explosive Concoction	爆破灵药
Explosive Trap	爆炸陷阱
Exquisite Blade	精致之刃
Exquisite Leather	精制皮甲
Exsanguinate	赤炼魔光
Eye Gouger	刺眼钩
Eye of Conquest	征服之眼
Eye of Winter	凛冬之眼
Eyes of Zeal	狂巫之眼
Ez Myrae Tome	艾兹麦尔卷册
Ezomyte Axe	艾兹麦巨斧
Ezomyte Blade	艾兹麦巨剑
Ezomyte Burgonet	艾兹麦坚盔
Ezomyte Dagger	艾兹麦之匕
Ezomyte Spiked Shield	艾兹麦刺盾
Ezomyte Staff	艾兹麦长杖
Ezomyte Tower Shield	艾兹麦塔盾
Faceted Fossil	棱面化石
Facetor's Lens	费斯特的透镜
Factory Map	工厂遗迹
Fading Reflecting Mist	衰退倒映薄雾
Faithful Helmet	信仰之盔
Falling Crystals	天坠冰晶
Familial Contract	家族契约
Fancy Foil	华丽细剑
Fangjaw Talisman	齿鲨魔符
Farric Lure	大地之诱
Farric Talisman	大地魔符
Faster Attacks Support	快速攻击（辅）
Faster Casting Support	快速施法（辅）
Faster Projectiles Support	快速投射（辅）
Fateful Meeting	命中注定
Father's Love	慈父之爱
Faun's Horn	兽角法杖
Feathered Arrow Quiver	飞羽箭袋
Feeding Frenzy Support	狂噬（辅）
Fencer Helm	击剑士之盔
Fenumal Lure	暗夜之诱
Fenumal Talisman	暗夜魔符
Feral Incubator	野性的孕育石
Fertile Catalyst	丰沃催化剂
Festival Mask	节庆之面
Fickle Spiritblade	无常魂刃
Field Lamellar	野战薄甲
Fields Map	无边原野
Fiend Dagger	兽血短匕
Fiery Cannibal	炽焰食人族
Filled Coffin	满载之棺
Fine Delirium Orb	良好的雾魇宝珠
Fine Incubator	上等孕育石
Fine Lockpick	良好解密工具
Fine Sensing Charm	良好感知魔符
Fine Sharpening Stone	良好磨刀石
Fingerless Silk Gloves	丝绸手套
Fir Round Shield	杉木圆盾
Fire Arrow Quiver	火灵箭袋
Fire Of Unknown Origin	无根之火
Fire Penetration Support	火焰穿透（辅）
Fire Trap	火焰陷阱
Fire Weapon	烈焰武器
Fireball	火球
Firefly	萤火虫
Firestorm	烈炎风暴
Fishing Rod	鱼竿
Fishscale Gauntlets	鱼鳞手套
Fissure Support	裂缝（辅）
Fist of War Support	战争铁拳（辅）
Flame Dash	烈焰冲刺
Flame Hellion Talisman	烈炎地狱犬魔符
Flame Link	烈炎羁绊
Flame Surge	怒焰奔腾
Flame Wall	烈焰之墙
Flameblast	烈焰爆破
Flamecaller Xophgraft	唤火者的索伏之嫁接
Flamethrower Trap	掷火陷阱
Flamewood Support	焚木烈火（辅）
Flammability	易燃
Flammable Shot	诱燃射击
Flanged Arrowhead	法兰箭头
Flanged Drill	法兰钻头
Flanged Mace	护体之锤
Flare Mace	明亮锤
Flaring Allflame Ember of Abyss	深渊之耀焰不灭余烬
Flaring Allflame Ember of Breachlords	裂隙领主之耀焰不灭余烬
Flaring Allflame Ember of Kalguurans	卡古兰之耀焰不灭余烬
Flaring Allflame Ember of Scientists	科学家之耀焰不灭余烬
Flaring Allflame Ember of The First Ones	初生之耀焰不灭余烬
Flaring Allflame Ember of Wildwood Cultists	荒林教徒之耀焰不灭余烬
Flaring Allflame Ember of the Vaal	瓦尔之耀焰不灭余烬
Flashfire Blade	闪火刀
Flashpowder Keg	闪光粉桶
Flask of Welakath	维拉克斯烧瓶
Flaying Knife	残体利刃
Fleet Orders	舰队命令
Flesh Compass	血肉罗盘
Flesh Offering	血肉奉献
Flesh and Stone	血肉与岩石
Flesh of Xesht	薛斯的血肉
Fleshgraft	血肉嫁接
Fleshripper	裂肉者
Flicker Strike	闪现打击
Flickerflame Blade	火焰刀
Flooded Mine Map	积水矿坑
Fluted Bascinet	全罩战盔
Focal Stone	卵石
Focused Amulet	聚焦项链
Focused Ballista Support	弩炮集火（辅）
Focused Channelling Support	专注吟唱（辅）
Foliate Brooch	叶饰胸针
Footman Sword	士兵巨剑
Forbidden Contract	禁断契约
Forbidden Lamp	禁断灯
Forbidden Power	禁忌之力
Forbidden Rite	禁断典仪
Forbidden Scripture	禁断经卷
Forbidden Tattoo of the Duelist	决斗者的禁忌文身
Forbidden Tattoo of the Marauder	野蛮人的禁忌文身
Forbidden Tattoo of the Ranger	游侠的禁忌文身
Forbidden Tattoo of the Scion	贵族的禁忌文身
Forbidden Tattoo of the Shadow	暗影的禁忌文身
Forbidden Tattoo of the Templar	圣堂武僧的禁忌文身
Forbidden Tattoo of the Witch	女巫的禁忌文身
Forbidden Tome	禁域典籍
Forbidden Woods Map	禁断之林
Foreboding Incubator	预兆孕育石
Forest Tiger	森林猛虎
Forest Warrior	森林战士
Forge of the Phoenix Map	不死鸟锻台
Forgotten Reliquary Key	圣物厅钥匙：忘却
Fork Support	分裂（辅）
Forking River Map	分叉之河
Formless Ring	无形戒指
Fortify Support	护体（辅）
Fortress Map	上古堡垒
Fossilised Delirium Orb	石化的雾魇宝珠
Fossilised Incubator	化石孕育石
Fossilised Spirit Shield	石化魔盾
Foul Hand	秽污之手
Foul Staff	恶灵长杖
Foulborn Exalted Orb	秽生崇高石
Foulborn Orb of Augmentation	秽生增幅石
Foulborn Regal Orb	秽生富豪石
Foulgrasp Support	邪秽之握（辅）
Foundry Bow	铸造弓
Foundry Map	锻晶车间
Foxhide Sole	狐皮鞋底
Fractured Fossil	分裂化石
Fracturing Orb	破溃宝珠
Fracturing Shard	破溃碎片
Fragment of Constriction	裂界守卫：约束碎片
Fragment of Emptiness	空虚碎片
Fragment of Enslavement	裂界守卫：奴役碎片
Fragment of Eradication	裂界守卫：寂灭碎片
Fragment of Knowledge	知识碎片
Fragment of Purification	裂界守卫：净世碎片
Fragment of Shape	塑形碎片
Fragment of Terror	恐怖碎片
Fragmentation Scroll	破碎卷轴
Fragmented Delirium Orb	破碎的雾魇宝珠
Fragmented Incubator	破碎的孕育石
Fragmenting Arrowhead	裂片箭头
Freezing Pulse	冰霜脉冲
Freezing Tulgraft	急冻的托沃之嫁接
Frenzy	狂怒
Fresh Meat Support	鲜肉（辅）
Friendship	友谊
Fright Claw	恐惧之爪
Fright Maul	恐惧重锤
Frigid Bond Support	冰冽连接（辅）
Frigid Fossil	冰冽化石
From Bone to Ashes	从骨到灰
Frontier Leather	边戍皮甲
Frost Blades	冰霜之刃
Frost Bomb	寒霜爆
Frost Hellion Talisman	冰霜地狱犬魔符
Frost Shield	冰霜护盾
Frost Wall	冰墙
Frostbite	冻伤
Frostblink	冰霜闪现
Frostbolt	寒冰弹
Frostmage Support	寒霜法师（辅）
Frozen Cabins Map	冻结之舱
Frozen Cannibal	冰封食人族
Frozen Legion	冰封军团
Fruiting Astrolabe	果实星盘
Fugitive Boots	逃亡之靴
Fugitive Ring	逃亡戒指
Fulgurite Tincture	雷岩酊剂
Full Chainmail	连身锁甲
Full Dragonscale	连身龙鳞铠
Full Leather	连身皮甲
Full Plate	连身铠甲
Full Ringmail	连身环甲
Full Scale Armour	连身鳞甲
Full Wyrmscale	连身龙鳞战甲
Full Wyvernscale	连身腾龙鳞甲
Fumarole Tar	喷火焦油
Fundamental Fossil	根基化石
Fungal Astrolabe	真菌星盘
Fungal Hollow Map	孢子空谷
Further Invention	更新发明
Gale Crown	飓风之冠
Galvanic Arrow	电光箭
Galvanic Field	电流场
Gardens Map	花园迷宫
Gargantuan Talisman	巨像魔符
Gavel	坚锤
Gemcutter's Incubator	宝石匠的孕育石
Gemcutter's Mercy	宝石匠的仁慈
Gemcutter's Prism	宝石匠的棱镜
Gemcutter's Promise	宝石匠的允诺
Gemcutters Lens	宝石匠的透镜
Gemini Claw	双子战爪
Gemstone Sword	宝石之剑
General's Brigandine	将军铠甲
General's Cry	将军之吼
General's Helmet	将军战盔
Generosity Support	和善（辅）
Geode Map	水晶洞穴
Geodesic Ring	地线戒指
Geomancer's Incubator	占地者的孕育石
Ghastly Eye Jewel	苍白之凝珠宝
Ghetto Map	赤贫居所
Ghostflame Blade	鬼火长剑
Giant Life Flask	巨型生命药剂
Giant Mana Flask	巨型魔力药剂
Giantslayer Helmet	巨人屠夫战盔
Gift of Asenath	安赛娜丝的馈赠
Gift of the Gemling Queen	宝石皇后的赠礼
Gift to the Goddess	女神之礼
Gilded Abyss Scarab	镀金的深渊圣甲虫
Gilded Ambush Scarab	镀金的强袭圣甲虫
Gilded Axe	金柄之斧
Gilded Bestiary Scarab	镀金的猎魔圣甲虫
Gilded Blight Scarab	镀金的菌潮圣甲虫
Gilded Breach Scarab	镀金的裂隙圣甲虫
Gilded Buckler	金面轻盾
Gilded Cartography Scarab	镀金的制图者圣甲虫
Gilded Divination Scarab	镀金的神恩圣甲虫
Gilded Elder Scarab	镀金的裂界者圣甲虫
Gilded Expedition Scarab	镀金的先祖秘藏圣甲虫
Gilded Fossil	镶金化石
Gilded Harbinger Scarab	镀金的先驱圣甲虫
Gilded Legion Scarab	镀金的军团圣甲虫
Gilded Reliquary Scarab	镀金的遗物厅圣甲虫
Gilded Sallet	金面护盔
Gilded Shaper Scarab	镀金的塑界者圣甲虫
Gilded Sulphite Scarab	镀金的亚硫酸盐圣甲虫
Gilded Torment Scarab	镀金的苦痛圣甲虫
Gilded Ultimatum Scarab	镀金的致命贪婪圣甲虫
Girded Tower Shield	征战塔盾
Glacial Cascade	冰川之刺
Glacial Hammer	冰霜之锤
Glacial Shield Swipe	冰川盾袭
Glacier Map	冰川
Gladiator Helmet	角斗者之盔
Gladiator Plate	角斗重铠
Gladius	斗士长剑
Glass Shank	玻璃利片
Glassblower's Bauble	玻璃弹珠
Glimmer of Hope	希望微光
Gloam Ring	戒指：薄暮
Glorious Leather	荣耀皮甲
Glorious Plate	荣耀战铠
Glowing Silhouette	光铸剪影
Gluttony Support	暴食（辅）
Gluttony of Elements	元素饕餮
Glyphic Fossil	雕刻化石
Gnarled Branch	朽木之干
Goat's Horn	羊角法杖
Goathide Boots	羊皮短靴
Goathide Buckler	羊皮轻盾
Goathide Gloves	羊皮手套
Goatman Talisman	羊人魔符
Gold	金币
Gold Amulet	帝金护身符
Gold Flask	黄金药剂
Gold Ring	金光戒指
Golden Blade	金色之刃
Golden Bracers	黄金臂甲
Golden Brooch	金色胸针
Golden Buckler	金阳轻盾
Golden Caligae	黄金缠鞋
Golden Ceremonial Mask	金色庆典面具
Golden Flame	黄金圣炎
Golden Grotesque	金色小丑
Golden Hand	黄金之手
Golden Hetzapal Idol	金色赫扎帕神像
Golden Hoop	金环
Golden Key	黄金钥匙
Golden Kris	金光波刃
Golden Mantle	黄金战甲
Golden Mask	黄金之面
Golden Matatl Idol	金色马泰尔神像
Golden Napuatzi Idol	金色娜帕齐神像
Golden Obi	金羽腰带
Golden Oil	金色圣油
Golden Page	黄金之页
Golden Plate	金耀之铠
Golden Prayer Idol	金色祈祷者塑像
Golden Sacrificial Glyph	金色祭符
Golden Slave Idol	金色奴隶塑像
Golden Visage	金色面具
Golden Watchstone	金色守望石
Golden Wreath	金黄花环
Golden Xoplotli Idol	金色夏卜拉利神像
Goliath Gauntlets	巨灵护手
Goliath Greaves	巨灵胫甲
Goliath Talisman	巨人魔符
Gouger	穿体凿
Grace	优雅
Graceful Sword	权贵之剑
Grand Black Scythe Artifact	至高黑镰神器
Grand Broken Circle Artifact	至高裂环神器
Grand Eldritch Ember	上级古灵余烬
Grand Eldritch Ichor	上级古灵溶液
Grand Life Flask	优质生命药剂
Grand Mana Flask	优质魔力药剂
Grand Order Artifact	至高教团神器
Grand Ringmail	雄壮环甲
Grand Sun Artifact	至高烈日神器
Grandmaster Keyring	巅峰钥匙环
Granite Flask	坚岩药剂
Grappler	捕捉者
Grasping Astrolabe	贪婪星盘
Grasping Mail	扼杀链甲
Grave Knowledge	亡灵智慧
Grave Trough Map	荒坟凹地
Graveyard Map	堕影墓场
Great Crown	强化巨盔
Great Helmet	巨盔
Great Mallet	刚猛巨锤
Great Maw Talisman	巨大裂齿兽魔符
Great White Claw	白灵之爪
Greater Ancestral Call Support	高阶先祖召唤（辅）
Greater Black Scythe Artifact	高级黑镰神器
Greater Broken Circle Artifact	高级裂环神器
Greater Chain Support	高阶连锁（辅）
Greater Devour Support	高阶吞噬（辅）
Greater Eldritch Ember	高级古灵余烬
Greater Eldritch Ichor	高级古灵溶液
Greater Fork Support	高阶分裂（辅）
Greater Kinetic Instability Support	高阶念动失稳（辅）
Greater Life Flask	良质生命药剂
Greater Mana Flask	良质魔力药剂
Greater Multiple Projectiles Support	高阶多重投射（辅）
Greater Multistrike Support	高阶多重打击（辅）
Greater Order Artifact	高级教团神器
Greater Spell Cascade Support	高阶多重范围施法（辅）
Greater Spell Echo Support	高阶施法回响（辅）
Greater Sun Artifact	高级烈日神器
Greater Unleash Support	高阶释出（辅）
Greater Volley Support	高阶齐射（辅）
Greatwolf Talisman	狼王魔符
Greust's Necklace	古斯特的项链
Grinning Fetish	远古之祭
Gripped Gloves	擒拿手套
Grizzly Pelt	灰熊皮盔
Grotto Map	幽暗地穴
Ground Slam	裂地之击
Grove Bow	丛林猎弓
Growing Wombgift	成长孕育赠礼
Guardian Turtle	守卫巨龟
Guardian's Blessing Support	守卫祝福（辅）
Guardian's Challenge	守卫的挑战
Guarding Gauntlets	护卫手甲
Gut Ripper	裂脏钩
Gutting Knife	重伤短刀
Haemocombustion Scroll	焚血卷轴
Half-remembered Goliath	遗世巨像
Haliotis Glyph	雕纹:孔螺
Hallow Support	圣化（辅）
Hallowed Hybrid Flask	祝福复合药剂
Hallowed Life Flask	祝福生命药剂
Hallowed Mana Flask	祝福魔力药剂
Hammered Buckler	铆钉轻盾
Hand of Arimor	阿利摩之手
Handmouth	口噬之手
Hapihapi's Charm	哈比哈比的魔符
Harbinger Bow	先驱者之弓
Harbinger Map	先驱者地图
Harbinger Scarab	先驱圣甲虫
Harbinger Scarab of Obelisks	尖碑之先驱圣甲虫
Harbinger Scarab of Regency	代位之先驱圣甲虫
Harbinger Scarab of Warhoards	战利之先驱圣甲虫
Harbinger's Orb	先驱石
Harbinger's Shard	先驱石碎片
Hardening Uulgraft	硬化的乌尔尼多之嫁接
Harlequin Mask	鹰喙之面
Harmonic Spirit Shield	和谐魔盾
Harmony of Souls	魂之和谐
Harpy Rapier	魔喙细剑
Harpyskin Boots	鹰妖皮靴
Harpyskin Gloves	鹰妖皮手套
Harrowing Throng Support	亡灵大军（辅）
Harvest Scarab	庄园圣甲虫
Harvest Scarab of Cornucopia	富饶之庄园圣甲虫
Harvest Scarab of Doubling	倍增之庄园圣甲虫
Haste	迅捷
Hatred	憎恨
Haunted Bascinet	魂萦战盔
Haunted Mansion Map	幽魂宅邸
Haunting Shadows	幽影纠缠
Headman's Sword	行刑巨剑
Headsman Axe	行刑巨斧
Heart Coil	核心线圈
Heart of Flame	烈焰之心
Heart of the Gargoyle	石像之心
Heat-attuned Tower Shield	适热型塔盾
Heathen Wand	异徒法杖
Heavy Arrow Quiver	重矢箭袋
Heavy Belt	重革腰带
Heavy Quiver	重矢箭袋
Heavy Strike	重击
Hedron Bow	多面弓
Helical Ring	螺纹戒指
Hellion's Paw	魔爪刃
Her Mask	她的面具
Herald of Agony	苦痛之捷
Herald of Ash	灰烬之捷
Herald of Ice	寒冰之捷
Herald of Purity	纯净之捷
Herald of Thunder	闪电之捷
Heterochromia	阴阳眼
Hex Bloom Support	魔蛊绽放（辅）
Hexblast	魔蛊爆炸
Hexclaw Talisman	幻爪魔符
Hexpass Support	魔蛊通道（辅）
Hextoad Support	魔蛊蟾蜍（辅）
Hextouch Support	蛊咒（辅）
Hidden Item	隐藏物品
High-Impact Mine Support	高爆地雷（辅）
Highborn Bow	贵族之弓
Highborn Staff	贵族长杖
Highland Blade	高山重刃
Hinekora's Hair	辛格拉之发
Hinekora's Lock	辛格拉的发辫
His Burning Message	焚世箴言
History	历史
Hiveborn Support	裂隙虫群（辅）
Hivebrain Gland	虫脑腺体
Hollow Fossil	镂空化石
Hollowpoint Arrowhead	中空箭头
Hollowpoint Dagger	折叠匕首
Holy Chainmail	圣语锁甲
Holy Flame Totem	圣焰图腾
Holy Hammers	神圣之锤
Holy Strike	神圣打击
Holy Sweep	神圣横扫
Home	家园
Honed Cleaver	磨利砍刀
Honoured Incubator	荣光孕育石
Honoured Tattoo of the Barbarian	野蛮人的尊贵文身
Honoured Tattoo of the Berserker	狂战士的尊贵文身
Honoured Tattoo of the Dove	鸽子的尊贵文身
Honoured Tattoo of the Flock	狼群的尊贵文身
Honoured Tattoo of the Flood	洪水的尊贵文身
Honoured Tattoo of the Hatungo	哈图纳格斯的尊贵文身
Honoured Tattoo of the Hunter	猎人的尊贵文身
Honoured Tattoo of the Makanga	玛坎卡的尊贵文身
Honoured Tattoo of the Mountain	高山的尊贵文身
Honoured Tattoo of the Oak	橡树的尊贵文身
Honoured Tattoo of the Pa	父亲的尊贵文身
Honoured Tattoo of the Pillager	掠夺者的尊贵文身
Honoured Tattoo of the Sky	天空的尊贵文身
Honoured Tattoo of the Storm	风暴的尊贵文身
Honoured Tattoo of the Tuatara	巨蜥的尊贵文身
Honoured Tattoo of the Turtle	巨龟的尊贵文身
Honoured Tattoo of the Warlord	督军的尊贵文身
Honoured Tattoo of the Wise	智者的尊贵文身
Hooded Cloak	连帽披风
Hook Sword	钩爪剑
Hope	希望
Horizon Shard	平行石碎片
Horned Scarab of Awakening	觉醒之犄角圣甲虫
Horned Scarab of Bloodlines	血族之犄角圣甲虫
Horned Scarab of Glittering	闪光之犄角圣甲虫
Horned Scarab of Nemeses	死地之犄角圣甲虫
Horned Scarab of Pandemonium	魔域之犄角圣甲虫
Horned Scarab of Preservation	恩护之犄角圣甲虫
Horned Scarab of Tradition	传统之犄角圣甲虫
Horned Sceptre	犄角短杖
Horned Skull	荆棘之颅
Horned Talisman	尖角魔符
House of Mirrors	明镜
Hubris	狂妄
Hubris Circlet	灵主之环
Hulking Miscreation	笨重畸怪
Humility	谦逊
Hunter Hood	猎者之兜
Hunter's Exalted Orb	猎人的崇高石
Hunter's Resolve	猎者之愿
Hunter's Reward	猎人的奖赏
Hussar Brigandine	轻骑锁甲
Hybrid Arachnid Talisman	混血异蛛魔符
Hydra	九头蛇
Hydrascale Boots	火蝮鳞长靴
Hydrascale Gauntlets	火蝮鳞手套
Hydrosphere	水源法球
Hypnotic Eye Jewel	安睡之凝珠宝
Hypothermia Support	急冻（辅）
I See Brothers	兄弟之容
Ice Bite Support	霜咬（辅）
Ice Crash	寒冰冲击
Ice Nova	冰霜新星
Ice Shot	冰霜射击
Ice Spear	冰矛
Ice Trap	冰冻陷阱
Iceberg Map	极寒冰原
Icefire	霜火
Icicle Mine	冰锥地雷
Igneous Geode	火岩矿簇
Ignite	点燃
Ignite Proliferation Support	点燃扩散（辅）
Imbued Catalyst	灌注催化剂
Imbued Wand	魔性法杖
Immolate Support	献祭（辅）
Immortal Call	不朽怒嚎
Immortal Resolve	不朽决心
Imp Crown	小鬼之冠
Imp Dagger	魔性之刃
Impact Force Propagator	冲击之力扩散器
Impale Support	穿刺（辅）
Impaling Uulgraft	穿刺的乌尔尼多之嫁接
Impending Doom Support	末日将至（辅）
Imperfect Adherent of Zarokh	扎洛卡
Imperfect Astral Lich	残次星界巫妖
Imperfect Blasphemer	残次亵渎者
Imperfect Blood Demon	残次血魔
Imperfect Conjuror of Rot	残次腐化咒师
Imperfect Dancing Sword	残次舞动之剑
Imperfect Dark Marionette	残次黑暗木偶
Imperfect Dark Reaper	残次黑暗死神
Imperfect Druidic Alchemist	残次德鲁伊炼金师
Imperfect Eldritch Eye	残次古灵之目
Imperfect Escaped Prototype	残次逃逸的原型
Imperfect Fiery Cannibal	残次炽焰食人族
Imperfect Forest Tiger	残次森林猛虎
Imperfect Forest Warrior	残次森林战士
Imperfect Frozen Cannibal	残次冰封食人族
Imperfect Guardian Turtle	残次守卫巨龟
Imperfect Half-remembered Goliath	残次遗世巨像
Imperfect Hulking Miscreation	残次笨重畸怪
Imperfect Hydra	残次九头蛇
Imperfect Judgemental Spirit	残次审判之魂
Imperfect Meatsack	残次血肉皮囊
Imperfect Memories	不完美的回忆
Imperfect Naval Officer	残次海军军官
Imperfect Needle Horror	残次飞棘魔
Imperfect Pain Artist	残次苦痛尊师
Imperfect Primal Demiurge	残次原始匠神
Imperfect Primal Thunderbird	残次原始雷鸟
Imperfect Restless Knight	残次无宁骑士
Imperfect Riftcaster	残次裂隙术士
Imperfect Runic Skeleton	残次符文魔侍
Imperfect Sanguimancer Demon	残次血咒恶魔
Imperfect Sawblade Horror	残次锯刃魔
Imperfect Serpent Warrior	残次蠕蛇战士
Imperfect Shadow Berserker	残次暗影狂徒
Imperfect Shadow Construct	残次暗影构造体
Imperfect Slashing Horror	残次乱刃魔
Imperfect Spider Matriarch	残次蛛巢主母
Imperfect Spirit of Fortune	残次运势之魂
Imperfect Warlord	残次督军
Imperial Bow	帝国之弓
Imperial Buckler	帝国轻盾
Imperial Claw	帝国战爪
Imperial Delirium Orb	帝国的雾魇宝珠
Imperial Enshrouding Crystal	帝国雾隐水晶
Imperial Legacy	帝国的遗产
Imperial Maul	帝国重锤
Imperial Skean	帝国短匕
Imperial Staff	帝国长杖
Impossible Crystal	罕见水晶
Imprint	印记
Imprinted Bestiary Orb	拓印的封魔之玉
Incandescent Invitation	炽焰的邀请
Incense of Keth	克斯熏香
Incinerate	烧毁
Increased Area of Effect Support	增大范围（辅）
Increased Critical Damage Support	提高暴击伤害（辅）
Increased Critical Strikes Support	提高暴击几率（辅）
Increased Duration Support	延长时间（辅）
Incursion Scarab	穿越圣甲虫
Incursion Scarab of Champions	冠军之穿越圣甲虫
Incursion Scarab of Invasion	侵入之穿越圣甲虫
Incursion Scarab of Timelines	时流之穿越圣甲虫
Indigo Oil	靛青圣油
Infantry Brigandine	步兵锁甲
Infernal Axe	狱火之刃
Infernal Blade	炼狱刀
Infernal Blow	炼狱之击
Infernal Cry	炼狱战吼
Infernal Legion Support	炎军（辅）
Infernal Sweep	炼狱裂击
Infernal Sword	狱炎重剑
Infernal Talc	炼狱之粉
Infested Valley Map	疫源林谷
Infiltrator Boots	渗透者长靴
Infiltrator Mitts	渗透者护手
Influenced Scouting Report	影响侦察报告
Influencing Scarab of Hordes	部落之影响圣甲虫
Influencing Scarab of Interference	干涉之影响圣甲虫
Influencing Scarab of the Elder	裂界者之影响圣甲虫
Influencing Scarab of the Shaper	塑界者之影响圣甲虫
Infused Channelling Support	灌能吟唱（辅）
Infused Engineer's Orb	灌注的制箱岩
Infused Incubator	灌注孕育石
Innervate Support	闪电支配（辅）
Inscribed Ultimatum	贪婪战书
Inspiration Support	启迪（辅）
Instilling Orb	灌顶石
Intensify Support	法术凝聚（辅）
Intimidating Cry	威吓战吼
Intrinsic Catalyst	内在催化剂
Intuitive Link	直觉羁绊
Invasion Leaguestone	侵略赛季石
Invention Support	发明（辅）
Invert the Rules Support	逆转规则（辅）
Inya's Key	尹亚之钥
Iolite Ring	青石戒指
Iron Circlet	铁锻之冠
Iron Flask	坚铁药剂
Iron Gauntlets	铁锻护手
Iron Greaves	铁锻胫甲
Iron Grip Support	钢铁之握（辅）
Iron Hat	粗铁盔
Iron Mask	铁锻之面
Iron Ring	锻铁戒指
Iron Sceptre	冷铁短杖
Iron Staff	铁锻长杖
Iron Will Support	钢铁意志（辅）
Ironscale Boots	铁影长靴
Ironscale Gauntlets	铁影手套
Ironwood Buckler	钢木轻盾
Ironwood Tincture	铁木酊剂
Item Quantity Support	物品数量增幅（辅）
Item Rarity Support	物品稀有度增幅（辅）
Ivory Bow	象牙弓
Ivory Spirit Shield	象牙魔盾
Ivory Temple Map	白玉神庙
Ivory Watchstone	纯白守望石
Jack in the Box	惊喜盒
Jade Amulet	翠玉护身符
Jade Chopper	碎玉大斧
Jade Flask	翠玉药剂
Jade Hatchet	碎玉斧
Jagged Foil	锯状薄刃
Jagged Fossil	锯齿化石
Jagged Maul	狼牙重锤
Jamanra, the Legendary Warrior	传奇武士亚曼拉
Jasper Axe	灵玉斧
Jasper Chopper	灵玉巨斧
Jester Mask	弄臣之面
Jet Amulet	杰特护身符
Jet Ring	杰特戒指
Jewelled Foil	宝饰细剑
Jeweller's Delirium Orb	珠宝匠的雾魇宝珠
Jeweller's Orb	工匠石
Jewellery Recombinator	珠宝重组器
Jingling Spirit Shield	灵相魔盾
Jolting Eshgraft	震击的艾许之嫁接
Journey Rune	旅途符文
Journey Tattoo of Makanui	玛鲁伊的旅途文身
Journey Tattoo of the Body	身躯的旅途文身
Journey Tattoo of the Mind	意志的旅途文身
Journey Tattoo of the Soul	灵魂的旅途文身
Journeyman Cartographer's Seal	中级封界印
Judgement Staff	审判长杖
Judgemental Spirit	审判之魂
Judging Voices	审判之音
Jungle Valley Map	剧毒林谷
Justified Ambition	志向高远
Kalguuran Delirium Orb	卡古兰雾魇宝珠
Kalguuran Incubator	卡古兰孕育石
Kalguuran Scarab	卡古兰圣甲虫
Kalguuran Scarab of Enriching	富足之卡古兰圣甲虫
Kalguuran Scarab of Guarded Riches	森严重宝之卡古兰圣甲虫
Kalguuran Scarab of Refinement	精炼之卡古兰圣甲虫
Kamasan Idol	卡马萨雕像
Kaom's Greaves	冈姆胫甲
Kaom's Plate	冈姆的重铠
Karst's Lockpicks	卡斯特的解密工具
Karui Axe	卡鲁古斧
Karui Chopper	卡鲁巨斧
Karui Enshrouding Crystal	卡鲁雾隐水晶
Karui Maul	卡鲁重锤
Karui Sceptre	卡鲁短杖
Katakohi's Ducat	卡塔科希纪念币
Keeper's Corruption	守护者之腐
Key of Devotion	奉献之钥
Key of Strength	力量之钥
Key to Decay	腐坏之匙
Key to the Crucible	熔魂之匙
Keyblade	宝钥之刃
Kinetic Blast	力量爆破
Kinetic Bolt	念动飞箭
Kinetic Fusillade	念动齐射
Kinetic Instability Support	念动失稳（辅）
Kinetic Rain	念动之雨
Kinetic Wand	念动法杖
Kirac's Memory	奇拉克的回忆
Kishara's Ducat	琪莎拉纪念币
Kishara's Star	琪莎拉之星
Knight Helm	骑士之盔
Knockback Support	击退（辅）
Kraityn's Amulet	克雷顿的古灵之记
Laboratory Map	实验密室
Labrys	双影巨斧
Lacerate	破空斩
Lacewood Spirit Shield	软橡魔盾
Lachrymal Necrosis	泪腺坏死
Lacquered Buckler	漆彩轻盾
Lacquered Garb	漆彩束衣
Lacquered Helmet	漆彩之盔
Lair Map	巢穴
Lair of the Hydra Map	九头蛇巢穴
Laminated Kite Shield	合板鸢盾
Lancing Steel	断金之刃
Lantador's Lost Love	兰塔朵迷惘之爱
Lapis Amulet	海玉护身符
Large Cluster Jewel	大型星团珠宝
Large Hybrid Flask	大型复合药剂
Large Life Flask	大型生命药剂
Large Mana Flask	大型魔力药剂
Last Hope	最后希望
Last Stand	背水一战
Lathi	武术长杖
Latticed Ringmail	精制环甲
Lava Chamber Map	熔岩之殿
Lava Lake Map	熔岩之湖
Lavish Wombgift	丰裕孕育赠礼
Layered Kite Shield	层板鸢盾
Lead Sceptre	铅铸短杖
Leap Slam	跃击
Leather Belt	皮革腰带
Leather Bracers	皮革护腕
Leather Cap	皮帽
Leather Hood	革兜
Leatherscale Boots	粗鳞皮靴
Left to Fate	听天由命
Legion Boots	军团长靴
Legion Gloves	军团手套
Legion Hammer	军团之锤
Legion Plate	军团战铠
Legion Scarab	军团圣甲虫
Legion Scarab of Eternal Conflict	永战之军团圣甲虫
Legion Scarab of Officers	军官之军团圣甲虫
Legion Scarab of The Sekhema	丝克玛之军团圣甲虫
Legion Scarab of Treasures	宝藏之军团圣甲虫
Legion Sword	军团长剑
Less Duration Support	持续时间总降（辅）
Lesser Black Scythe Artifact	次级黑镰神器
Lesser Broken Circle Artifact	次级裂环神器
Lesser Eldritch Ember	次级古灵余烬
Lesser Eldritch Ichor	次级古灵溶液
Lesser Order Artifact	次级教团神器
Lesser Reduced Mana Cost Support	低阶减小魔力消耗（辅）
Lesser Sun Artifact	次级烈日神器
Lethal Dose Support	致死剂量（辅）
Lethean Temptation	遗忘诱惑
Leviathan Gauntlets	海怪护手
Leviathan Greaves	海怪胫甲
Leyline Gloves	雷线手套
Leyline Map	荒凉原野
Lich's Circlet	巫妖之冠
Life Gain on Hit Support	击中生命回复（辅）
Life Leech Support	生命偷取（辅）
Life Rune	生命符文
Lifetap Support	赤炼（辅）
Light Brigandine	轻锁甲
Light Quiver	轻巧箭袋
Light and Truth	光与真实
Lighthouse Map	孤岛灯塔
Lightless Astrolabe	暗光星盘
Lightning Arrow	闪电箭矢
Lightning Channel	闪电链结
Lightning Circle	雷霆之环
Lightning Conduit	闪电通道
Lightning Penetration Support	闪电穿透（辅）
Lightning Spire Trap	电塔陷阱
Lightning Strike	闪电打击
Lightning Tendrils	电能释放
Lightning Trap	闪电陷阱
Lightning Warp	闪电传送
Linden Kite Shield	椴木鸢盾
Lingering Remnants	稍纵即逝
Lion Pelt	狮首皮盔
Lion Sword	狮爪巨剑
Lithe Blade	细刃
Living Ice	活化冰
Living Lightning Support	活体闪电（辅）
Lockpicking Contract	解密术合同
Locus Mine Support	核心地雷（辅）
Lone Antler Talisman	孤角魔符
Lonely Fragment	孤寂碎片
Lonely Reliquary Key	圣物厅钥匙：孤寂
Lonely Warrior	孤胆英雄
Long Bow	长弓
Long Staff	长杖
Longsword	大剑
Longtooth Talisman	长牙魔符
Lookout Map	危墙之地
Lordly Plate	领主护铠
Loricated Ringmail	覆体环甲
Lost Worlds	失落帝国
Love Through Ice	跨冰之恋
Loyalty	忠诚
Loyalty Tattoo of Ahuana	阿华纳的忠诚文身
Loyalty Tattoo of Akoya	阿寇亚的忠诚文身
Loyalty Tattoo of Ikiaho	伊基阿霍的忠诚文身
Loyalty Tattoo of Kahuturoa	卡胡图罗阿的忠诚文身
Loyalty Tattoo of Kaom	冈姆的忠诚文身
Loyalty Tattoo of Kiloava	基洛瓦的忠诚文身
Loyalty Tattoo of Maata	玛塔的忠诚文身
Loyalty Tattoo of Rakiata	拉其塔的忠诚文身
Loyalty Tattoo of Tawhanuku	陶哈努库的忠诚文身
Loyalty Tattoo of Utula	尤图拉的忠诚文身
Lucent Fossil	透光化石
Luck of the Vaal	瓦尔的眷顾
Lucky Bastion	幸运堡垒
Lucky Connections	好运连连
Lucky Deck	命运垂青
Luminous Astrolabe	锃亮的星盘
Luminous Trove	锃亮的宝箱
Lunaris Circlet	月影之冠
Lupine Charm	幽狼咒符
Lustrous Ward	光辉结界
Lycia's Invocation of Acrobatics	莉西娅的恳求：移形换影
Lycia's Invocation of Ancestral Bond	莉西娅的恳求：先祖魂约
Lycia's Invocation of Arrow Dancing	莉西娅的恳求：箭矢闪跃
Lycia's Invocation of Avatar of Fire	莉西娅的恳求：火之化身
Lycia's Invocation of Blood Magic	莉西娅的恳求：祭血术
Lycia's Invocation of Call to Arms	莉西娅的恳求：召集部队
Lycia's Invocation of Conduit	莉西娅的恳求：能量连接
Lycia's Invocation of Crimson Dance	莉西娅的恳求：玫红之舞
Lycia's Invocation of Divine Shield	莉西娅的恳求：神威之盾
Lycia's Invocation of Eldritch Battery	莉西娅的恳求：异能魔力
Lycia's Invocation of Elemental Equilibrium	莉西娅的恳求：元素之相
Lycia's Invocation of Elemental Overload	莉西娅的恳求：元素超载
Lycia's Invocation of Eternal Youth	莉西娅的恳求：青春永驻
Lycia's Invocation of Ghost Dance	莉西娅的恳求：幽灵舞步
Lycia's Invocation of Ghost Reaver	莉西娅的恳求：灵能护体
Lycia's Invocation of Glancing Blows	莉西娅的恳求：斗转星移
Lycia's Invocation of Hex Master	莉西娅的恳求：邪法宗师
Lycia's Invocation of Imbalanced Guard	莉西娅的恳求：失衡卫士
Lycia's Invocation of Iron Grip	莉西娅的恳求：钢铁之握
Lycia's Invocation of Iron Reflexes	莉西娅的恳求：霸体
Lycia's Invocation of Iron Will	莉西娅的恳求：钢铁意志
Lycia's Invocation of Lethe Shade	莉西娅的恳求：忘川之影
Lycia's Invocation of Magebane	莉西娅的恳求：法师克星
Lycia's Invocation of Mind over Matter	莉西娅的恳求：心灵升华
Lycia's Invocation of Minion Instability	莉西娅的恳求：复仇之灵
Lycia's Invocation of Pain Attunement	莉西娅的恳求：苦痛灵曲
Lycia's Invocation of Perfect Agony	莉西娅的恳求：完美苦痛
Lycia's Invocation of Point Blank	莉西娅的恳求：零点射击
Lycia's Invocation of Precise Technique	莉西娅的恳求：技艺精湛
Lycia's Invocation of Resolute Technique	莉西娅的恳求：坚毅之心
Lycia's Invocation of Runebinder	莉西娅的恳求：符文绑定者
Lycia's Invocation of Solipsism	莉西娅的恳求：唯我独尊
Lycia's Invocation of Supreme Ego	莉西娅的恳求：无上自我
Lycia's Invocation of Unwavering Stance	莉西娅的恳求：烈士意志
Lycia's Invocation of Vaal Pact	莉西娅的恳求：瓦尔冥约
Lycia's Invocation of Versatile Combatant	莉西娅的恳求：多面好手
Lycia's Invocation of Wicked Ward	莉西娅的恳求：恶毒结界
Lycia's Invocation of Wind Dancer	莉西娅的恳求：风舞者
Lycia's Invocation of Zealot's Oath	莉西娅的恳求：狂热誓言
Lycia's Invocation of the Agnostic	莉西娅的恳求：惘信者
Lycia's Invocation of the Impaler	莉西娅的恳求：穿刺者
Lynx Talisman	猞猁魔符
Lysah's Respite	莉莎之息
MTX Wrapper	商城物品礼盒
Machinations Support	诡诈阴谋（辅）
Maddening Incubator	狂躁的孕育石
Maddening Object	疯狂之物
Maelström Staff	风暴长杖
Mage's Vestment	博学长衣
Magistrate Crown	行政者战冠
Magma Hound Talisman	熔岩猎犬魔符
Magmatic Ore	熔岩矿材
Magmatic Tower Shield	熔岩塔盾
Magnetism Support	磁力（辅）
Magnum Opus	代表作
Mahogany Tower Shield	桃木塔盾
Maim Support	瘫痪（辅）
Majestic Pelt	威武皮盔
Majestic Plate	庄严之铠
Malevolence	怨毒光环
Malformation Map	畸形亡域
Maligaro's Map	马雷格罗的地图
Maligaro's Spike	马雷格罗的尖刺
Malign Fangs	恶毒之牙
Mallet	千斤锤
Maltreatment Axe	凌虐斧
Man With Bear	人熊合一
Mana Leech Support	魔力偷取（辅）
Mana-Infused Staff	注魔长杖
Manabond	缚魔电场
Manaforged Arrows Support	法铸箭矢（辅）
Mandible Talisman	巨颚魔符
Manifold Ring	集成戒指
Map	地图
Map (Tier 1)	地图（1 阶）
Map (Tier 10)	地图（10 阶）
Map (Tier 11)	地图（11 阶）
Map (Tier 12)	地图（12 阶）
Map (Tier 13)	地图（13 阶）
Map (Tier 14)	地图（14 阶）
Map (Tier 15)	地图（15 阶）
Map (Tier 16)	地图（16 阶）
Map (Tier 2)	地图（2 阶）
Map (Tier 3)	地图（3 阶）
Map (Tier 4)	地图（4 阶）
Map (Tier 5)	地图（5 阶）
Map (Tier 6)	地图（6 阶）
Map (Tier 7)	地图（7 阶）
Map (Tier 8)	地图（8 阶）
Map (Tier 9)	地图（9 阶）
Maple Round Shield	枫木圆盾
Maraketh Bow	马拉克斯弓
Maraketh Enshrouding Crystal	马拉克斯雾隐水晶
Marble Amulet	大理石护身符
Mark On Hit Support	击中时施加印记（辅）
Marshall's Brigandine	元帅锁铠
Marshes Map	绝望沼泽
Martyr Boots	先烈长靴
Martyr Gloves	先烈手套
Master Cartographer's Seal	大师封界印
Master Key	主钥
Master Lockpick	卓越解密工具
Matryoshka	套娃
Mausoleum Map	王陵
Maven's Chisel of Avarice	贪婪之贤主钉
Maven's Chisel of Divination	神恩之贤主钉
Maven's Chisel of Procurement	征用之贤主钉
Maven's Chisel of Proliferation	激增之贤主钉
Maven's Chisel of Scarabs	圣甲虫之贤主钉
Maven's Invitation: Glennach Cairns	贤主之邀：格伦纳赫石冢
Maven's Invitation: Haewark Hamlet	贤主之邀：海沃克村
Maven's Invitation: Lex Ejoris	贤主之邀：恩约利斯之律
Maven's Invitation: Lex Proxima	贤主之邀：未来之律
Maven's Invitation: Lira Arthain	贤主之邀：利拉亚森
Maven's Invitation: New Vastir	贤主之邀：新瓦斯蒂尔
Maven's Invitation: The Atlas	贤主之邀：异界图鉴
Maven's Invitation: The Elderslayers	贤主之邀：裂界屠杀者
Maven's Invitation: The Feared	贤主之邀：恐惧
Maven's Invitation: The Forgotten	贤主之邀：虚空忆境
Maven's Invitation: The Formed	贤主之邀：塑界守卫
Maven's Invitation: The Hidden	贤主之邀：裂隙领主
Maven's Invitation: The Remembered	贤主之邀：裂隙领主
Maven's Invitation: The Twisted	贤主之邀：裂界守卫
Maven's Invitation: Tirn's End	贤主之邀：提恩止境
Maven's Invitation: Valdo's Rest	贤主之邀：瓦尔多之息
Mawr Blaidd	狼之信物
Maze Map	冥神之域
Maze of the Minotaur Map	牛头人迷宫
Meat Shield Support	肉盾（辅）
Meatgrinder	戮魂重锤
Meatsack	血肉皮囊
Mechalarm Belt	警戒腰带
Mechanical Belt	机关腰带
Medicine Chest	医药箱
Medium Cluster Jewel	中型星团珠宝
Medium Hybrid Flask	中型复合药剂
Medium Life Flask	中型生命药剂
Medium Mana Flask	中型魔力药剂
Melee Physical Damage Support	近战物理伤害（辅）
Melee Splash Support	近战伤害扩散（辅）
Memory of Loneliness	孤寂之回忆
Memory of Reverence	敬仰之回忆
Memory of Trauma	创伤之回忆
Mercenary Warrant	佣兵凭证
Merciless Armament	无情军械
Merrick's Ducat	梅里克纪念币
Merveil's Wedding Dress	莫薇儿的婚纱
Mesa Map	赤红山地
Mesh Boots	网眼长靴
Mesh Gloves	网眼手套
Message in a Bottle	漂流瓶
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
Metadata/Items/Amulets/AmuletGamble	随机项链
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
Metadata/Items/AnimalCharms/DexAnimalCharm	幽狼咒符
Metadata/Items/AnimalCharms/IntAnimalCharm	暗鸦咒符
Metadata/Items/AnimalCharms/StrAnimalCharm	蛮熊咒符
Metadata/Items/Archnemesis/ArchnemesisMod	罪恶枷锁词缀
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
Metadata/Items/Armours/BodyArmours/BodyDexGamble	随机闪避胸甲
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
Metadata/Items/Armours/BodyArmours/BodyDexIntGamble	随机闪避和能量护盾胸甲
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
Metadata/Items/Armours/BodyArmours/BodyIntGamble	随机能量护盾胸甲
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
Metadata/Items/Armours/BodyArmours/BodyStrDexGamble	随机护甲和闪避胸甲
Metadata/Items/Armours/BodyArmours/BodyStrDexInt1	祭礼束衣
Metadata/Items/Armours/BodyArmours/BodyStrDexInt2	扼杀链甲
Metadata/Items/Armours/BodyArmours/BodyStrGamble	随机护甲胸甲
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
Metadata/Items/Armours/BodyArmours/BodyStrIntGamble	随机护甲和能量护盾胸甲
Metadata/Items/Armours/BodyArmours/BodyStrTemp	冈姆的重铠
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
Metadata/Items/Armours/Boots/BootsDexGamble	随机闪避靴子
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
Metadata/Items/Armours/Boots/BootsDexIntGamble	随机闪避和能量护盾靴子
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
Metadata/Items/Armours/Boots/BootsIntGamble	随机能量护盾靴子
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
Metadata/Items/Armours/Boots/BootsStrDexGamble	随机护甲和闪避靴子
Metadata/Items/Armours/Boots/BootsStrGamble	随机护甲靴子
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
Metadata/Items/Armours/Boots/BootsStrIntGamble	随机护甲和能量护盾靴子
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
Metadata/Items/Armours/Gloves/GlovesDexGamble	随机闪避手套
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
Metadata/Items/Armours/Gloves/GlovesDexIntGamble	随机闪避和能量护盾手套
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
Metadata/Items/Armours/Gloves/GlovesIntGamble	随机能量护盾手套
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
Metadata/Items/Armours/Gloves/GlovesStrDexGamble	随机护甲和闪避手套
Metadata/Items/Armours/Gloves/GlovesStrGamble	随机护甲手套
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
Metadata/Items/Armours/Gloves/GlovesStrIntGamble	随机护甲和能量护盾手套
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
Metadata/Items/Armours/Helmets/HelmetDexGamble	随机闪避头盔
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
Metadata/Items/Armours/Helmets/HelmetDexIntGamble	随机闪避和能量护盾头盔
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
Metadata/Items/Armours/Helmets/HelmetIntGamble	随机能量护盾头盔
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
Metadata/Items/Armours/Helmets/HelmetStrDexGamble	随机护甲和闪避头盔
Metadata/Items/Armours/Helmets/HelmetStrDexRitual1	悲伤面具
Metadata/Items/Armours/Helmets/HelmetStrDexRitual2	赎罪面具
Metadata/Items/Armours/Helmets/HelmetStrDexRitual3	忏悔面具
Metadata/Items/Armours/Helmets/HelmetStrGamble	随机护甲头盔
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
Metadata/Items/Armours/Helmets/HelmetStrIntGamble	随机护甲和能量护盾头盔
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
Metadata/Items/Armours/Shields/ShieldDexGamble	随机闪避盾牌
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
Metadata/Items/Armours/Shields/ShieldDexIntGamble	随机闪避和能量护盾盾牌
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
Metadata/Items/Armours/Shields/ShieldIntGamble	随机能量护盾盾牌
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
Metadata/Items/Armours/Shields/ShieldStrDexGamble	随机护甲和闪避盾牌
Metadata/Items/Armours/Shields/ShieldStrE1	排热型塔盾
Metadata/Items/Armours/Shields/ShieldStrE2	熔岩塔盾
Metadata/Items/Armours/Shields/ShieldStrE3	适热型塔盾
Metadata/Items/Armours/Shields/ShieldStrGamble	随机护甲盾牌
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
Metadata/Items/Armours/Shields/ShieldStrIntGamble	随机护甲和能量护盾盾牌
Metadata/Items/AtlasExiles/AddModToRareCrusader	圣战者的崇高石
Metadata/Items/AtlasExiles/AddModToRareHunter	猎人的崇高石
Metadata/Items/AtlasExiles/AddModToRareRedeemer	救赎者的崇高石
Metadata/Items/AtlasExiles/AddModToRareWarlord	督军的崇高石
Metadata/Items/AtlasExiles/ApplyInfluence	觉醒者之石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_1	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_2	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_3	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_4	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_5	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_6	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_7	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade1_8	猩红守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_1	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_2	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_3	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_4	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_5	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_6	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_7	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade2_8	钴蓝守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_1	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_2	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_3	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_4	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_5	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_6	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_7	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade3_8	翠绿守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_1	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_2	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_3	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_4	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_5	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_6	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_7	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgrade4_8	金色守望石
Metadata/Items/AtlasUpgrades/AtlasRegionUpgradeFinal	纯白守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_1	铬金海沃克村守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_2	铬金提恩止境守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_3	铬金未来之律守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_4	铬金恩约利斯之律守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_5	铬金新瓦斯蒂尔守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_6	铬金格伦纳赫石冢守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_7	铬金瓦尔多之息守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable1_8	铬金利拉亚森守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_1	铂金海沃克村守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_2	铂金提恩止境守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_3	铂金未来之律守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_4	铂金恩约利斯之律守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_5	铂金新瓦斯蒂尔守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_6	铂金格伦纳赫石冢守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_7	铂金瓦尔多之息守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable2_8	铂金利拉亚森守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_1	钛金海沃克村守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_2	钛金提恩止境守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_3	钛金未来之律守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_4	钛金恩约利斯之律守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_5	钛金新瓦斯蒂尔守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_6	钛金格伦纳赫石冢守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_7	钛金瓦尔多之息守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradeCraftable3_8	钛金利拉亚森守望石
Metadata/Items/AtlasUpgrades/AtlasUpgradePrimordial1	仪庆虚空石
Metadata/Items/AtlasUpgrades/AtlasUpgradePrimordial2	腐坏虚空石
Metadata/Items/AtlasUpgrades/AtlasUpgradePrimordial3	古灵虚空石
Metadata/Items/AtlasUpgrades/AtlasUpgradePrimordial4	起源虚空石
Metadata/Items/Azmeri/AzmeriDustPrimalist	原始鬼灵
Metadata/Items/Azmeri/AzmeriDustVoodooShaman	狂野鬼灵
Metadata/Items/Azmeri/AzmeriDustWarden	活性鬼灵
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
Metadata/Items/Belts/BeltGamble	随机腰带
Metadata/Items/Belts/BeltRoyale1	皮革腰带
Metadata/Items/Belts/BeltRoyale2	重革腰带
Metadata/Items/Belts/BeltRoyale3	饰布腰带
Metadata/Items/Chayula/CurrencyFruit	丰裕孕育赠礼
Metadata/Items/Chayula/EquipmentFruit	供养孕育赠礼
Metadata/Items/Chayula/EshGraft1	风暴的艾许之嫁接
Metadata/Items/Chayula/EshGraft2	复制的艾许之嫁接
Metadata/Items/Chayula/EshGraft3	汲取的艾许之嫁接
Metadata/Items/Chayula/EshGraft4	震击的艾许之嫁接
Metadata/Items/Chayula/EshGraftGem1	辉耀加身
Metadata/Items/Chayula/EshGraftGem2	光铸剪影
Metadata/Items/Chayula/EshGraftGem3	虚弱之握
Metadata/Items/Chayula/EshGraftGem4	血肉过载
Metadata/Items/Chayula/GraftItemFruit	成长孕育赠礼
Metadata/Items/Chayula/MiscFruit	神秘孕育赠礼
Metadata/Items/Chayula/TulGraft1	狂啸的托沃之嫁接
Metadata/Items/Chayula/TulGraft2	急冻的托沃之嫁接
Metadata/Items/Chayula/TulGraft3	召唤的托沃之嫁接
Metadata/Items/Chayula/TulGraft4	护盾的托沃之嫁接
Metadata/Items/Chayula/TulGraftGem1	白霜漫舞
Metadata/Items/Chayula/TulGraftGem2	天坠冰晶
Metadata/Items/Chayula/TulGraftGem3	崩塌盛雪
Metadata/Items/Chayula/TulGraftGem4	静谧守恒
Metadata/Items/Chayula/TutorialGraft	血肉嫁接
Metadata/Items/Chayula/UniqueItemFruit	远古孕育赠礼
Metadata/Items/Chayula/UulNetolGraft1	冲撞的乌尔尼多之嫁接
Metadata/Items/Chayula/UulNetolGraft2	刺击的乌尔尼多之嫁接
Metadata/Items/Chayula/UulNetolGraft3	穿刺的乌尔尼多之嫁接
Metadata/Items/Chayula/UulNetolGraft4	硬化的乌尔尼多之嫁接
Metadata/Items/Chayula/UulNetolGraftGem1	归于尘土
Metadata/Items/Chayula/UulNetolGraftGem2	攫取血肉
Metadata/Items/Chayula/UulNetolGraftGem3	暴烈欲望
Metadata/Items/Chayula/UulNetolGraftGem4	温柔之拥
Metadata/Items/Chayula/XophGraft1	熔火的索伏之嫁接
Metadata/Items/Chayula/XophGraft2	喷发的索伏之嫁接
Metadata/Items/Chayula/XophGraft3	唤火者的索伏之嫁接
Metadata/Items/Chayula/XophGraft4	司炉的索伏之嫁接
Metadata/Items/Chayula/XophGraftGem1	烈焰之心
Metadata/Items/Chayula/XophGraftGem2	焚世箴言
Metadata/Items/Chayula/XophGraftGem3	苍焰火柱
Metadata/Items/Chayula/XophGraftGem4	灰风呼号
Metadata/Items/Classic/MysteryLeaguestone	神秘赛季石
Metadata/Items/Currency/AncestralOmenOnChanceMakeUnique	命运预兆
Metadata/Items/Currency/AncestralOmenOnChromaticAddWhiteSockets	三色预兆
Metadata/Items/Currency/AncestralOmenOnCriticalLifeAvoidDamage	死舞预兆
Metadata/Items/Currency/AncestralOmenOnCriticalLifeGainAdrenaline	肾上腺素预兆
Metadata/Items/Currency/AncestralOmenOnCriticalLifeGainShadeForm	笑傲死亡预兆
Metadata/Items/Currency/AncestralOmenOnCriticalLifeRecoupLife	复苏预兆
Metadata/Items/Currency/AncestralOmenOnCriticalLifeRecoverFlaskCharges	恢复预兆
Metadata/Items/Currency/AncestralOmenOnDeathCreatePortal	回返预兆
Metadata/Items/Currency/AncestralOmenOnDeathGemsGainExperience	遗赠预兆
Metadata/Items/Currency/AncestralOmenOnDeathNearbyEnemiesMoreDamage	复仇预兆
Metadata/Items/Currency/AncestralOmenOnDeathPreventExpLoss	进步预兆
Metadata/Items/Currency/AncestralOmenOnFusingMakeFullLinks	连接预兆
Metadata/Items/Currency/AncestralOmenOnJewellersMakeFullSockets	珠宝商预兆
Metadata/Items/Currency/AncestralOmenOnLevelingUpGainExperienceBuff	才华预兆
Metadata/Items/Currency/AncestralOmenOnLevelingUpGainSoulEater	噬魂预兆
Metadata/Items/Currency/AncestralOmenOnLevelingUpSpawnAccelerationShrine	加速预兆
Metadata/Items/Currency/AncestralTattooArohongui1	亚欧红古月之守卫的文身
Metadata/Items/Currency/AncestralTattooArohongui2	亚欧红古斥候的文身
Metadata/Items/Currency/AncestralTattooArohongui3	亚欧红古战士的文身
Metadata/Items/Currency/AncestralTattooArohongui4	亚欧红古好战者的文身
Metadata/Items/Currency/AncestralTattooArohongui5	亚欧红古萨满的文身
Metadata/Items/Currency/AncestralTattooArohongui6	伊基阿霍的忠诚文身
Metadata/Items/Currency/AncestralTattooArohongui7	亚欧红古玛坎卡的文身
Metadata/Items/Currency/AncestralTattooHinekora1	辛格拉战士的文身
Metadata/Items/Currency/AncestralTattooHinekora2	辛格拉死亡守卫的文身
Metadata/Items/Currency/AncestralTattooHinekora3	辛格拉萨满的文身
Metadata/Items/Currency/AncestralTattooHinekora4	辛格拉说书人的文身
Metadata/Items/Currency/AncestralTattooHinekora5	辛格拉好战者的文身
Metadata/Items/Currency/AncestralTattooHinekora6	陶哈努库的忠诚文身
Metadata/Items/Currency/AncestralTattooHinekora7	辛格拉玛坎卡的文身
Metadata/Items/Currency/AncestralTattooKitava1	奇塔弗汲血者的文身
Metadata/Items/Currency/AncestralTattooKitava2	奇塔弗义军的文身
Metadata/Items/Currency/AncestralTattooKitava3	奇塔弗战士的文身
Metadata/Items/Currency/AncestralTattooKitava4	奇塔弗吞心者的文身
Metadata/Items/Currency/AncestralTattooKitava5	奇塔弗萨满的文身
Metadata/Items/Currency/AncestralTattooKitava6	尤图拉的忠诚文身
Metadata/Items/Currency/AncestralTattooKitava7	奇塔弗玛坎卡的文身
Metadata/Items/Currency/AncestralTattooNgamahu1	努葛玛呼烈焰行者的文身
Metadata/Items/Currency/AncestralTattooNgamahu2	努葛玛呼萨满的文身
Metadata/Items/Currency/AncestralTattooNgamahu3	努葛玛呼战士的文身
Metadata/Items/Currency/AncestralTattooNgamahu4	努葛玛呼好战者的文身
Metadata/Items/Currency/AncestralTattooNgamahu5	努葛玛呼木匠的文身
Metadata/Items/Currency/AncestralTattooNgamahu6	冈姆的忠诚文身
Metadata/Items/Currency/AncestralTattooNgamahu7	努葛玛呼玛坎卡的文身
Metadata/Items/Currency/AncestralTattooRamako1	雷默科斥候的文身
Metadata/Items/Currency/AncestralTattooRamako2	雷默科弓手的文身
Metadata/Items/Currency/AncestralTattooRamako3	雷默科狙击手的文身
Metadata/Items/Currency/AncestralTattooRamako4	雷默科捷足者的文身
Metadata/Items/Currency/AncestralTattooRamako5	雷默科萨满的文身
Metadata/Items/Currency/AncestralTattooRamako6	阿华纳的忠诚文身
Metadata/Items/Currency/AncestralTattooRamako7	雷默科玛坎卡的文身
Metadata/Items/Currency/AncestralTattooRongokurai1	隆戈库莱战士的文身
Metadata/Items/Currency/AncestralTattooRongokurai2	隆戈库莱野蛮人的文身
Metadata/Items/Currency/AncestralTattooRongokurai3	隆戈库莱巨人的文身
Metadata/Items/Currency/AncestralTattooRongokurai4	隆戈库莱巨龟的文身
Metadata/Items/Currency/AncestralTattooRongokurai5	隆戈库莱守卫的文身
Metadata/Items/Currency/AncestralTattooRongokurai6	卡胡图罗阿的忠诚文身
Metadata/Items/Currency/AncestralTattooRongokurai7	隆戈库莱玛坎卡的文身
Metadata/Items/Currency/AncestralTattooSpecialNotableDex1	猎人的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableDex2	野蛮人的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableDex3	狂战士的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableInt1	智者的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableInt2	风暴的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableInt3	洪水的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableStr1	督军的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableStr2	高山的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialNotableStr3	父亲的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode1	鸽子的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode2	天空的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode3	巨蜥的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode4	掠夺者的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode5	巨龟的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode6	橡树的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode7	哈图纳格斯的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialSmallNode8	狼群的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialUnique1	先祖的血脉文身
Metadata/Items/Currency/AncestralTattooSpecialUnique2	玛坎卡的尊贵文身
Metadata/Items/Currency/AncestralTattooSpecialUnique3	身躯的旅途文身
Metadata/Items/Currency/AncestralTattooSpecialUnique4	意志的旅途文身
Metadata/Items/Currency/AncestralTattooSpecialUnique5	灵魂的旅途文身
Metadata/Items/Currency/AncestralTattooSpecialUnique6	玛鲁伊的旅途文身
Metadata/Items/Currency/AncestralTattooSpecialUnique7Duelist	决斗者的禁忌文身
Metadata/Items/Currency/AncestralTattooSpecialUnique7Marauder	野蛮人的禁忌文身
Metadata/Items/Currency/AncestralTattooSpecialUnique7Ranger	游侠的禁忌文身
Metadata/Items/Currency/AncestralTattooSpecialUnique7Scion	贵族的禁忌文身
Metadata/Items/Currency/AncestralTattooSpecialUnique7Shadow	暗影的禁忌文身
Metadata/Items/Currency/AncestralTattooSpecialUnique7Templar	圣堂武僧的禁忌文身
Metadata/Items/Currency/AncestralTattooSpecialUnique7Witch	女巫的禁忌文身
Metadata/Items/Currency/AncestralTattooTasalio1	塔萨里奥剑舞者的文身
Metadata/Items/Currency/AncestralTattooTasalio2	塔萨里奥潮汐变换者的文身
Metadata/Items/Currency/AncestralTattooTasalio3	塔萨里奥萨满的文身
Metadata/Items/Currency/AncestralTattooTasalio4	塔萨里奥战士的文身
Metadata/Items/Currency/AncestralTattooTasalio5	塔萨里奥斥候的文身
Metadata/Items/Currency/AncestralTattooTasalio6	拉其塔的忠诚文身
Metadata/Items/Currency/AncestralTattooTasalio7	塔萨里奥玛坎卡的文身
Metadata/Items/Currency/AncestralTattooTawhoa1	塔赫亚自然术士的文身
Metadata/Items/Currency/AncestralTattooTawhoa2	塔赫亚斥候的文身
Metadata/Items/Currency/AncestralTattooTawhoa3	塔赫亚战士的文身
Metadata/Items/Currency/AncestralTattooTawhoa4	塔赫亚草药师的文身
Metadata/Items/Currency/AncestralTattooTawhoa5	塔赫亚萨满的文身
Metadata/Items/Currency/AncestralTattooTawhoa6	玛塔的忠诚文身
Metadata/Items/Currency/AncestralTattooTawhoa7	塔赫亚玛坎卡的文身
Metadata/Items/Currency/AncestralTattooTukohama1	图克哈玛萨满的文身
Metadata/Items/Currency/AncestralTattooTukohama2	图克哈玛战士的文身
Metadata/Items/Currency/AncestralTattooTukohama3	图克哈玛斗士的文身
Metadata/Items/Currency/AncestralTattooTukohama4	图克哈玛好战者的文身
Metadata/Items/Currency/AncestralTattooTukohama5	图克哈玛战争司号的文身
Metadata/Items/Currency/AncestralTattooTukohama6	阿寇亚的忠诚文身
Metadata/Items/Currency/AncestralTattooTukohama7	图克哈玛玛坎卡的文身
Metadata/Items/Currency/AncestralTattooValako1	瓦拉克驭雷者的文身
Metadata/Items/Currency/AncestralTattooValako2	瓦拉克斥候的文身
Metadata/Items/Currency/AncestralTattooValako3	瓦拉克战士的文身
Metadata/Items/Currency/AncestralTattooValako4	瓦拉克盾卫的文身
Metadata/Items/Currency/AncestralTattooValako5	瓦拉克萨满的文身
Metadata/Items/Currency/AncestralTattooValako6	基洛瓦的忠诚文身
Metadata/Items/Currency/AncestralTattooValako7	瓦拉克玛坎卡的文身
Metadata/Items/Currency/AstrolabeAbyss	暗光星盘
Metadata/Items/Currency/AstrolabeBlight	真菌星盘
Metadata/Items/Currency/AstrolabeBreach	贪婪星盘
Metadata/Items/Currency/AstrolabeDelirium	欺诈星盘
Metadata/Items/Currency/AstrolabeExpedition	符文星盘
Metadata/Items/Currency/AstrolabeGeneric	圣堂星盘
Metadata/Items/Currency/AstrolabeHarvest	果实星盘
Metadata/Items/Currency/AstrolabeLegion	永恒星盘
Metadata/Items/Currency/AstrolabeRitual	无名星盘
Metadata/Items/Currency/AstrolabeSettlers	勘探星盘
Metadata/Items/Currency/AstrolabeUltimatum	混沌星盘
Metadata/Items/Currency/BenevolenceMemoryThread	敬仰之回忆
Metadata/Items/Currency/Bestiary/BestiaryNet1	普通的粗绳猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet10	奇术猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet11	召唤师猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet2	精炼的粗绳猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet3	强力的粗绳猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet4	普通的锻铁猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet5	精炼的锻铁猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet6	强力的锻铁猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet7	普通的炼钢猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet8	精炼的炼钢猎魔夹
Metadata/Items/Currency/Bestiary/BestiaryNet9	强力的炼钢猎魔夹
Metadata/Items/Currency/CrucibleGeode	火岩矿簇
Metadata/Items/Currency/CrucibleGeodeUber	水晶矿簇
Metadata/Items/Currency/CurrencyAddAtlasMod	简易六分仪
Metadata/Items/Currency/CurrencyAddAtlasModHigh	觉醒六分仪
Metadata/Items/Currency/CurrencyAddAtlasModMaven	尊崇六分仪
Metadata/Items/Currency/CurrencyAddAtlasModMid	原始六分仪
Metadata/Items/Currency/CurrencyAddCrucibleExperience	熔岩矿材
Metadata/Items/Currency/CurrencyAddGemExperience	费斯特的透镜
Metadata/Items/Currency/CurrencyAddModToMagic	增幅石
Metadata/Items/Currency/CurrencyAddModToRare	崇高石
Metadata/Items/Currency/CurrencyAddModToRareElder	裂界者的崇高石
Metadata/Items/Currency/CurrencyAddModToRareShaper	塑界者的崇高石
Metadata/Items/Currency/CurrencyAddModToRareShard	崇高石碎片
Metadata/Items/Currency/CurrencyAddZanaInfluence	铭记石
Metadata/Items/Currency/CurrencyAfflictionOrbAbyss	深渊的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbArmour	铸甲师的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbBlight	枯萎的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbBreach	朦胧的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbCurrency	良好的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbDivinationCards	预言师的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbEssences	低语的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbFossils	石化的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbFragments	破碎的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbGems	奇术师的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbGeneric	雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbHarbinger	良好的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbHardMode	雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbIncubators	永恒的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbLabyrinth	帝国的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbMaps	制图师的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbMetamorphosis	艰巨的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbPerandus	卡古兰雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbProphecies	良好的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbScarabs	飞掠的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbTalismans	原始的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbTrinkets	珠宝匠的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbUniques	单独的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionOrbWeapons	铁匠的雾魇宝珠
Metadata/Items/Currency/CurrencyAfflictionRerollClusterEnchant	折射之雾
Metadata/Items/Currency/CurrencyAfflictionShard	梦魇拟像裂片
Metadata/Items/Currency/CurrencyAlbinoCrabClaw	白化的蟹爪
Metadata/Items/Currency/CurrencyAncestralSilverCoin	银币
Metadata/Items/Currency/CurrencyArmourQuality	护甲片
Metadata/Items/Currency/CurrencyAtlasPassiveRefund	粉碎石
Metadata/Items/Currency/CurrencyBreachUpgradeUniqueChaos	夏乌拉的祝福
Metadata/Items/Currency/CurrencyBreachUpgradeUniqueCold	托沃的祝福
Metadata/Items/Currency/CurrencyBreachUpgradeUniqueFire	索伏的祝福
Metadata/Items/Currency/CurrencyBreachUpgradeUniqueGeneral	薛斯的血肉
Metadata/Items/Currency/CurrencyBreachUpgradeUniqueLightning	艾许的祝福
Metadata/Items/Currency/CurrencyBreachUpgradeUniquePhysical	乌尔尼多的祝福
Metadata/Items/Currency/CurrencyConflictOrb	冲突石
Metadata/Items/Currency/CurrencyConvertToNormal	重铸石
Metadata/Items/Currency/CurrencyCorrupt	瓦尔宝珠
Metadata/Items/Currency/CurrencyCorruptMonolith	遗忘的腐化器皿
Metadata/Items/Currency/CurrencyDeepwater	亡者硫磺
Metadata/Items/Currency/CurrencyDelveCraftingAbyss	镂空化石
Metadata/Items/Currency/CurrencyDelveCraftingAttackMods	狼牙化石
Metadata/Items/Currency/CurrencyDelveCraftingBleedPoison	腐蚀化石
Metadata/Items/Currency/CurrencyDelveCraftingCasterMods	以太化石
Metadata/Items/Currency/CurrencyDelveCraftingChaos	畸变化石
Metadata/Items/Currency/CurrencyDelveCraftingCold	冰冽化石
Metadata/Items/Currency/CurrencyDelveCraftingCorruptEssence	雕刻化石
Metadata/Items/Currency/CurrencyDelveCraftingDefences	致密化石
Metadata/Items/Currency/CurrencyDelveCraftingElemental	五彩化石
Metadata/Items/Currency/CurrencyDelveCraftingEnchant	机巧化石
Metadata/Items/Currency/CurrencyDelveCraftingFire	炽炎化石
Metadata/Items/Currency/CurrencyDelveCraftingGemLevel	棱面化石
Metadata/Items/Currency/CurrencyDelveCraftingLife	原始化石
Metadata/Items/Currency/CurrencyDelveCraftingLightning	金属化石
Metadata/Items/Currency/CurrencyDelveCraftingLuckyModRolls	圣洁化石
Metadata/Items/Currency/CurrencyDelveCraftingMana	透光化石
Metadata/Items/Currency/CurrencyDelveCraftingMinionsAuras	绑缚化石
Metadata/Items/Currency/CurrencyDelveCraftingMirror	分裂化石
Metadata/Items/Currency/CurrencyDelveCraftingPhysical	锯齿化石
Metadata/Items/Currency/CurrencyDelveCraftingQuality	丰裕化石
Metadata/Items/Currency/CurrencyDelveCraftingRandom	纠缠化石
Metadata/Items/Currency/CurrencyDelveCraftingSellPrice	镶金化石
Metadata/Items/Currency/CurrencyDelveCraftingSockets	根基化石
Metadata/Items/Currency/CurrencyDelveCraftingSpeed	震颤化石
Metadata/Items/Currency/CurrencyDelveCraftingVaal	溅血化石
Metadata/Items/Currency/CurrencyDuplicate	卡兰德的魔镜
Metadata/Items/Currency/CurrencyDuplicateShard	卡兰德的魔镜碎片
Metadata/Items/Currency/CurrencyDuplicateShattered	破碎的卡兰德魔镜
Metadata/Items/Currency/CurrencyEldritchAddModToRare	古灵崇高石
Metadata/Items/Currency/CurrencyEldritchEmber1	次级古灵余烬
Metadata/Items/Currency/CurrencyEldritchEmber2	高级古灵余烬
Metadata/Items/Currency/CurrencyEldritchEmber3	上级古灵余烬
Metadata/Items/Currency/CurrencyEldritchEmber4	卓越古灵余烬
Metadata/Items/Currency/CurrencyEldritchIchor1	次级古灵溶液
Metadata/Items/Currency/CurrencyEldritchIchor2	高级古灵溶液
Metadata/Items/Currency/CurrencyEldritchIchor3	上级古灵溶液
Metadata/Items/Currency/CurrencyEldritchIchor4	卓越古灵溶液
Metadata/Items/Currency/CurrencyEldritchRemoveMod	古灵剥离石
Metadata/Items/Currency/CurrencyEldritchRerollRare	古灵混沌石
Metadata/Items/Currency/CurrencyEnkindlingOrb	启明石
Metadata/Items/Currency/CurrencyEssenceAnger1	愤怒之呢喃精华
Metadata/Items/Currency/CurrencyEssenceAnger2	愤怒之啼泣精华
Metadata/Items/Currency/CurrencyEssenceAnger3	愤怒之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceAnger4	愤怒之咆哮精华
Metadata/Items/Currency/CurrencyEssenceAnger5	愤怒之尖啸精华
Metadata/Items/Currency/CurrencyEssenceAnger6	愤怒之破空精华
Metadata/Items/Currency/CurrencyEssenceAnguish1	煎熬之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceAnguish2	煎熬之咆哮精华
Metadata/Items/Currency/CurrencyEssenceAnguish3	煎熬之尖啸精华
Metadata/Items/Currency/CurrencyEssenceAnguish4	煎熬之破空精华
Metadata/Items/Currency/CurrencyEssenceContempt1	轻视之低语精华
Metadata/Items/Currency/CurrencyEssenceContempt2	轻视之呢喃精华
Metadata/Items/Currency/CurrencyEssenceContempt3	轻视之啼泣精华
Metadata/Items/Currency/CurrencyEssenceContempt4	轻视之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceContempt5	轻视之咆哮精华
Metadata/Items/Currency/CurrencyEssenceContempt6	轻视之尖啸精华
Metadata/Items/Currency/CurrencyEssenceContempt7	轻视之破空精华
Metadata/Items/Currency/CurrencyEssenceDelirium1	谵妄精华
Metadata/Items/Currency/CurrencyEssenceDoubt1	疑惑之啼泣精华
Metadata/Items/Currency/CurrencyEssenceDoubt2	疑惑之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceDoubt3	疑惑之咆哮精华
Metadata/Items/Currency/CurrencyEssenceDoubt4	疑惑之尖啸精华
Metadata/Items/Currency/CurrencyEssenceDoubt5	疑惑之破空精华
Metadata/Items/Currency/CurrencyEssenceDread1	忌惮之咆哮精华
Metadata/Items/Currency/CurrencyEssenceDread2	忌惮之尖啸精华
Metadata/Items/Currency/CurrencyEssenceDread3	忌惮之破空精华
Metadata/Items/Currency/CurrencyEssenceEnvy1	忌妒之咆哮精华
Metadata/Items/Currency/CurrencyEssenceEnvy2	忌妒之尖啸精华
Metadata/Items/Currency/CurrencyEssenceEnvy3	忌妒之破空精华
Metadata/Items/Currency/CurrencyEssenceFaridun1	哀恸精华
Metadata/Items/Currency/CurrencyEssenceFear1	恐惧之呢喃精华
Metadata/Items/Currency/CurrencyEssenceFear2	恐惧之啼泣精华
Metadata/Items/Currency/CurrencyEssenceFear3	恐惧之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceFear4	恐惧之咆哮精华
Metadata/Items/Currency/CurrencyEssenceFear5	恐惧之尖啸精华
Metadata/Items/Currency/CurrencyEssenceFear6	恐惧之破空精华
Metadata/Items/Currency/CurrencyEssenceGreed1	贪婪之低语精华
Metadata/Items/Currency/CurrencyEssenceGreed2	贪婪之呢喃精华
Metadata/Items/Currency/CurrencyEssenceGreed3	贪婪之啼泣精华
Metadata/Items/Currency/CurrencyEssenceGreed4	贪婪之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceGreed5	贪婪之咆哮精华
Metadata/Items/Currency/CurrencyEssenceGreed6	贪婪之尖啸精华
Metadata/Items/Currency/CurrencyEssenceGreed7	贪婪之破空精华
Metadata/Items/Currency/CurrencyEssenceHatred1	憎恨之低语精华
Metadata/Items/Currency/CurrencyEssenceHatred2	憎恨之呢喃精华
Metadata/Items/Currency/CurrencyEssenceHatred3	憎恨之啼泣精华
Metadata/Items/Currency/CurrencyEssenceHatred4	憎恨之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceHatred5	憎恨之咆哮精华
Metadata/Items/Currency/CurrencyEssenceHatred6	憎恨之尖啸精华
Metadata/Items/Currency/CurrencyEssenceHatred7	憎恨之破空精华
Metadata/Items/Currency/CurrencyEssenceHorror1	极恐精华
Metadata/Items/Currency/CurrencyEssenceHysteria1	浮夸精华
Metadata/Items/Currency/CurrencyEssenceInsanity1	错乱精华
Metadata/Items/Currency/CurrencyEssenceLoathing1	厌恶之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceLoathing2	厌恶之咆哮精华
Metadata/Items/Currency/CurrencyEssenceLoathing3	厌恶之尖啸精华
Metadata/Items/Currency/CurrencyEssenceLoathing4	厌恶之破空精华
Metadata/Items/Currency/CurrencyEssenceMisery1	凄惨之咆哮精华
Metadata/Items/Currency/CurrencyEssenceMisery2	凄惨之尖啸精华
Metadata/Items/Currency/CurrencyEssenceMisery3	凄惨之破空精华
Metadata/Items/Currency/CurrencyEssenceRage1	肆虐之啼泣精华
Metadata/Items/Currency/CurrencyEssenceRage2	肆虐之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceRage3	肆虐之咆哮精华
Metadata/Items/Currency/CurrencyEssenceRage4	肆虐之尖啸精华
Metadata/Items/Currency/CurrencyEssenceRage5	肆虐之破空精华
Metadata/Items/Currency/CurrencyEssenceScorn1	傲视之咆哮精华
Metadata/Items/Currency/CurrencyEssenceScorn2	傲视之尖啸精华
Metadata/Items/Currency/CurrencyEssenceScorn3	傲视之破空精华
Metadata/Items/Currency/CurrencyEssenceSorrow1	哀惜之呢喃精华
Metadata/Items/Currency/CurrencyEssenceSorrow2	哀惜之啼泣精华
Metadata/Items/Currency/CurrencyEssenceSorrow3	哀惜之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceSorrow4	哀惜之咆哮精华
Metadata/Items/Currency/CurrencyEssenceSorrow5	哀惜之尖啸精华
Metadata/Items/Currency/CurrencyEssenceSorrow6	哀惜之破空精华
Metadata/Items/Currency/CurrencyEssenceSpite1	刻毒之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceSpite2	刻毒之咆哮精华
Metadata/Items/Currency/CurrencyEssenceSpite3	刻毒之尖啸精华
Metadata/Items/Currency/CurrencyEssenceSpite4	刻毒之破空精华
Metadata/Items/Currency/CurrencyEssenceSuffering1	苦难之啼泣精华
Metadata/Items/Currency/CurrencyEssenceSuffering2	苦难之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceSuffering3	苦难之咆哮精华
Metadata/Items/Currency/CurrencyEssenceSuffering4	苦难之尖啸精华
Metadata/Items/Currency/CurrencyEssenceSuffering5	苦难之破空精华
Metadata/Items/Currency/CurrencyEssenceTorment1	折磨之呢喃精华
Metadata/Items/Currency/CurrencyEssenceTorment2	折磨之啼泣精华
Metadata/Items/Currency/CurrencyEssenceTorment3	折磨之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceTorment4	折磨之咆哮精华
Metadata/Items/Currency/CurrencyEssenceTorment5	折磨之尖啸精华
Metadata/Items/Currency/CurrencyEssenceTorment6	折磨之破空精华
Metadata/Items/Currency/CurrencyEssenceWoe1	悲痛之低语精华
Metadata/Items/Currency/CurrencyEssenceWoe2	悲痛之呢喃精华
Metadata/Items/Currency/CurrencyEssenceWoe3	悲痛之啼泣精华
Metadata/Items/Currency/CurrencyEssenceWoe4	悲痛之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceWoe5	悲痛之咆哮精华
Metadata/Items/Currency/CurrencyEssenceWoe6	悲痛之尖啸精华
Metadata/Items/Currency/CurrencyEssenceWoe7	悲痛之破空精华
Metadata/Items/Currency/CurrencyEssenceWrath1	雷霆之啼泣精华
Metadata/Items/Currency/CurrencyEssenceWrath2	雷霆之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceWrath3	雷霆之咆哮精华
Metadata/Items/Currency/CurrencyEssenceWrath4	雷霆之尖啸精华
Metadata/Items/Currency/CurrencyEssenceWrath5	雷霆之破空精华
Metadata/Items/Currency/CurrencyEssenceZeal1	热情之哀嚎精华
Metadata/Items/Currency/CurrencyEssenceZeal2	热情之咆哮精华
Metadata/Items/Currency/CurrencyEssenceZeal3	热情之尖啸精华
Metadata/Items/Currency/CurrencyEssenceZeal4	热情之破空精华
Metadata/Items/Currency/CurrencyExtractOil	圣油萃取器
Metadata/Items/Currency/CurrencyFlaskQuality	玻璃弹珠
Metadata/Items/Currency/CurrencyFractureRare	破溃宝珠
Metadata/Items/Currency/CurrencyFractureRareShard	破溃碎片
Metadata/Items/Currency/CurrencyGemQuality	宝石匠的棱镜
Metadata/Items/Currency/CurrencyGraftAddModToMagic	增幅植入体
Metadata/Items/Currency/CurrencyGraftAddModToRare	崇高植入体
Metadata/Items/Currency/CurrencyGraftCorrupt	不稳定植入体
Metadata/Items/Currency/CurrencyGraftUpgradeMagicToRare	富豪植入体
Metadata/Items/Currency/CurrencyHarbingerBlessingBelt	时光卷轴
Metadata/Items/Currency/CurrencyHarbingerBlessingHelmet	解除卷轴
Metadata/Items/Currency/CurrencyHarbingerBlessingQuiver	破碎卷轴
Metadata/Items/Currency/CurrencyHarbingerBlessingShield	光棱卷轴
Metadata/Items/Currency/CurrencyHarbingerBlessingStaff	焚血卷轴
Metadata/Items/Currency/CurrencyHarbingerBlessingSword	电击卷轴
Metadata/Items/Currency/CurrencyHeistArmourEnchant	裁剪石
Metadata/Items/Currency/CurrencyHeistWeaponEnchant	回火石
Metadata/Items/Currency/CurrencyHellscapeAddModToRare	污秽崇高石
Metadata/Items/Currency/CurrencyHellscapeArmourQuality	污秽护甲片
Metadata/Items/Currency/CurrencyHellscapeModValues	无常瓦尔宝珠
Metadata/Items/Currency/CurrencyHellscapeRerollRare	污秽混沌石
Metadata/Items/Currency/CurrencyHellscapeRerollSocketColours	污秽幻色石
Metadata/Items/Currency/CurrencyHellscapeRerollSocketLinks	污秽链结石
Metadata/Items/Currency/CurrencyHellscapeRerollSocketNumbers	污秽工匠石
Metadata/Items/Currency/CurrencyHellscapeUpgradeModTier	污染神泪
Metadata/Items/Currency/CurrencyHellscapeUpgradeToUnique	污秽神秘石
Metadata/Items/Currency/CurrencyHellscapeWeaponQuality	污秽磨刀石
Metadata/Items/Currency/CurrencyHinekorasLock	辛格拉的发辫
Metadata/Items/Currency/CurrencyIdentification	知识卷轴
Metadata/Items/Currency/CurrencyIdentificationShard	卷轴碎片
Metadata/Items/Currency/CurrencyImprint	印记
Metadata/Items/Currency/CurrencyImprintOrb	永恒宝珠
Metadata/Items/Currency/CurrencyIncubationAbyss	深渊孕育石
Metadata/Items/Currency/CurrencyIncubationAbyssStackable	深渊孕育石
Metadata/Items/Currency/CurrencyIncubationArmour6Linked	占地者的孕育石
Metadata/Items/Currency/CurrencyIncubationArmour6LinkedStackable	占地者的孕育石
Metadata/Items/Currency/CurrencyIncubationArmourShaperElder	众星铸甲匠的孕育石
Metadata/Items/Currency/CurrencyIncubationArmourShaperElderStackable	众星铸甲匠的孕育石
Metadata/Items/Currency/CurrencyIncubationBestiary	野性的孕育石
Metadata/Items/Currency/CurrencyIncubationBestiaryStackable	野性的孕育石
Metadata/Items/Currency/CurrencyIncubationBlight	枯化的孕育石
Metadata/Items/Currency/CurrencyIncubationBlightStackable	枯化的孕育石
Metadata/Items/Currency/CurrencyIncubationBreach	朦胧孕育石
Metadata/Items/Currency/CurrencyIncubationBreachStackable	朦胧孕育石
Metadata/Items/Currency/CurrencyIncubationCurrency	上等孕育石
Metadata/Items/Currency/CurrencyIncubationCurrencyMid	豪华孕育石
Metadata/Items/Currency/CurrencyIncubationCurrencyMidStackable	豪华孕育石
Metadata/Items/Currency/CurrencyIncubationCurrencyStackable	上等孕育石
Metadata/Items/Currency/CurrencyIncubationDelirium	狂躁的孕育石
Metadata/Items/Currency/CurrencyIncubationDeliriumStackable	狂躁的孕育石
Metadata/Items/Currency/CurrencyIncubationDivination	预言者孕育石
Metadata/Items/Currency/CurrencyIncubationDivinationStackable	预言者孕育石
Metadata/Items/Currency/CurrencyIncubationEssence	低语的孕育石
Metadata/Items/Currency/CurrencyIncubationEssenceHigh	灌注孕育石
Metadata/Items/Currency/CurrencyIncubationEssenceHighStackable	灌注的孕育石
Metadata/Items/Currency/CurrencyIncubationEssenceStackable	低语的孕育石
Metadata/Items/Currency/CurrencyIncubationFaridunHighStackable	神圣孕育石
Metadata/Items/Currency/CurrencyIncubationFaridunLowStackable	荣光孕育石
Metadata/Items/Currency/CurrencyIncubationFaridunMapStackable	幻境孕育石
Metadata/Items/Currency/CurrencyIncubationFossils	化石孕育石
Metadata/Items/Currency/CurrencyIncubationFossilsStackable	化石孕育石
Metadata/Items/Currency/CurrencyIncubationFragments	破碎的孕育石
Metadata/Items/Currency/CurrencyIncubationFragmentsStackable	破碎的孕育石
Metadata/Items/Currency/CurrencyIncubationGem	奇术师的孕育石
Metadata/Items/Currency/CurrencyIncubationGemLow	宝石匠的孕育石
Metadata/Items/Currency/CurrencyIncubationGemLowStackable	宝石匠的孕育石
Metadata/Items/Currency/CurrencyIncubationGemStackable	奇术师的孕育石
Metadata/Items/Currency/CurrencyIncubationGeneric	神秘孕育石
Metadata/Items/Currency/CurrencyIncubationGenericStackable	神秘孕育石
Metadata/Items/Currency/CurrencyIncubationHarbingerShard	预兆孕育石
Metadata/Items/Currency/CurrencyIncubationHarbingerShardStackable	预兆孕育石
Metadata/Items/Currency/CurrencyIncubationLabyrinthHelm	附魔孕育石
Metadata/Items/Currency/CurrencyIncubationLabyrinthHelmStackable	附魔孕育石
Metadata/Items/Currency/CurrencyIncubationMapElder	可怕的孕育石
Metadata/Items/Currency/CurrencyIncubationMapElderStackable	可怕的孕育石
Metadata/Items/Currency/CurrencyIncubationMaps	制图师的孕育石
Metadata/Items/Currency/CurrencyIncubationMapsStackable	制图师的孕育石
Metadata/Items/Currency/CurrencyIncubationMetamorph	艰巨的孕育石
Metadata/Items/Currency/CurrencyIncubationMetamorphStackable	艰巨的孕育石
Metadata/Items/Currency/CurrencyIncubationPerandus	卡古兰孕育石
Metadata/Items/Currency/CurrencyIncubationPerandusStackable	卡古兰孕育石
Metadata/Items/Currency/CurrencyIncubationScarabs	迷踪孕育石
Metadata/Items/Currency/CurrencyIncubationScarabsStackable	迷踪孕育石
Metadata/Items/Currency/CurrencyIncubationTalismans	原始孕育石
Metadata/Items/Currency/CurrencyIncubationTalismansStackable	原始孕育石
Metadata/Items/Currency/CurrencyIncubationTrinketShaperElder	众星珠宝匠的孕育石
Metadata/Items/Currency/CurrencyIncubationTrinketShaperElderStackable	众星珠宝匠的孕育石
Metadata/Items/Currency/CurrencyIncubationUniqueLeague	失落的孕育石
Metadata/Items/Currency/CurrencyIncubationUniqueLeagueStackable	失落的孕育石
Metadata/Items/Currency/CurrencyIncubationUniqueMaps	异界行者孕育石
Metadata/Items/Currency/CurrencyIncubationUniqueMapsStackable	异界行者孕育石
Metadata/Items/Currency/CurrencyIncubationUniques	单一的的孕育石
Metadata/Items/Currency/CurrencyIncubationUniquesStackable	单一的的孕育石
Metadata/Items/Currency/CurrencyIncubationWeaponShaperElder	众星铁匠的孕育石
Metadata/Items/Currency/CurrencyIncubationWeaponShaperElderStackable	众星铁匠的孕育石
Metadata/Items/Currency/CurrencyIncursionCorrupt1	腐化
Metadata/Items/Currency/CurrencyIncursionCorrupt2	腐化
Metadata/Items/Currency/CurrencyIncursionCorruptGem	腐化
Metadata/Items/Currency/CurrencyIncursionVialBossAmulet	献祭魔瓶
Metadata/Items/Currency/CurrencyIncursionVialBossFlask	鬼魂魔瓶
Metadata/Items/Currency/CurrencyIncursionVialBossJewel	超越魔瓶
Metadata/Items/Currency/CurrencyIncursionVialFire	命运魔瓶
Metadata/Items/Currency/CurrencyIncursionVialHealing	召唤魔瓶
Metadata/Items/Currency/CurrencyIncursionVialLightning	仪祭魔瓶
Metadata/Items/Currency/CurrencyIncursionVialMinion	结论魔瓶
Metadata/Items/Currency/CurrencyIncursionVialPoison	觉醒魔瓶
Metadata/Items/Currency/CurrencyIncursionVialTrap	统御魔瓶
Metadata/Items/Currency/CurrencyInstillingOrb	灌顶石
Metadata/Items/Currency/CurrencyItemiseCapturedMonster	封魔之玉
Metadata/Items/Currency/CurrencyItemiseNecropolisCorpse	空棺材
Metadata/Items/Currency/CurrencyItemiseSextantModifier	测绘罗盘
Metadata/Items/Currency/CurrencyItemisedCapturedMonster	拓印的封魔之玉
Metadata/Items/Currency/CurrencyItemisedNecropolisCorpse	满载之棺
Metadata/Items/Currency/CurrencyItemisedProphecy	预言
Metadata/Items/Currency/CurrencyItemisedSextantModifier	充能罗盘
Metadata/Items/Currency/CurrencyJewelleryQualityAttack	研磨催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityAttribute	内在催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityCaster	灌注催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityCritical	不稳定的催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityDefense	回火催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityElemental	猛烈催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityPhysicalChaos	有害催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityPrefix	左旋催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityResistance	棱光催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityResource	丰沃催化剂
Metadata/Items/Currency/CurrencyJewelleryQualitySpeed	加速催化剂
Metadata/Items/Currency/CurrencyJewelleryQualitySuffix	右旋催化剂
Metadata/Items/Currency/CurrencyJewelleryQualityVaal	污秽催化剂
Metadata/Items/Currency/CurrencyLabyrinthEnchant	符咒
Metadata/Items/Currency/CurrencyLabyrinthEnchantCorrupt	污秽祝福
Metadata/Items/Currency/CurrencyLegionEternalEmpireShard	永恒帝国裂片
Metadata/Items/Currency/CurrencyLegionKaruiShard	永恒卡鲁裂片
Metadata/Items/Currency/CurrencyLegionMarakethShard	永恒马拉克斯裂片
Metadata/Items/Currency/CurrencyLegionTemplarShard	永恒圣堂裂片
Metadata/Items/Currency/CurrencyLegionVaalShard	永恒瓦尔裂片
Metadata/Items/Currency/CurrencyMapQuality	制图钉
Metadata/Items/Currency/CurrencyMapQualityCurrency	贪婪之贤主钉
Metadata/Items/Currency/CurrencyMapQualityDivinationCards	神恩之贤主钉
Metadata/Items/Currency/CurrencyMapQualityPackSize	激增之贤主钉
Metadata/Items/Currency/CurrencyMapQualityRarity	征用之贤主钉
Metadata/Items/Currency/CurrencyMapQualityScarabs	圣甲虫之贤主钉
Metadata/Items/Currency/CurrencyModValues	神圣石
Metadata/Items/Currency/CurrencyMoreCorrupt	巨灵触碰的瓦尔宝珠
Metadata/Items/Currency/CurrencyMoreZanaInfluencedItems	意念石
Metadata/Items/Currency/CurrencyMutatedAddModToMagic	秽生增幅石
Metadata/Items/Currency/CurrencyMutatedAddModToRare	秽生崇高石
Metadata/Items/Currency/CurrencyMutatedUpgradeMagicToRare	秽生富豪石
Metadata/Items/Currency/CurrencyPassiveRefund	后悔石
Metadata/Items/Currency/CurrencyPerandusCoin	普兰德斯金币
Metadata/Items/Currency/CurrencyPortal	传送卷轴
Metadata/Items/Currency/CurrencyRefreshBarter	异域铸币
Metadata/Items/Currency/CurrencyRefreshDealer	废金属
Metadata/Items/Currency/CurrencyRefreshGambler	骨牌
Metadata/Items/Currency/CurrencyRefreshSaga	葬礼徽章
Metadata/Items/Currency/CurrencyRemoveMod	剥离石
Metadata/Items/Currency/CurrencyRemoveModShard	剥离石碎片
Metadata/Items/Currency/CurrencyRemoveZanaInfluence	解析石
Metadata/Items/Currency/CurrencyRerollDefences	崇神石
Metadata/Items/Currency/CurrencyRerollGem	宝石匠的透镜
Metadata/Items/Currency/CurrencyRerollImplicit	祝福石
Metadata/Items/Currency/CurrencyRerollMagic	改造石
Metadata/Items/Currency/CurrencyRerollMagicShard	改造石碎片
Metadata/Items/Currency/CurrencyRerollMapType	平行石
Metadata/Items/Currency/CurrencyRerollMapTypeShard	平行石碎片
Metadata/Items/Currency/CurrencyRerollRare	混沌石
Metadata/Items/Currency/CurrencyRerollRareShard	混沌石碎片
Metadata/Items/Currency/CurrencyRerollRareVeiled	加密崇高石
Metadata/Items/Currency/CurrencyRerollRareVeiledChaos	加密混沌石
Metadata/Items/Currency/CurrencyRerollSkillQualityType	主要矫正透镜
Metadata/Items/Currency/CurrencyRerollSocketColours	幻色石
Metadata/Items/Currency/CurrencyRerollSocketLinks	链结石
Metadata/Items/Currency/CurrencyRerollSocketNumbers	工匠石
Metadata/Items/Currency/CurrencyRerollSupportQualityType	次要矫正透镜
Metadata/Items/Currency/CurrencyRerollUnique	远古石
Metadata/Items/Currency/CurrencyRerollUniqueShard	远古石碎片
Metadata/Items/Currency/CurrencyRespecShapersOrb	裂界之玉
Metadata/Items/Currency/CurrencyRhoaFeather	白化的羽毛
Metadata/Items/Currency/CurrencyRitualSplinter	驱灵裂片
Metadata/Items/Currency/CurrencyRitualStone	驱灵法器
Metadata/Items/Currency/CurrencyScryingOrb	占卜球
Metadata/Items/Currency/CurrencySealMapHigh	大师封界印
Metadata/Items/Currency/CurrencySealMapLow	初级封界印
Metadata/Items/Currency/CurrencySealMapMid	中级封界印
Metadata/Items/Currency/CurrencySilverCoin	银币
Metadata/Items/Currency/CurrencySkillGemToken	待雕琢的宝石
Metadata/Items/Currency/CurrencyStackedScarab	加密圣甲虫
Metadata/Items/Currency/CurrencyStrongboxQuality	制箱岩
Metadata/Items/Currency/CurrencyStrongboxQualityInfused	灌注的制箱岩
Metadata/Items/Currency/CurrencyStrongboxQualityShard	制箱岩碎片
Metadata/Items/Currency/CurrencyUpgradeInfluenceMod	统御宝珠
Metadata/Items/Currency/CurrencyUpgradeMagicToRare	富豪石
Metadata/Items/Currency/CurrencyUpgradeMagicToRareShard	富豪石碎片
Metadata/Items/Currency/CurrencyUpgradeMapTier	先驱石
Metadata/Items/Currency/CurrencyUpgradeMapTierShard	先驱石碎片
Metadata/Items/Currency/CurrencyUpgradeRandomly	机会石
Metadata/Items/Currency/CurrencyUpgradeToMagic	蜕变石
Metadata/Items/Currency/CurrencyUpgradeToMagicShard	蜕变石碎片
Metadata/Items/Currency/CurrencyUpgradeToRare	点金石
Metadata/Items/Currency/CurrencyUpgradeToRareAndSetSockets	高阶点金石
Metadata/Items/Currency/CurrencyUpgradeToRareAndSetSocketsShard	高阶点金石碎片
Metadata/Items/Currency/CurrencyUpgradeToRareShard	点金石碎片
Metadata/Items/Currency/CurrencyValdoPuzzleBox	瓦尔多的谜之匣
Metadata/Items/Currency/CurrencyWeaponQuality	磨刀石
Metadata/Items/Currency/CurrencyWishConvertUnique	回复硬币
Metadata/Items/Currency/CurrencyWishConvertUniqueCorrupt	亵渎硬币
Metadata/Items/Currency/CurrencyWishSupportGemBlue	知识硬币
Metadata/Items/Currency/CurrencyWishSupportGemGreen	技能硬币
Metadata/Items/Currency/CurrencyWishSupportGemRed	力量硬币
Metadata/Items/Currency/FearMemoryThread	创伤之回忆
Metadata/Items/Currency/GoldCoin	金币
Metadata/Items/Currency/HarvestSeedBlue	原始蓝晶命能
Metadata/Items/Currency/HarvestSeedBoss	神圣白晶命能
Metadata/Items/Currency/HarvestSeedFaridun	憎恨结晶
Metadata/Items/Currency/HarvestSeedGreen	活性黄晶命能
Metadata/Items/Currency/HarvestSeedRed	狂野紫晶命能
Metadata/Items/Currency/IgnoranceMemoryThread	孤寂之回忆
Metadata/Items/Currency/KalguuranRune1	太阳符文
Metadata/Items/Currency/KalguuranRune10	威能符文
Metadata/Items/Currency/KalguuranRune2	束缚符文
Metadata/Items/Currency/KalguuranRune3	生命符文
Metadata/Items/Currency/KalguuranRune4	战争符文
Metadata/Items/Currency/KalguuranRune5	河川符文
Metadata/Items/Currency/KalguuranRune6	富裕符文
Metadata/Items/Currency/KalguuranRune7	旅途符文
Metadata/Items/Currency/KalguuranRune8	崇山符文
Metadata/Items/Currency/KalguuranRune9	时光符文
Metadata/Items/Currency/LegionCocoonBodyArmour	马拉克斯雾隐水晶
Metadata/Items/Currency/LegionCocoonBoots	帝国雾隐水晶
Metadata/Items/Currency/LegionCocoonGloves	卡鲁雾隐水晶
Metadata/Items/Currency/LegionCocoonHelmet	瓦尔雾隐水晶
Metadata/Items/Currency/LegionCocoonShield	圣堂雾隐水晶
Metadata/Items/Currency/Mushrune1	清澈圣油
Metadata/Items/Currency/Mushrune10	乳白圣油
Metadata/Items/Currency/Mushrune11	白银圣油
Metadata/Items/Currency/Mushrune12	金色圣油
Metadata/Items/Currency/Mushrune2	墨色圣油
Metadata/Items/Currency/Mushrune3	琥珀圣油
Metadata/Items/Currency/Mushrune4	翠绿圣油
Metadata/Items/Currency/Mushrune5	水蓝圣油
Metadata/Items/Currency/Mushrune6	天蓝圣油
Metadata/Items/Currency/Mushrune6b	靛青圣油
Metadata/Items/Currency/Mushrune7	紫色圣油
Metadata/Items/Currency/Mushrune8	绯红圣油
Metadata/Items/Currency/Mushrune9	漆黑圣油
Metadata/Items/Currency/MushruneCorrupt	污秽圣油
Metadata/Items/Currency/MushruneMirror	反光圣油
Metadata/Items/Currency/MushruneUber	虹彩圣油
Metadata/Items/Currency/ReflectiveMist	倒映薄雾
Metadata/Items/Currency/ReflectiveMistWeak	衰退倒映薄雾
Metadata/Items/Currency/RunegraftAilmentRedirect	忠诚之符文嵌板
Metadata/Items/Currency/RunegraftAttributeGlobalDefences	堡垒之符文嵌板
Metadata/Items/Currency/RunegraftBootsGloves	束缚之符文嵌板
Metadata/Items/Currency/RunegraftBuffScaling	曲空之符文嵌板
Metadata/Items/Currency/RunegraftChainMana	折射之符文嵌板
Metadata/Items/Currency/RunegraftConnection	联结之符文嵌板
Metadata/Items/Currency/RunegraftConsecratedGround	奉献之符文嵌板
Metadata/Items/Currency/RunegraftCooldownRefresh	时光之符文嵌板
Metadata/Items/Currency/RunegraftCritRecoup	缝合之符文嵌板
Metadata/Items/Currency/RunegraftDamagePerSocket	珠宝匠之符文嵌板
Metadata/Items/Currency/RunegraftElusive	灵巧之符文嵌板
Metadata/Items/Currency/RunegraftFishing	渔夫之符文嵌板
Metadata/Items/Currency/RunegraftFlatOffhandAttackTime	左旋之符文嵌板
Metadata/Items/Currency/RunegraftFortificationBanner	奋锐之符文嵌板
Metadata/Items/Currency/RunegraftLifeFlaskRage	狂怒之符文嵌板
Metadata/Items/Currency/RunegraftLifeFromManaFlasks	畅饮之符文嵌板
Metadata/Items/Currency/RunegraftLowLifeRestore	河川之符文嵌板
Metadata/Items/Currency/RunegraftMatchedAttackDamage	战士之符文嵌板
Metadata/Items/Currency/RunegraftMatchedSpeed	限界符文嵌板
Metadata/Items/Currency/RunegraftMinionCannotAttack	奥术敕令符文嵌板
Metadata/Items/Currency/RunegraftMinionCannotCast	武律敕令符文嵌板
Metadata/Items/Currency/RunegraftNovaMarkedTarget	新星印记之符文嵌板
Metadata/Items/Currency/RunegraftOffhandInvert	叉刃之符文嵌板
Metadata/Items/Currency/RunegraftPoisonConversion	腐血之符文嵌板
Metadata/Items/Currency/RunegraftRandomCurse	渎神之符文嵌板
Metadata/Items/Currency/RunegraftResurgence	复苏之符文嵌板
Metadata/Items/Currency/RunegraftSouls	魂芯之符文嵌板
Metadata/Items/Currency/RunegraftSpellLifeCost	女巫印记之符文嵌板
Metadata/Items/Currency/RunegraftSpellbound	着魔之符文嵌板
Metadata/Items/Currency/RunegraftSuffering	苦难之符文嵌板
Metadata/Items/Currency/RunegraftSupportLevels	宝石工艺之符文嵌板
Metadata/Items/Currency/RunegraftTest	实验符文嵌板
Metadata/Items/Currency/RunegraftTinctures	灌注之符文嵌板
Metadata/Items/Currency/RunegraftTreacherousAuras	背叛之符文嵌板
Metadata/Items/Currency/RunegraftUnexciting	稳定之符文嵌板
Metadata/Items/Currency/RunegraftWarcrySpeed	咆哮之符文嵌板
Metadata/Items/Currency/SanctumCurrencyAcrobatics	莉西娅的恳求：移形换影
Metadata/Items/Currency/SanctumCurrencyAncestralBond	莉西娅的恳求：先祖魂约
Metadata/Items/Currency/SanctumCurrencyArrowDancing	莉西娅的恳求：箭矢闪跃
Metadata/Items/Currency/SanctumCurrencyAvatarOfFire	莉西娅的恳求：火之化身
Metadata/Items/Currency/SanctumCurrencyBloodMagic	莉西娅的恳求：祭血术
Metadata/Items/Currency/SanctumCurrencyCallToArms	莉西娅的恳求：召集部队
Metadata/Items/Currency/SanctumCurrencyConduit	莉西娅的恳求：能量连接
Metadata/Items/Currency/SanctumCurrencyCrimsonDance	莉西娅的恳求：玫红之舞
Metadata/Items/Currency/SanctumCurrencyDivineShield	莉西娅的恳求：神威之盾
Metadata/Items/Currency/SanctumCurrencyDoomsday	莉西娅的恳求：邪法宗师
Metadata/Items/Currency/SanctumCurrencyEldritchBattery	莉西娅的恳求：异能魔力
Metadata/Items/Currency/SanctumCurrencyElementalEquilibrium	莉西娅的恳求：元素之相
Metadata/Items/Currency/SanctumCurrencyElementalOverload	莉西娅的恳求：元素超载
Metadata/Items/Currency/SanctumCurrencyEternalYouth	莉西娅的恳求：青春永驻
Metadata/Items/Currency/SanctumCurrencyGhostDance	莉西娅的恳求：幽灵舞步
Metadata/Items/Currency/SanctumCurrencyGhostReaver	莉西娅的恳求：灵能护体
Metadata/Items/Currency/SanctumCurrencyGlancingBlows	莉西娅的恳求：斗转星移
Metadata/Items/Currency/SanctumCurrencyImbalancedGuard	莉西娅的恳求：失衡卫士
Metadata/Items/Currency/SanctumCurrencyIronGrip	莉西娅的恳求：钢铁之握
Metadata/Items/Currency/SanctumCurrencyIronReflexes	莉西娅的恳求：霸体
Metadata/Items/Currency/SanctumCurrencyIronWill	莉西娅的恳求：钢铁意志
Metadata/Items/Currency/SanctumCurrencyLetheShade	莉西娅的恳求：忘川之影
Metadata/Items/Currency/SanctumCurrencyMagebane	莉西娅的恳求：法师克星
Metadata/Items/Currency/SanctumCurrencyMindoverMatter	莉西娅的恳求：心灵升华
Metadata/Items/Currency/SanctumCurrencyMinionInstability	莉西娅的恳求：复仇之灵
Metadata/Items/Currency/SanctumCurrencyPainAttunement	莉西娅的恳求：苦痛灵曲
Metadata/Items/Currency/SanctumCurrencyPerfectAgony	莉西娅的恳求：完美苦痛
Metadata/Items/Currency/SanctumCurrencyPointBlank	莉西娅的恳求：零点射击
Metadata/Items/Currency/SanctumCurrencyPreciseTechnique	莉西娅的恳求：技艺精湛
Metadata/Items/Currency/SanctumCurrencyResoluteTechnique	莉西娅的恳求：坚毅之心
Metadata/Items/Currency/SanctumCurrencyRunebinder	莉西娅的恳求：符文绑定者
Metadata/Items/Currency/SanctumCurrencySolipsism	莉西娅的恳求：唯我独尊
Metadata/Items/Currency/SanctumCurrencySupremeEgo	莉西娅的恳求：无上自我
Metadata/Items/Currency/SanctumCurrencyTheAgnostic	莉西娅的恳求：惘信者
Metadata/Items/Currency/SanctumCurrencyTheImpaler	莉西娅的恳求：穿刺者
Metadata/Items/Currency/SanctumCurrencyUnwaveringStance	莉西娅的恳求：烈士意志
Metadata/Items/Currency/SanctumCurrencyVaalPact	莉西娅的恳求：瓦尔冥约
Metadata/Items/Currency/SanctumCurrencyVersatileCombatant	莉西娅的恳求：多面好手
Metadata/Items/Currency/SanctumCurrencyWickedWard	莉西娅的恳求：恶毒结界
Metadata/Items/Currency/SanctumCurrencyWindDancer	莉西娅的恳求：风舞者
Metadata/Items/Currency/SanctumCurrencyZealotsOath	莉西娅的恳求：狂热誓言
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportBlighted	菌潮侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportBreachstone	异界侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportCorrupted	瓦尔侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportDelirium	亢奋侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportExplorers	探索侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportGuardian	影响侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportJuiced	侦探侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportMoreHidden	综合侦察报告
Metadata/Items/Currency/ScoutingReports/AtlasScoutingReportUnique	单独侦察报告
Metadata/Items/Currency/SentinelCurrencyAddMod	增强力量核心
Metadata/Items/Currency/SentinelCurrencyArmour	护甲重组器
Metadata/Items/Currency/SentinelCurrencyBasic	力量核心
Metadata/Items/Currency/SentinelCurrencyJewellery	珠宝重组器
Metadata/Items/Currency/SentinelCurrencyMutate	变换力量核心
Metadata/Items/Currency/SentinelCurrencyUpgradeMod	放大力量核心
Metadata/Items/Currency/SentinelCurrencyWeapon	武器重组器
Metadata/Items/Deepwater/ChartCoralForest	珊瑚密林海图
Metadata/Items/Deepwater/ChartCoralReef	珊瑚暗礁海图
Metadata/Items/Deepwater/ChartSandy	金沙海床海图
Metadata/Items/Deepwater/ChartThermalVents	热泉裂口海图
Metadata/Items/Deepwater/DeepwaterAbyssCurrency	梅里克纪念币
Metadata/Items/Deepwater/DeepwaterAttributeSwap	贵族纪念币
Metadata/Items/Deepwater/DeepwaterBlankCurrency	变化灵纪念币
Metadata/Items/Deepwater/DeepwaterBottledItem	漂流瓶
Metadata/Items/Deepwater/DeepwaterChartReroll	特莱西亚纪念币
Metadata/Items/Deepwater/DeepwaterEldritch	乌卡托亚纪念币
Metadata/Items/Deepwater/DeepwaterGhostbuster	提扎墨脱纪念币
Metadata/Items/Deepwater/DeepwaterItemSplit	琪莎拉纪念币
Metadata/Items/Deepwater/DeepwaterMercenaryCurrency	西亚克桑纪念币
Metadata/Items/Deepwater/DeepwaterPantheon	布林胡克纪念币
Metadata/Items/Deepwater/DeepwaterSaboteur	腐母纪念币
Metadata/Items/Deepwater/DeepwaterTatttoo	卡塔科希纪念币
Metadata/Items/Delve/DelveSocketableCurrencyReroll1	原始混乱共振器
Metadata/Items/Delve/DelveSocketableCurrencyReroll2	强能混乱共振器
Metadata/Items/Delve/DelveSocketableCurrencyReroll3	巨能混乱共振器
Metadata/Items/Delve/DelveSocketableCurrencyReroll4	威能混乱共振器
Metadata/Items/Delve/DelveSocketableCurrencyUpgrade1	原始炼金共振器
Metadata/Items/Delve/DelveSocketableCurrencyUpgrade2	强能炼金共振器
Metadata/Items/Delve/DelveSocketableCurrencyUpgrade3	巨能炼金共振器
Metadata/Items/Delve/DelveSocketableCurrencyUpgrade4	威能炼金共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyReroll1	原始混乱共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyReroll2	强能混乱共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyReroll3	巨能混乱共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyReroll4	威能混乱共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyUpgrade1	原始炼金共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyUpgrade2	强能炼金共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyUpgrade3	巨能炼金共振器
Metadata/Items/Delve/DelveStackableSocketableCurrencyUpgrade4	威能炼金共振器
Metadata/Items/DivinationCards/DivinationCardAChillingWind	一股寒风
Metadata/Items/DivinationCards/DivinationCardADabOfInk	墨水点滴
Metadata/Items/DivinationCards/DivinationCardADustyMemory	尘封记忆
Metadata/Items/DivinationCards/DivinationCardAFamiliarCall	熟悉的呼唤
Metadata/Items/DivinationCards/DivinationCardAFateWorseThanDeath	比死亡更悲惨的命运
Metadata/Items/DivinationCards/DivinationCardAModestRequest	微末的请求
Metadata/Items/DivinationCards/DivinationCardAMothersPartingGift	母亲的礼物
Metadata/Items/DivinationCards/DivinationCardANoteInTheWind	风中之语
Metadata/Items/DivinationCards/DivinationCardASeaOfBlue	蔚蓝之海
Metadata/Items/DivinationCards/DivinationCardAStonePerfected	完美之石
Metadata/Items/DivinationCards/DivinationCardAbandonedWealth	弃财求生
Metadata/Items/DivinationCards/DivinationCardAcclimatisation	气候适应
Metadata/Items/DivinationCards/DivinationCardAkilsProphecy	阿凯的预言
Metadata/Items/DivinationCards/DivinationCardAliviasGrace	艾莉薇娅之雅
Metadata/Items/DivinationCards/DivinationCardAlluringBounty	诱人的奖赏
Metadata/Items/DivinationCards/DivinationCardAloneInTheDarkness	黑暗中独行
Metadata/Items/DivinationCards/DivinationCardAlteredPerception	改变知觉
Metadata/Items/DivinationCards/DivinationCardAmbitiousObsession	执着的野心
Metadata/Items/DivinationCards/DivinationCardAnarchysPrice	混乱代价
Metadata/Items/DivinationCards/DivinationCardApocalypse	天启
Metadata/Items/DivinationCards/DivinationCardArroganceOfTheVaal	瓦尔的傲慢
Metadata/Items/DivinationCards/DivinationCardAssassinsFavour	刺客恩惠
Metadata/Items/DivinationCards/DivinationCardAssassinsGift	刺客的馈赠
Metadata/Items/DivinationCards/DivinationCardAstralProtection	星界防护
Metadata/Items/DivinationCards/DivinationCardAtzirisArsenal	阿兹里的武器库
Metadata/Items/DivinationCards/DivinationCardAudacity	胆识
Metadata/Items/DivinationCards/DivinationCardAuspiciousAmbitions	吉庆雄心
Metadata/Items/DivinationCards/DivinationCardAvianPursuit	猛禽追猎
Metadata/Items/DivinationCards/DivinationCardAzureRage	天蓝之怒
Metadata/Items/DivinationCards/DivinationCardAzyransReward	阿祖兰的奖赏
Metadata/Items/DivinationCards/DivinationCardBaitedExpectations	前程的诱惑
Metadata/Items/DivinationCards/DivinationCardBeautyThroughDeath	来生之美
Metadata/Items/DivinationCards/DivinationCardBijoux	地摊货
Metadata/Items/DivinationCards/DivinationCardBirthOfTheThree	三者之诞
Metadata/Items/DivinationCards/DivinationCardBlessingOfGod	神佑
Metadata/Items/DivinationCards/DivinationCardBlindVenture	盲途
Metadata/Items/DivinationCards/DivinationCardBoonOfJustice	司法的恩赐
Metadata/Items/DivinationCards/DivinationCardBoonOfTheFirstOnes	先祖赐福
Metadata/Items/DivinationCards/DivinationCardBoundByFlame	烈焰缠身
Metadata/Items/DivinationCards/DivinationCardBoundlessRealms	无尽之域
Metadata/Items/DivinationCards/DivinationCardBowyersDream	弓匠的梦想
Metadata/Items/DivinationCards/DivinationCardBrokenPromises	破灭之诺
Metadata/Items/DivinationCards/DivinationCardBrokenTruce	破碎休战
Metadata/Items/DivinationCards/DivinationCardBrotherhoodInExile	流放兄弟会
Metadata/Items/DivinationCards/DivinationCardBrothersGift	兄弟赐福
Metadata/Items/DivinationCards/DivinationCardBrothersStash	兄弟的秘藏
Metadata/Items/DivinationCards/DivinationCardBrushPaintAndPalette	笔墨横姿
Metadata/Items/DivinationCards/DivinationCardBuriedTreasure	埋葬的宝藏
Metadata/Items/DivinationCards/DivinationCardBurningBlood	燃烧之血
Metadata/Items/DivinationCards/DivinationCardCallToTheFirstOnes	远古召唤
Metadata/Items/DivinationCards/DivinationCardCameriasCut	卡梅莉亚的回报
Metadata/Items/DivinationCards/DivinationCardCartographersDelight	制图者的青睐
Metadata/Items/DivinationCards/DivinationCardChaoticDisposition	浑沌性情
Metadata/Items/DivinationCards/DivinationCardChasingRisk	风险追逐
Metadata/Items/DivinationCards/DivinationCardCheckmate	挫败
Metadata/Items/DivinationCards/DivinationCardChokingGuilt	窒息愧疚
Metadata/Items/DivinationCards/DivinationCardCostlyCurio	无价之宝
Metadata/Items/DivinationCards/DivinationCardCouncilOfCats	猫咪议会
Metadata/Items/DivinationCards/DivinationCardCovetedPossession	饥渴之占
Metadata/Items/DivinationCards/DivinationCardCursedWords	恶言诅咒
Metadata/Items/DivinationCards/DivinationCardDamnation	咒缚
Metadata/Items/DivinationCards/DivinationCardDarkDreams	黑暗之梦
Metadata/Items/DivinationCards/DivinationCardDarkTemptation	黑暗的引诱
Metadata/Items/DivinationCards/DivinationCardDarkerHalf	黑暗半面
Metadata/Items/DivinationCards/DivinationCardDeadlyJoy	致命之愉
Metadata/Items/DivinationCards/DivinationCardDeath	死亡
Metadata/Items/DivinationCards/DivinationCardDeathlyDesigns	致命谋划
Metadata/Items/DivinationCards/DivinationCardDeck	未知命运卡
Metadata/Items/DivinationCards/DivinationCardDementophobia	恐魔症
Metadata/Items/DivinationCards/DivinationCardDemigodsWager	半神的赌局
Metadata/Items/DivinationCards/DivinationCardDesecratedVirtue	被亵渎的美德
Metadata/Items/DivinationCards/DivinationCardDesperateCrusade	绝望圣战
Metadata/Items/DivinationCards/DivinationCardDestinedToCrumble	殒落的命运
Metadata/Items/DivinationCards/DivinationCardDiallasSubjugation	达拉夫人的宝石
Metadata/Items/DivinationCards/DivinationCardDisdain	蔑视
Metadata/Items/DivinationCards/DivinationCardDivineBeauty	至美圣容
Metadata/Items/DivinationCards/DivinationCardDivineJustice	神圣的正义
Metadata/Items/DivinationCards/DivinationCardDivineShard	神性碎片
Metadata/Items/DivinationCards/DivinationCardDoedresMadness	德瑞竞之狂
Metadata/Items/DivinationCards/DivinationCardDoryanisEpiphany	多里亚尼的启蒙
Metadata/Items/DivinationCards/DivinationCardDrapedInDreams	梦之涟漪
Metadata/Items/DivinationCards/DivinationCardDuality	二刀流
Metadata/Items/DivinationCards/DivinationCardDyingAnguish	消逝之怒
Metadata/Items/DivinationCards/DivinationCardDyingLight	消逝的光芒
Metadata/Items/DivinationCards/DivinationCardEarthDrinker	大地吞食者
Metadata/Items/DivinationCards/DivinationCardEchoesOfLove	爱的回音
Metadata/Items/DivinationCards/DivinationCardEldritchPerfection	古灵完满
Metadata/Items/DivinationCards/DivinationCardEmperorOfPurity	纯净帝王
Metadata/Items/DivinationCards/DivinationCardEmperorsLuck	帝运
Metadata/Items/DivinationCards/DivinationCardEndlessNight	无尽夜晚
Metadata/Items/DivinationCards/DivinationCardEnergySword	能量之刃
Metadata/Items/DivinationCards/DivinationCardEtchedInBlood	以血镌刻
Metadata/Items/DivinationCards/DivinationCardEternalBonds	永恒羁绊
Metadata/Items/DivinationCards/DivinationCardEverChanging	变幻无定
Metadata/Items/DivinationCards/DivinationCardFatefulMeeting	命中注定
Metadata/Items/DivinationCards/DivinationCardFathersLove	慈父之爱
Metadata/Items/DivinationCards/DivinationCardFireOfUnknownOrigin	无根之火
Metadata/Items/DivinationCards/DivinationCardForbiddenPower	禁忌之力
Metadata/Items/DivinationCards/DivinationCardFriendship	友谊
Metadata/Items/DivinationCards/DivinationCardFromBoneToAshes	从骨到灰
Metadata/Items/DivinationCards/DivinationCardFurtherInvention	更新发明
Metadata/Items/DivinationCards/DivinationCardGemcuttersMercy	宝石匠的仁慈
Metadata/Items/DivinationCards/DivinationCardGemcuttersPromise	宝石匠的允诺
Metadata/Items/DivinationCards/DivinationCardGiftOfAsenath	安赛娜丝的馈赠
Metadata/Items/DivinationCards/DivinationCardGiftOfTheGemlingQueen	宝石皇后的赠礼
Metadata/Items/DivinationCards/DivinationCardGlimmerOfHope	希望微光
Metadata/Items/DivinationCards/DivinationCardGraveKnowledge	亡灵智慧
Metadata/Items/DivinationCards/DivinationCardGuardiansChallenge	守卫的挑战
Metadata/Items/DivinationCards/DivinationCardHarmonyOfSouls	魂之和谐
Metadata/Items/DivinationCards/DivinationCardHauntingShadows	幽影纠缠
Metadata/Items/DivinationCards/DivinationCardHerMask	她的面具
Metadata/Items/DivinationCards/DivinationCardHeterochromia	阴阳眼
Metadata/Items/DivinationCards/DivinationCardHistory	历史
Metadata/Items/DivinationCards/DivinationCardHome	家园
Metadata/Items/DivinationCards/DivinationCardHope	希望
Metadata/Items/DivinationCards/DivinationCardHouseOfMirrors	明镜
Metadata/Items/DivinationCards/DivinationCardHubris	狂妄
Metadata/Items/DivinationCards/DivinationCardHumility	谦逊
Metadata/Items/DivinationCards/DivinationCardHuntersResolve	猎者之愿
Metadata/Items/DivinationCards/DivinationCardHuntersReward	猎人的奖赏
Metadata/Items/DivinationCards/DivinationCardISeeBrothers	兄弟之容
Metadata/Items/DivinationCards/DivinationCardImmortalResolve	不朽决心
Metadata/Items/DivinationCards/DivinationCardImperfectMemories	不完美的回忆
Metadata/Items/DivinationCards/DivinationCardImperialLegacy	帝国的遗产
Metadata/Items/DivinationCards/DivinationCardJackInTheBox	惊喜盒
Metadata/Items/DivinationCards/DivinationCardJudgingVoices	审判之音
Metadata/Items/DivinationCards/DivinationCardJustifiedAmbition	志向高远
Metadata/Items/DivinationCards/DivinationCardKeepersCorruption	守护者之腐
Metadata/Items/DivinationCards/DivinationCardLachrymalNecrosis	泪腺坏死
Metadata/Items/DivinationCards/DivinationCardLantadorsLostLove	兰塔朵迷惘之爱
Metadata/Items/DivinationCards/DivinationCardLastHope	最后希望
Metadata/Items/DivinationCards/DivinationCardLastStand	背水一战
Metadata/Items/DivinationCards/DivinationCardLeftToFate	听天由命
Metadata/Items/DivinationCards/DivinationCardLetheanTemptation	遗忘诱惑
Metadata/Items/DivinationCards/DivinationCardLightAndTruth	光与真实
Metadata/Items/DivinationCards/DivinationCardLingeringRemnants	稍纵即逝
Metadata/Items/DivinationCards/DivinationCardLonelyWarrior	孤胆英雄
Metadata/Items/DivinationCards/DivinationCardLostWorlds	失落帝国
Metadata/Items/DivinationCards/DivinationCardLoveThroughIce	跨冰之恋
Metadata/Items/DivinationCards/DivinationCardLoyalty	忠诚
Metadata/Items/DivinationCards/DivinationCardLuckOfTheVaal	瓦尔的眷顾
Metadata/Items/DivinationCards/DivinationCardLuckyBastion	幸运堡垒
Metadata/Items/DivinationCards/DivinationCardLuckyConnections	好运连连
Metadata/Items/DivinationCards/DivinationCardLuckyDeck	命运垂青
Metadata/Items/DivinationCards/DivinationCardLuminousTrove	锃亮的宝箱
Metadata/Items/DivinationCards/DivinationCardLysahsRespite	莉莎之息
Metadata/Items/DivinationCards/DivinationCardMagnumOpus	代表作
Metadata/Items/DivinationCards/DivinationCardManWithBear	人熊合一
Metadata/Items/DivinationCards/DivinationCardMatryoshka	套娃
Metadata/Items/DivinationCards/DivinationCardMawrBlaidd	狼之信物
Metadata/Items/DivinationCards/DivinationCardMercilessArmament	无情军械
Metadata/Items/DivinationCards/DivinationCardMightIsRight	正气
Metadata/Items/DivinationCards/DivinationCardMiseryInDarkness	黑暗之苦
Metadata/Items/DivinationCards/DivinationCardMitts	露指手套
Metadata/Items/DivinationCards/DivinationCardMonochrome	黑白世界
Metadata/Items/DivinationCards/DivinationCardMoreIsNeverEnough	永不知足
Metadata/Items/DivinationCards/DivinationCardNoTraces	无迹可寻
Metadata/Items/DivinationCards/DivinationCardNooksCrown	诺克之冠
Metadata/Items/DivinationCards/DivinationCardOneLastScore	最后一票
Metadata/Items/DivinationCards/DivinationCardOutfoxed	以计取胜
Metadata/Items/DivinationCards/DivinationCardParasiticPassengers	寄生客
Metadata/Items/DivinationCards/DivinationCardPeacefulMoments	安宁之时
Metadata/Items/DivinationCards/DivinationCardPearlsBeforeSwine	明珠暗投
Metadata/Items/DivinationCards/DivinationCardPerfection	至臻完美
Metadata/Items/DivinationCards/DivinationCardPoisonedFaith	毒浸信仰
Metadata/Items/DivinationCards/DivinationCardPrejudice	成见
Metadata/Items/DivinationCards/DivinationCardPrideBeforeTheFall	骄者必败
Metadata/Items/DivinationCards/DivinationCardPrideOfTheFirstOnes	先祖的代价
Metadata/Items/DivinationCards/DivinationCardPrometheusArmoury	普罗米修斯之备
Metadata/Items/DivinationCards/DivinationCardProsperity	兴盛
Metadata/Items/DivinationCards/DivinationCardRainOfChaos	混沌之雨
Metadata/Items/DivinationCards/DivinationCardRainTempter	诱惑之雨
Metadata/Items/DivinationCards/DivinationCardRats	鼠辈
Metadata/Items/DivinationCards/DivinationCardRebirth	重生
Metadata/Items/DivinationCards/DivinationCardRebirthAndRenewal	重生与新生
Metadata/Items/DivinationCards/DivinationCardRecklessAmbition	莽撞的野心
Metadata/Items/DivinationCards/DivinationCardRemembrance	铭记
Metadata/Items/DivinationCards/DivinationCardRunicLuck	符文幸运
Metadata/Items/DivinationCards/DivinationCardSambodhisVow	萨博辛的誓言
Metadata/Items/DivinationCards/DivinationCardSambodhisWisdom	萨博辛之智
Metadata/Items/DivinationCards/DivinationCardScholarOfTheSeas	海洋学者
Metadata/Items/DivinationCards/DivinationCardSevenYearsBadLuck	七年厄运
Metadata/Items/DivinationCards/DivinationCardShardOfFate	命运之晶
Metadata/Items/DivinationCards/DivinationCardSilenceAndFrost	死寂严冬
Metadata/Items/DivinationCards/DivinationCardSocietysRemorse	社团之悔
Metadata/Items/DivinationCards/DivinationCardSomethingDark	黑暗之物
Metadata/Items/DivinationCards/DivinationCardSoulQuenched	灵魂淬火
Metadata/Items/DivinationCards/DivinationCardSquanderedProsperity	挥霍无度
Metadata/Items/DivinationCards/DivinationCardStruckByLightning	雷劈
Metadata/Items/DivinationCards/DivinationCardSuccorOfTheSinless	无罪之援
Metadata/Items/DivinationCards/DivinationCardTemperance	千锤百炼
Metadata/Items/DivinationCards/DivinationCardTerribleSecretOfSpace	洪荒秘辛
Metadata/Items/DivinationCards/DivinationCardTheAcademic	学院派
Metadata/Items/DivinationCards/DivinationCardTheAdmirer	仰慕者
Metadata/Items/DivinationCards/DivinationCardTheAdventuringSpirit	冒险精神
Metadata/Items/DivinationCards/DivinationCardTheAesthete	大艺术家
Metadata/Items/DivinationCards/DivinationCardTheApothecary	药剂师
Metadata/Items/DivinationCards/DivinationCardTheArchmagesRightHand	大法师的右手
Metadata/Items/DivinationCards/DivinationCardTheArenaChampion	竞技场冠军
Metadata/Items/DivinationCards/DivinationCardTheArmyOfBlood	鲜血大军
Metadata/Items/DivinationCards/DivinationCardTheArtist	艺者
Metadata/Items/DivinationCards/DivinationCardTheAspirant	雄心
Metadata/Items/DivinationCards/DivinationCardTheAstromancer	星象学家
Metadata/Items/DivinationCards/DivinationCardTheAvenger	复仇者
Metadata/Items/DivinationCards/DivinationCardTheAwakened	觉醒
Metadata/Items/DivinationCards/DivinationCardTheBargain	交易
Metadata/Items/DivinationCards/DivinationCardTheBattleBorn	战火锻造
Metadata/Items/DivinationCards/DivinationCardTheBearWoman	熊女
Metadata/Items/DivinationCards/DivinationCardTheBeast	狂兽
Metadata/Items/DivinationCards/DivinationCardTheBetrayal	背叛
Metadata/Items/DivinationCards/DivinationCardTheBitterBlossom	猛烈绽放
Metadata/Items/DivinationCards/DivinationCardTheBlazingFire	灼热之火
Metadata/Items/DivinationCards/DivinationCardTheBlessingOfMoosh	穆希保佑
Metadata/Items/DivinationCards/DivinationCardTheBody	血肉之躯
Metadata/Items/DivinationCards/DivinationCardTheBones	骸骨
Metadata/Items/DivinationCards/DivinationCardTheBrawnyBattleMage	强壮的战斗法师
Metadata/Items/DivinationCards/DivinationCardTheBreach	裂隙
Metadata/Items/DivinationCards/DivinationCardTheBrittleEmperor	枯骨皇帝
Metadata/Items/DivinationCards/DivinationCardTheCache	密藏
Metadata/Items/DivinationCards/DivinationCardTheCacophony	不协之音
Metadata/Items/DivinationCards/DivinationCardTheCalling	越界的呼唤
Metadata/Items/DivinationCards/DivinationCardTheCardSharp	神恩之赐
Metadata/Items/DivinationCards/DivinationCardTheCarrionCrow	食腐掠鸦
Metadata/Items/DivinationCards/DivinationCardTheCartographer	制图师
Metadata/Items/DivinationCards/DivinationCardTheCataclysm	巨变
Metadata/Items/DivinationCards/DivinationCardTheCatalyst	灾变
Metadata/Items/DivinationCards/DivinationCardTheCatch	隐情
Metadata/Items/DivinationCards/DivinationCardTheCelestialJusticar	天堂执法官
Metadata/Items/DivinationCards/DivinationCardTheCelestialStone	天堂之石
Metadata/Items/DivinationCards/DivinationCardTheChainsThatBind	束缚之链
Metadata/Items/DivinationCards/DivinationCardTheCheater	出老千
Metadata/Items/DivinationCards/DivinationCardTheChosen	天选
Metadata/Items/DivinationCards/DivinationCardTheComingStorm	风暴来袭
Metadata/Items/DivinationCards/DivinationCardTheConduit	雷针
Metadata/Items/DivinationCards/DivinationCardTheCraving	渴求
Metadata/Items/DivinationCards/DivinationCardTheCursedKing	诅咒之王
Metadata/Items/DivinationCards/DivinationCardTheDamned	咒诅之灵
Metadata/Items/DivinationCards/DivinationCardTheDapperProdigy	极致不凡
Metadata/Items/DivinationCards/DivinationCardTheDarkMage	黑暗术者
Metadata/Items/DivinationCards/DivinationCardTheDarkestDream	深深黑梦
Metadata/Items/DivinationCards/DivinationCardTheDeal	买卖
Metadata/Items/DivinationCards/DivinationCardTheDeceiver	狡徒
Metadata/Items/DivinationCards/DivinationCardTheDeepOnes	深渊之子
Metadata/Items/DivinationCards/DivinationCardTheDemon	恶魔
Metadata/Items/DivinationCards/DivinationCardTheDemoness	魅魔
Metadata/Items/DivinationCards/DivinationCardTheDestination	目的地
Metadata/Items/DivinationCards/DivinationCardTheDevastator	蹂躏之王
Metadata/Items/DivinationCards/DivinationCardTheDoctor	疯医
Metadata/Items/DivinationCards/DivinationCardTheDoppelganger	傀儡
Metadata/Items/DivinationCards/DivinationCardTheDragon	巨龙
Metadata/Items/DivinationCards/DivinationCardTheDragonsHeart	龙之心
Metadata/Items/DivinationCards/DivinationCardTheDreamer	追梦者
Metadata/Items/DivinationCards/DivinationCardTheDreamland	梦境
Metadata/Items/DivinationCards/DivinationCardTheDrunkenAristocrat	酒醉贵族
Metadata/Items/DivinationCards/DivinationCardTheDungeonMaster	地下城大师
Metadata/Items/DivinationCards/DivinationCardTheEasyStroll	轻松漫步
Metadata/Items/DivinationCards/DivinationCardTheEldritchDecay	裂界之殇
Metadata/Items/DivinationCards/DivinationCardTheEmptiness	万事皆空
Metadata/Items/DivinationCards/DivinationCardTheEncroachingDarkness	黑暗来犯
Metadata/Items/DivinationCards/DivinationCardTheEndlessDarkness	无尽黑暗
Metadata/Items/DivinationCards/DivinationCardTheEndurance	耐久者
Metadata/Items/DivinationCards/DivinationCardTheEnforcer	执行官
Metadata/Items/DivinationCards/DivinationCardTheEnlightened	智慧启蒙
Metadata/Items/DivinationCards/DivinationCardTheEnthusiasts	古道热肠
Metadata/Items/DivinationCards/DivinationCardTheEscape	逃亡
Metadata/Items/DivinationCards/DivinationCardTheEternalWar	永恒之战
Metadata/Items/DivinationCards/DivinationCardTheEthereal	空灵
Metadata/Items/DivinationCards/DivinationCardTheEverlasting	永世长存
Metadata/Items/DivinationCards/DivinationCardTheExplorer	探险家
Metadata/Items/DivinationCards/DivinationCardTheEyeOfTerror	恐怖之眼
Metadata/Items/DivinationCards/DivinationCardTheEyeOfTheDragon	龙之眼
Metadata/Items/DivinationCards/DivinationCardTheFathomlessDepths	无尽深渊
Metadata/Items/DivinationCards/DivinationCardTheFeast	盛宴
Metadata/Items/DivinationCards/DivinationCardTheFiend	劣魔
Metadata/Items/DivinationCards/DivinationCardTheFinishingTouch	终结一触
Metadata/Items/DivinationCards/DivinationCardTheFishmonger	鱼贩
Metadata/Items/DivinationCards/DivinationCardTheFletcher	制箭者
Metadata/Items/DivinationCards/DivinationCardTheFlorasGift	芙劳拉的赠礼
Metadata/Items/DivinationCards/DivinationCardTheFool	愚人
Metadata/Items/DivinationCards/DivinationCardTheForbiddenFruit	禁忌果实
Metadata/Items/DivinationCards/DivinationCardTheForgottenTreasure	被遗忘的宝藏
Metadata/Items/DivinationCards/DivinationCardTheFormlessSea	无迹之海
Metadata/Items/DivinationCards/DivinationCardTheForsaken	遗弃之物
Metadata/Items/DivinationCards/DivinationCardTheFortunate	垂青之运
Metadata/Items/DivinationCards/DivinationCardTheForwardGaze	放远目光
Metadata/Items/DivinationCards/DivinationCardTheFox	狡狐
Metadata/Items/DivinationCards/DivinationCardTheFoxInTheBrambles	荆林之狐
Metadata/Items/DivinationCards/DivinationCardTheGambler	赌徒
Metadata/Items/DivinationCards/DivinationCardTheGarishPower	炫耀之力
Metadata/Items/DivinationCards/DivinationCardTheGemcutter	珠宝匠
Metadata/Items/DivinationCards/DivinationCardTheGentleman	绅士之风
Metadata/Items/DivinationCards/DivinationCardTheGladiator	斗士
Metadata/Items/DivinationCards/DivinationCardTheGoldenEra	黄金纪元
Metadata/Items/DivinationCards/DivinationCardTheGreatestIntentions	至高之愿
Metadata/Items/DivinationCards/DivinationCardTheGulf	天人永隔
Metadata/Items/DivinationCards/DivinationCardTheHaleHeart	壮心不已
Metadata/Items/DivinationCards/DivinationCardTheHarvester	收割者
Metadata/Items/DivinationCards/DivinationCardTheHermit	隐士
Metadata/Items/DivinationCards/DivinationCardTheHeroicShot	英勇打击
Metadata/Items/DivinationCards/DivinationCardTheHiveOfKnowledge	知识之巢
Metadata/Items/DivinationCards/DivinationCardTheHoarder	宝箱
Metadata/Items/DivinationCards/DivinationCardTheHook	钩子
Metadata/Items/DivinationCards/DivinationCardTheHunger	饥饿
Metadata/Items/DivinationCards/DivinationCardTheImmortal	永恒不朽
Metadata/Items/DivinationCards/DivinationCardTheIncantation	咒语
Metadata/Items/DivinationCards/DivinationCardTheInnocent	无辜者
Metadata/Items/DivinationCards/DivinationCardTheInoculated	移花接木
Metadata/Items/DivinationCards/DivinationCardTheInsaneCat	失智猫咪
Metadata/Items/DivinationCards/DivinationCardTheInsatiable	永不满足
Metadata/Items/DivinationCards/DivinationCardTheInventor	发明家
Metadata/Items/DivinationCards/DivinationCardTheIronBard	锈铁诗人
Metadata/Items/DivinationCards/DivinationCardTheJester	小丑
Metadata/Items/DivinationCards/DivinationCardTheJewellersBoon	珠宝匠的福祉
Metadata/Items/DivinationCards/DivinationCardTheJournalist	狗仔队
Metadata/Items/DivinationCards/DivinationCardTheJourney	旅程
Metadata/Items/DivinationCards/DivinationCardTheKingsBlade	王者之刃
Metadata/Items/DivinationCards/DivinationCardTheKingsHeart	王者之心
Metadata/Items/DivinationCards/DivinationCardTheLake	卡兰德之湖
Metadata/Items/DivinationCards/DivinationCardTheLanding	降临
Metadata/Items/DivinationCards/DivinationCardTheLastLaugh	笑到最后
Metadata/Items/DivinationCards/DivinationCardTheLastOneStanding	屹立不败之人
Metadata/Items/DivinationCards/DivinationCardTheLastSupper	最后的晚餐
Metadata/Items/DivinationCards/DivinationCardTheLeviathan	海怪
Metadata/Items/DivinationCards/DivinationCardTheLich	巫妖
Metadata/Items/DivinationCards/DivinationCardTheLifeThief	生命窃贼
Metadata/Items/DivinationCards/DivinationCardTheLion	雄狮
Metadata/Items/DivinationCards/DivinationCardTheLongCon	长线钓鱼
Metadata/Items/DivinationCards/DivinationCardTheLongWatch	漫长守望
Metadata/Items/DivinationCards/DivinationCardTheLordInBlack	暗黑之王
Metadata/Items/DivinationCards/DivinationCardTheLordOfCelebration	欢庆领主
Metadata/Items/DivinationCards/DivinationCardTheLover	情人
Metadata/Items/DivinationCards/DivinationCardTheLunarisPriestess	月影女祭司
Metadata/Items/DivinationCards/DivinationCardTheMadKing	狂王
Metadata/Items/DivinationCards/DivinationCardTheMagmaCrab	熔岩蟹
Metadata/Items/DivinationCards/DivinationCardTheMaster	主宰
Metadata/Items/DivinationCards/DivinationCardTheMasterArtisan	工匠大师
Metadata/Items/DivinationCards/DivinationCardTheMayor	庄园主
Metadata/Items/DivinationCards/DivinationCardTheMercenary	佣兵
Metadata/Items/DivinationCards/DivinationCardTheMessenger	信使
Metadata/Items/DivinationCards/DivinationCardTheMetalsmithsGift	铁匠的赠礼
Metadata/Items/DivinationCards/DivinationCardTheMindsEyes	心灵之眼
Metadata/Items/DivinationCards/DivinationCardTheMiracle	奇迹
Metadata/Items/DivinationCards/DivinationCardTheMountain	山脉
Metadata/Items/DivinationCards/DivinationCardTheNurse	照料者
Metadata/Items/DivinationCards/DivinationCardTheOath	力之誓言
Metadata/Items/DivinationCards/DivinationCardTheObscured	黑暗缭绕
Metadata/Items/DivinationCards/DivinationCardTheOffering	奉献
Metadata/Items/DivinationCards/DivinationCardTheOffspring	苗裔
Metadata/Items/DivinationCards/DivinationCardTheOldMan	老人
Metadata/Items/DivinationCards/DivinationCardTheOneThatGotAway	离开的人是你
Metadata/Items/DivinationCards/DivinationCardTheOneWithAll	完人
Metadata/Items/DivinationCards/DivinationCardTheOpulecent	净白
Metadata/Items/DivinationCards/DivinationCardThePackLeader	群聚之首
Metadata/Items/DivinationCards/DivinationCardThePact	协约
Metadata/Items/DivinationCards/DivinationCardThePatient	病患
Metadata/Items/DivinationCards/DivinationCardThePenitent	忏悔者
Metadata/Items/DivinationCards/DivinationCardThePoet	诗人
Metadata/Items/DivinationCards/DivinationCardThePolymath	博学者
Metadata/Items/DivinationCards/DivinationCardThePorcupine	射成筛子
Metadata/Items/DivinationCards/DivinationCardThePriceOfDevotion	虔诚的代价
Metadata/Items/DivinationCards/DivinationCardThePriceOfLoyalty	忠诚的代价
Metadata/Items/DivinationCards/DivinationCardThePriceOfPrescience	预见的代价
Metadata/Items/DivinationCards/DivinationCardThePriceOfProtection	保护的代价
Metadata/Items/DivinationCards/DivinationCardThePrimordial	起源
Metadata/Items/DivinationCards/DivinationCardThePrinceOfDarkness	黑暗君王
Metadata/Items/DivinationCards/DivinationCardTheProfessor	教授
Metadata/Items/DivinationCards/DivinationCardTheProgenyOfLunaris	月影的子嗣
Metadata/Items/DivinationCards/DivinationCardThePuzzle	谜团
Metadata/Items/DivinationCards/DivinationCardTheQueen	女王
Metadata/Items/DivinationCards/DivinationCardTheRabbitsFoot	幸运兔脚
Metadata/Items/DivinationCards/DivinationCardTheRabidRhoa	疯狂恐喙鸟
Metadata/Items/DivinationCards/DivinationCardTheRealm	家的捷径
Metadata/Items/DivinationCards/DivinationCardTheReflectionoftheHeart	心之倒影
Metadata/Items/DivinationCards/DivinationCardTheReturnOfTheRat	硕鼠归来
Metadata/Items/DivinationCards/DivinationCardTheRisk	危机
Metadata/Items/DivinationCards/DivinationCardTheRiteOfElements	元素祭祀
Metadata/Items/DivinationCards/DivinationCardTheRoadToPower	力量之道
Metadata/Items/DivinationCards/DivinationCardTheRuthlessCeinture	残酷之环
Metadata/Items/DivinationCards/DivinationCardTheSacrifice	牺牲
Metadata/Items/DivinationCards/DivinationCardTheSaintsTreasure	圣人之礼
Metadata/Items/DivinationCards/DivinationCardTheSamuraisEye	武士之眼
Metadata/Items/DivinationCards/DivinationCardTheScarredMeadow	创痕之原
Metadata/Items/DivinationCards/DivinationCardTheScavenger	拾荒者
Metadata/Items/DivinationCards/DivinationCardTheScholar	学者
Metadata/Items/DivinationCards/DivinationCardTheScout	斥候
Metadata/Items/DivinationCards/DivinationCardTheSeeker	寻觅者
Metadata/Items/DivinationCards/DivinationCardTheSephirot	生命之树
Metadata/Items/DivinationCards/DivinationCardTheShepherdsSandals	牧羊人的凉鞋
Metadata/Items/DivinationCards/DivinationCardTheShieldbearer	持盾人
Metadata/Items/DivinationCards/DivinationCardTheShortcut	捷径
Metadata/Items/DivinationCards/DivinationCardTheSideQuest	支线任务
Metadata/Items/DivinationCards/DivinationCardTheSigil	魔符
Metadata/Items/DivinationCards/DivinationCardTheSillyBoy	傻小子
Metadata/Items/DivinationCards/DivinationCardTheSiren	海妖
Metadata/Items/DivinationCards/DivinationCardTheSkeleton	魔侍
Metadata/Items/DivinationCards/DivinationCardTheSlumberingBeast	沉睡之兽
Metadata/Items/DivinationCards/DivinationCardTheSoul	灵魂
Metadata/Items/DivinationCards/DivinationCardTheSparkAndTheFlame	闪光与火焰
Metadata/Items/DivinationCards/DivinationCardTheSpoiledPrince	骄纵皇子
Metadata/Items/DivinationCards/DivinationCardTheStandoff	冷淡
Metadata/Items/DivinationCards/DivinationCardTheStormcaller	风暴使者
Metadata/Items/DivinationCards/DivinationCardTheStrategist	兵法家
Metadata/Items/DivinationCards/DivinationCardTheSummoner	召唤师
Metadata/Items/DivinationCards/DivinationCardTheSun	烈日
Metadata/Items/DivinationCards/DivinationCardTheSurgeon	外科医师
Metadata/Items/DivinationCards/DivinationCardTheSurveyor	勘查员
Metadata/Items/DivinationCards/DivinationCardTheSurvivalist	求生专家
Metadata/Items/DivinationCards/DivinationCardTheSustenance	给养
Metadata/Items/DivinationCards/DivinationCardTheSwordKingsSalute	剑圣的致敬
Metadata/Items/DivinationCards/DivinationCardTheThaumaturgist	大奇术师
Metadata/Items/DivinationCards/DivinationCardTheThrone	王座
Metadata/Items/DivinationCards/DivinationCardTheTinkerersTable	修补匠之桌
Metadata/Items/DivinationCards/DivinationCardTheTirelessExtractor	恒久榨取
Metadata/Items/DivinationCards/DivinationCardTheTower	塔峰
Metadata/Items/DivinationCards/DivinationCardTheTraitor	背叛者
Metadata/Items/DivinationCards/DivinationCardTheTransformation	变身
Metadata/Items/DivinationCards/DivinationCardTheTrial	远征
Metadata/Items/DivinationCards/DivinationCardTheTumbleweed	风滚草
Metadata/Items/DivinationCards/DivinationCardTheTwilightMoon	暮光之月
Metadata/Items/DivinationCards/DivinationCardTheTwins	孪生
Metadata/Items/DivinationCards/DivinationCardTheTyrant	 暴虐之灵
Metadata/Items/DivinationCards/DivinationCardTheUndaunted	无畏者
Metadata/Items/DivinationCards/DivinationCardTheUndisputed	无可争议者
Metadata/Items/DivinationCards/DivinationCardTheUnexpectedPrize	意外收获
Metadata/Items/DivinationCards/DivinationCardTheUnion	联姻
Metadata/Items/DivinationCards/DivinationCardTheValkyrie	女之武神
Metadata/Items/DivinationCards/DivinationCardTheValleyOfSteelBoxes	金属盒子
Metadata/Items/DivinationCards/DivinationCardTheVast	平壤
Metadata/Items/DivinationCards/DivinationCardTheVisionary	梦想家
Metadata/Items/DivinationCards/DivinationCardTheVoid	虚空
Metadata/Items/DivinationCards/DivinationCardTheWarden	典狱长
Metadata/Items/DivinationCards/DivinationCardTheWarlord	大军阀
Metadata/Items/DivinationCards/DivinationCardTheWatcher	凝视者
Metadata/Items/DivinationCards/DivinationCardTheWeb	命运之网
Metadata/Items/DivinationCards/DivinationCardTheWeddingGift	新婚赠礼
Metadata/Items/DivinationCards/DivinationCardTheWhiteKnight	白衣骑士
Metadata/Items/DivinationCards/DivinationCardTheWhiteout	雪盲
Metadata/Items/DivinationCards/DivinationCardTheWiltedRose	枯萎玫瑰
Metadata/Items/DivinationCards/DivinationCardTheWind	风
Metadata/Items/DivinationCards/DivinationCardTheWitch	巫婆
Metadata/Items/DivinationCards/DivinationCardTheWolf	群狼之王
Metadata/Items/DivinationCards/DivinationCardTheWolfsLegacy	狼王的遗产
Metadata/Items/DivinationCards/DivinationCardTheWolfsShadow	狼的影子
Metadata/Items/DivinationCards/DivinationCardTheWolvenKingsBite	狼王之弦
Metadata/Items/DivinationCards/DivinationCardTheWolverine	金刚狼
Metadata/Items/DivinationCards/DivinationCardTheWorldEater	噬界者
Metadata/Items/DivinationCards/DivinationCardTheWrath	怨忿
Metadata/Items/DivinationCards/DivinationCardTheWretched	死灵遗物
Metadata/Items/DivinationCards/DivinationCardThirstForKnowledge	求知若渴
Metadata/Items/DivinationCards/DivinationCardThreeFacesInTheDark	黑暗三面
Metadata/Items/DivinationCards/DivinationCardThreeVoices	三魔音
Metadata/Items/DivinationCards/DivinationCardThunderousSkies	怒雷之空
Metadata/Items/DivinationCards/DivinationCardTimeLostRelic	失落遗骨
Metadata/Items/DivinationCards/DivinationCardToxicTidings	剧毒浪潮
Metadata/Items/DivinationCards/DivinationCardTranquillity	宁静
Metadata/Items/DivinationCards/DivinationCardTreasureHunter	赏金猎手
Metadata/Items/DivinationCards/DivinationCardTreasuresOfTheVaal	瓦尔宝藏
Metadata/Items/DivinationCards/DivinationCardTriskaidekaphobia	十三大忌
Metadata/Items/DivinationCards/DivinationCardTurnTheOtherCheek	忍辱
Metadata/Items/DivinationCards/DivinationCardUnchained	破除枷锁
Metadata/Items/DivinationCards/DivinationCardUndergroundForest	地下森林
Metadata/Items/DivinationCards/DivinationCardUnrequitedLove	一厢情愿
Metadata/Items/DivinationCards/DivinationCardVanity	虚荣
Metadata/Items/DivinationCards/DivinationCardVilePower	恶毒的权力
Metadata/Items/DivinationCards/DivinationCardViniasToken	薇妮雅的信物
Metadata/Items/DivinationCards/DivinationCardVoidOfTheElements	元素虚空
Metadata/Items/DivinationCards/DivinationCardVolatilePower	不稳定的力量
Metadata/Items/DivinationCards/DivinationCardWealthAndPower	钱与权
Metadata/Items/DivinationCards/DivinationCardWhenCurrentsBlaze	炽焰疾电
Metadata/Items/DivinationCards/DivinationCardWhoAsked	求取之人
Metadata/Items/DivinationCards/DivinationCardWintersEmbrace	凛冬之拥
Metadata/Items/Expedition/ExpeditionLogbook	先祖秘藏日志
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction1_1	次级裂环神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction1_2	高级裂环神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction1_3	至高裂环神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction1_4	卓越裂环神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction2_1	次级黑镰神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction2_2	高级黑镰神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction2_3	至高黑镰神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction2_4	卓越黑镰神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction3_1	次级教团神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction3_2	高级教团神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction3_3	至高教团神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction3_4	卓越教团神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction4_1	次级烈日神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction4_2	高级烈日神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction4_3	至高烈日神器
Metadata/Items/Expedition/ExpeditionVendorCurrencyFaction4_4	卓越烈日神器
Metadata/Items/Flasks/FlaskHybrid1	小型复合药剂
Metadata/Items/Flasks/FlaskHybrid2	中型复合药剂
Metadata/Items/Flasks/FlaskHybrid3	大型复合药剂
Metadata/Items/Flasks/FlaskHybrid4	高阶复合药剂
Metadata/Items/Flasks/FlaskHybrid5	圣语复合药剂
Metadata/Items/Flasks/FlaskHybrid6	祝福复合药剂
Metadata/Items/Flasks/FlaskLife1	小型生命药剂
Metadata/Items/Flasks/FlaskLife10	圣化生命药剂
Metadata/Items/Flasks/FlaskLife11	不朽生命药剂
Metadata/Items/Flasks/FlaskLife12	永恒生命药剂
Metadata/Items/Flasks/FlaskLife1Royale	小型生命药剂
Metadata/Items/Flasks/FlaskLife2	中型生命药剂
Metadata/Items/Flasks/FlaskLife2Royale	中型生命药剂
Metadata/Items/Flasks/FlaskLife3	大型生命药剂
Metadata/Items/Flasks/FlaskLife3Royale	大型生命药剂
Metadata/Items/Flasks/FlaskLife4	良质生命药剂
Metadata/Items/Flasks/FlaskLife5	优质生命药剂
Metadata/Items/Flasks/FlaskLife6	巨型生命药剂
Metadata/Items/Flasks/FlaskLife7	高阶生命药剂
Metadata/Items/Flasks/FlaskLife8	圣语生命药剂
Metadata/Items/Flasks/FlaskLife9	祝福生命药剂
Metadata/Items/Flasks/FlaskMana1	小型魔力药剂
Metadata/Items/Flasks/FlaskMana10	圣化魔力药剂
Metadata/Items/Flasks/FlaskMana11	不朽魔力药剂
Metadata/Items/Flasks/FlaskMana12	永恒魔力药剂
Metadata/Items/Flasks/FlaskMana2	中型魔力药剂
Metadata/Items/Flasks/FlaskMana3	大型魔力药剂
Metadata/Items/Flasks/FlaskMana4	良质魔力药剂
Metadata/Items/Flasks/FlaskMana5	优质魔力药剂
Metadata/Items/Flasks/FlaskMana6	巨型魔力药剂
Metadata/Items/Flasks/FlaskMana7	高阶魔力药剂
Metadata/Items/Flasks/FlaskMana8	圣语魔力药剂
Metadata/Items/Flasks/FlaskMana9	祝福魔力药剂
Metadata/Items/Flasks/FlaskUtility1	宝钻药剂
Metadata/Items/Flasks/FlaskUtility10	石化药剂
Metadata/Items/Flasks/FlaskUtility11	海蓝药剂
Metadata/Items/Flasks/FlaskUtility12	迷雾药剂
Metadata/Items/Flasks/FlaskUtility13	硫磺药剂
Metadata/Items/Flasks/FlaskUtility14	真银药剂
Metadata/Items/Flasks/FlaskUtility15	灰岩药剂
Metadata/Items/Flasks/FlaskUtility16	黄金药剂
Metadata/Items/Flasks/FlaskUtility17	刚玉药剂
Metadata/Items/Flasks/FlaskUtility18	坚铁药剂
Metadata/Items/Flasks/FlaskUtility2	红玉药剂
Metadata/Items/Flasks/FlaskUtility3	蓝玉药剂
Metadata/Items/Flasks/FlaskUtility4	黄玉药剂
Metadata/Items/Flasks/FlaskUtility5	坚岩药剂
Metadata/Items/Flasks/FlaskUtility6	水银药剂
Metadata/Items/Flasks/FlaskUtility7	紫晶药剂
Metadata/Items/Flasks/FlaskUtility8	石英药剂
Metadata/Items/Flasks/FlaskUtility9	翠玉药剂
Metadata/Items/Gem/SkillGemCallMercenary	命令：来我身边！
Metadata/Items/Gems/SkillGemAbsolution	赦罪
Metadata/Items/Gems/SkillGemAbyssalCry	炼狱战吼
Metadata/Items/Gems/SkillGemAlchemistsMark	炼金师印记
Metadata/Items/Gems/SkillGemAmbush	伏击
Metadata/Items/Gems/SkillGemAncestralCry	先祖战吼
Metadata/Items/Gems/SkillGemAncestralWarchief	先祖战士长
Metadata/Items/Gems/SkillGemAncestralWarchiefRoyale	先祖战士长
Metadata/Items/Gems/SkillGemAnger	愤怒
Metadata/Items/Gems/SkillGemAnimateArmour	幻化守卫
Metadata/Items/Gems/SkillGemAnimateWeapon	幻化武器
Metadata/Items/Gems/SkillGemArc	电弧
Metadata/Items/Gems/SkillGemArcaneCloak	奥术斗篷
Metadata/Items/Gems/SkillGemArcanistBrand	奥法烙印
Metadata/Items/Gems/SkillGemArcticArmour	极地装甲
Metadata/Items/Gems/SkillGemArcticBreath	电光寒霜
Metadata/Items/Gems/SkillGemArcticBreathRoyale	电光寒霜
Metadata/Items/Gems/SkillGemArmageddonBrand	末日烙印
Metadata/Items/Gems/SkillGemArtilleryBallista	火力弩炮
Metadata/Items/Gems/SkillGemArtilleryBallistaRoyale	火力弩炮
Metadata/Items/Gems/SkillGemAutomation	自动化
Metadata/Items/Gems/SkillGemBackstab	背刺
Metadata/Items/Gems/SkillGemBallLightning	天雷之珠
Metadata/Items/Gems/SkillGemBallLightningRoyale	天雷之珠
Metadata/Items/Gems/SkillGemBarrage	弹幕
Metadata/Items/Gems/SkillGemBattlemagesCry	魔武战号
Metadata/Items/Gems/SkillGemBearTrap	捕熊陷阱
Metadata/Items/Gems/SkillGemBearTrapRoyale	捕熊陷阱
Metadata/Items/Gems/SkillGemBerserk	盛怒
Metadata/Items/Gems/SkillGemBladeBlast	乱剑穿心
Metadata/Items/Gems/SkillGemBladeBlastRoyale	乱剑穿心
Metadata/Items/Gems/SkillGemBladeTrap	剑刃陷阱
Metadata/Items/Gems/SkillGemBladeVortex	飞刃风暴
Metadata/Items/Gems/SkillGemBladeVortexRoyale	飞刃风暴
Metadata/Items/Gems/SkillGemBladefall	虚空刀雨
Metadata/Items/Gems/SkillGemBladefallRoyale	虚空刀雨
Metadata/Items/Gems/SkillGemBladestorm	剑刃风暴
Metadata/Items/Gems/SkillGemBladestormRoyale	剑刃风暴
Metadata/Items/Gems/SkillGemBlastRain	爆裂箭雨
Metadata/Items/Gems/SkillGemBlastRainRoyale	爆裂箭雨
Metadata/Items/Gems/SkillGemBlazingSalvo	怒炎穿心
Metadata/Items/Gems/SkillGemBlazingSalvoRoyale	怒炎穿心
Metadata/Items/Gems/SkillGemBlight	枯萎
Metadata/Items/Gems/SkillGemBlightRoyale	菌潮
Metadata/Items/Gems/SkillGemBlindingAura	盲目光环
Metadata/Items/Gems/SkillGemBlinkArrow	闪现射击
Metadata/Items/Gems/SkillGemBlinkArrowRoyale	闪现射击
Metadata/Items/Gems/SkillGemBloodAndSand	血与沙
Metadata/Items/Gems/SkillGemBloodAndSandRoyale	血与沙
Metadata/Items/Gems/SkillGemBloodOffering	生命奉献
Metadata/Items/Gems/SkillGemBloodRage	狂野怒火
Metadata/Items/Gems/SkillGemBloodreap	绝命之镰
Metadata/Items/Gems/SkillGemBloodreapRoyale	绝命之镰
Metadata/Items/Gems/SkillGemBoneLance	亵渎之矛
Metadata/Items/Gems/SkillGemBoneLanceRoyale	亵渎之矛
Metadata/Items/Gems/SkillGemBoneOffering	装甲奉献
Metadata/Items/Gems/SkillGemBoneshatter	七伤破
Metadata/Items/Gems/SkillGemBurningArrow	燃烧箭矢
Metadata/Items/Gems/SkillGemBurningArrowRoyale	燃烧箭矢
Metadata/Items/Gems/SkillGemCallOfTheWild	野性呼唤
Metadata/Items/Gems/SkillGemCallToArms	自动增助
Metadata/Items/Gems/SkillGemCaptureMonster	捕获魔物
Metadata/Items/Gems/SkillGemChainHook	钩链攻击
Metadata/Items/Gems/SkillGemChainHookRoyale	钩链攻击
Metadata/Items/Gems/SkillGemChannelledSnipe	狙击
Metadata/Items/Gems/SkillGemChargedAttack	刀刃乱舞
Metadata/Items/Gems/SkillGemChargedAttackRoyale	刀刃乱舞
Metadata/Items/Gems/SkillGemChargedDash	蓄力疾风闪
Metadata/Items/Gems/SkillGemChargedDashRoyale	蓄力疾风闪
Metadata/Items/Gems/SkillGemClarity	清晰
Metadata/Items/Gems/SkillGemClarityRoyale	清晰
Metadata/Items/Gems/SkillGemCleave	劈砍
Metadata/Items/Gems/SkillGemCleaveRoyale	劈砍
Metadata/Items/Gems/SkillGemCobraLash	毒蛇鞭击
Metadata/Items/Gems/SkillGemCobraLashRoyale	毒蛇鞭击
Metadata/Items/Gems/SkillGemColdResistAura	冰霜净化
Metadata/Items/Gems/SkillGemColdSnap	霜暴
Metadata/Items/Gems/SkillGemColdSnapRoyale	霜暴
Metadata/Items/Gems/SkillGemConductivity	导电
Metadata/Items/Gems/SkillGemConflagration	燃火箭雨
Metadata/Items/Gems/SkillGemConsecratedPath	奉献之路
Metadata/Items/Gems/SkillGemContagion	顽疾
Metadata/Items/Gems/SkillGemConversionTrap	迷魅陷阱
Metadata/Items/Gems/SkillGemConvocation	号召
Metadata/Items/Gems/SkillGemConvocationNew	号召
Metadata/Items/Gems/SkillGemCorpseEruption	火葬
Metadata/Items/Gems/SkillGemCorpseEruptionRoyale	火葬
Metadata/Items/Gems/SkillGemCorpseWarp	灵体转换
Metadata/Items/Gems/SkillGemCorruptingFever	腐灼热瘟
Metadata/Items/Gems/SkillGemCracklingLance	霹雳长枪
Metadata/Items/Gems/SkillGemCriticalWeakness	刺客印记
Metadata/Items/Gems/SkillGemCriticalWeaknessRoyale	刺客印记
Metadata/Items/Gems/SkillGemCyclone	旋风斩
Metadata/Items/Gems/SkillGemCycloneRoyale	旋风斩
Metadata/Items/Gems/SkillGemDamageInfusion	伤害灌注
Metadata/Items/Gems/SkillGemDamageOverTimeAura	怨毒光环
Metadata/Items/Gems/SkillGemDarkPact	黑暗交易
Metadata/Items/Gems/SkillGemDarkPactRoyale	黑暗交易
Metadata/Items/Gems/SkillGemDarkRitual	混沌之毒
Metadata/Items/Gems/SkillGemDash	冲刺
Metadata/Items/Gems/SkillGemDashRoyale	冲刺
Metadata/Items/Gems/SkillGemDeathAura	陨命光环
Metadata/Items/Gems/SkillGemDecoyTotem	诱饵图腾
Metadata/Items/Gems/SkillGemDefianceBanner	抗争之旗
Metadata/Items/Gems/SkillGemDesecrate	亵渎
Metadata/Items/Gems/SkillGemDesecrateRoyale	亵渎
Metadata/Items/Gems/SkillGemDestructiveLink	毁灭羁绊
Metadata/Items/Gems/SkillGemDetermination	坚定
Metadata/Items/Gems/SkillGemDetonateDead	爆灵术
Metadata/Items/Gems/SkillGemDetonateDeadRoyale	爆灵术
Metadata/Items/Gems/SkillGemDetonateMines	引爆地雷
Metadata/Items/Gems/SkillGemDevouringTotem	吞噬图腾
Metadata/Items/Gems/SkillGemDischarge	解放
Metadata/Items/Gems/SkillGemDiscipline	纪律
Metadata/Items/Gems/SkillGemDiscorectangleSlam	魔方之击
Metadata/Items/Gems/SkillGemDivineBlast	神圣冲击
Metadata/Items/Gems/SkillGemDivineRetribution	神圣报应
Metadata/Items/Gems/SkillGemDivineTempest	圣怨
Metadata/Items/Gems/SkillGemDivineTempestRoyale	神圣寒冰
Metadata/Items/Gems/SkillGemDominatingBlow	霸气之击
Metadata/Items/Gems/SkillGemDominatingBlowRoyale	霸气之击
Metadata/Items/Gems/SkillGemDoubleStrike	双重打击
Metadata/Items/Gems/SkillGemDreadBanner	恐怖之旗
Metadata/Items/Gems/SkillGemDualStrike	双持打击
Metadata/Items/Gems/SkillGemDualStrikeRoyale	双持打击
Metadata/Items/Gems/SkillGemEarthquake	震地
Metadata/Items/Gems/SkillGemEarthquakeRoyale	震地
Metadata/Items/Gems/SkillGemEarthshatter	尖刺战吼
Metadata/Items/Gems/SkillGemElementalHit	元素打击
Metadata/Items/Gems/SkillGemElementalHitRoyale	元素打击
Metadata/Items/Gems/SkillGemElementalProjectiles	元素投掷物
Metadata/Items/Gems/SkillGemElementalWeakness	元素要害
Metadata/Items/Gems/SkillGemElementalWeaknessRoyale	元素要害
Metadata/Items/Gems/SkillGemEnduringCry	坚决战吼
Metadata/Items/Gems/SkillGemEnduringCryRoyale	坚决战吼
Metadata/Items/Gems/SkillGemEnergyBlade	能量之刃
Metadata/Items/Gems/SkillGemEnfeeble	衰弱
Metadata/Items/Gems/SkillGemEnsnaringArrow	诱捕之箭
Metadata/Items/Gems/SkillGemEnsnaringArrowRoyale	诱捕之箭
Metadata/Items/Gems/SkillGemEnvy	嫉妒
Metadata/Items/Gems/SkillGemEssenceDrain	精华吸取
Metadata/Items/Gems/SkillGemEssenceDrainRoyale	灵魂吸取
Metadata/Items/Gems/SkillGemEtherealKnives	虚空匕首
Metadata/Items/Gems/SkillGemEtherealKnivesRoyale	虚空匕首
Metadata/Items/Gems/SkillGemEviscerate	剔骨
Metadata/Items/Gems/SkillGemExplosiveArrow	爆炸箭矢
Metadata/Items/Gems/SkillGemExplosiveArrowRoyale	爆炸箭矢
Metadata/Items/Gems/SkillGemExplosiveConcoction	爆破灵药
Metadata/Items/Gems/SkillGemExsanguinate	赤炼魔光
Metadata/Items/Gems/SkillGemEyeOfWinter	凛冬之眼
Metadata/Items/Gems/SkillGemFireBeam	灼热光线
Metadata/Items/Gems/SkillGemFireNovaMine	火屑地雷
Metadata/Items/Gems/SkillGemFireResistAura	火焰净化
Metadata/Items/Gems/SkillGemFireTrap	火焰陷阱
Metadata/Items/Gems/SkillGemFireTrapRoyale	火焰陷阱
Metadata/Items/Gems/SkillGemFireWeapon	烈焰武器
Metadata/Items/Gems/SkillGemFireball	火球
Metadata/Items/Gems/SkillGemFireballRoyale	火球
Metadata/Items/Gems/SkillGemFirestorm	烈炎风暴
Metadata/Items/Gems/SkillGemFirestormRoyale	烈炎风暴
Metadata/Items/Gems/SkillGemFlameDash	烈焰冲刺
Metadata/Items/Gems/SkillGemFlameDashRoyale	烈焰冲刺
Metadata/Items/Gems/SkillGemFlameLink	烈炎羁绊
Metadata/Items/Gems/SkillGemFlameTotem	圣焰图腾
Metadata/Items/Gems/SkillGemFlameTotemRoyale	圣焰图腾
Metadata/Items/Gems/SkillGemFlameWall	烈焰之墙
Metadata/Items/Gems/SkillGemFlameWhip	怒焰奔腾
Metadata/Items/Gems/SkillGemFlameblast	烈焰爆破
Metadata/Items/Gems/SkillGemFlamethrowerTrap	掷火陷阱
Metadata/Items/Gems/SkillGemFlamethrowerTrapRoyale	掷火陷阱
Metadata/Items/Gems/SkillGemFlammability	易燃
Metadata/Items/Gems/SkillGemFlammableShot	诱燃射击
Metadata/Items/Gems/SkillGemFleshAndStone	血肉与岩石
Metadata/Items/Gems/SkillGemFleshOffering	血肉奉献
Metadata/Items/Gems/SkillGemFlickerStrike	闪现打击
Metadata/Items/Gems/SkillGemForbiddenRite	禁断典仪
Metadata/Items/Gems/SkillGemFreezeMine	冰锥地雷
Metadata/Items/Gems/SkillGemFreezingPulse	冰霜脉冲
Metadata/Items/Gems/SkillGemFreezingPulseRoyale	冰霜脉冲
Metadata/Items/Gems/SkillGemFrenzy	狂怒
Metadata/Items/Gems/SkillGemFrostBlades	冰霜之刃
Metadata/Items/Gems/SkillGemFrostBladesRoyale	冰霜之刃
Metadata/Items/Gems/SkillGemFrostBolt	寒冰弹
Metadata/Items/Gems/SkillGemFrostBoltNova	漩涡
Metadata/Items/Gems/SkillGemFrostBoltNovaRoyale	漩涡
Metadata/Items/Gems/SkillGemFrostBoltRoyale	寒冰弹
Metadata/Items/Gems/SkillGemFrostBomb	寒霜爆
Metadata/Items/Gems/SkillGemFrostBombRoyale	寒霜爆
Metadata/Items/Gems/SkillGemFrostShield	冰霜护盾
Metadata/Items/Gems/SkillGemFrostWall	冰墙
Metadata/Items/Gems/SkillGemFrostbite	冻伤
Metadata/Items/Gems/SkillGemFrostblink	冰霜闪现
Metadata/Items/Gems/SkillGemFrostblinkRoyale	冰霜闪现
Metadata/Items/Gems/SkillGemFrozenLegion	冰封军团
Metadata/Items/Gems/SkillGemGalvanicField	电流场
Metadata/Items/Gems/SkillGemGeneralsCry	将军之吼
Metadata/Items/Gems/SkillGemGeneralsCryRoyale	将军之吼
Metadata/Items/Gems/SkillGemGlacialCascade	冰川之刺
Metadata/Items/Gems/SkillGemGlacialCascadeRoyale	冰川之刺
Metadata/Items/Gems/SkillGemGlacialHammer	冰霜之锤
Metadata/Items/Gems/SkillGemGlacialHammerRoyale	冰霜之锤
Metadata/Items/Gems/SkillGemGluttonyOfElements	元素饕餮
Metadata/Items/Gems/SkillGemGrace	优雅
Metadata/Items/Gems/SkillGemGroundSlam	裂地之击
Metadata/Items/Gems/SkillGemGroundSlamRoyale	裂地之击
Metadata/Items/Gems/SkillGemHaste	迅捷
Metadata/Items/Gems/SkillGemHatred	憎恨
Metadata/Items/Gems/SkillGemHeavyStrike	重击
Metadata/Items/Gems/SkillGemHeavyStrikeRoyale	重击
Metadata/Items/Gems/SkillGemHeraldOfAgony	苦痛之捷
Metadata/Items/Gems/SkillGemHeraldOfAsh	灰烬之捷
Metadata/Items/Gems/SkillGemHeraldOfIce	寒冰之捷
Metadata/Items/Gems/SkillGemHeraldOfPurity	纯净之捷
Metadata/Items/Gems/SkillGemHeraldOfThunder	闪电之捷
Metadata/Items/Gems/SkillGemHexblast	魔蛊爆炸
Metadata/Items/Gems/SkillGemHolyHammers	神圣之锤
Metadata/Items/Gems/SkillGemHolyStrike	神圣打击
Metadata/Items/Gems/SkillGemHydrosphere	水源法球
Metadata/Items/Gems/SkillGemHydrosphereRoyale	水源法球
Metadata/Items/Gems/SkillGemIceCrash	寒冰冲击
Metadata/Items/Gems/SkillGemIceCrashRoyale	寒冰冲击
Metadata/Items/Gems/SkillGemIceNova	冰霜新星
Metadata/Items/Gems/SkillGemIceNovaRoyale	冰霜新星
Metadata/Items/Gems/SkillGemIceShot	冰霜射击
Metadata/Items/Gems/SkillGemIceShotRoyale	冰霜射击
Metadata/Items/Gems/SkillGemIceSiphonTrap	虹吸陷阱
Metadata/Items/Gems/SkillGemIceSiphonTrapRoyale	虹吸陷阱
Metadata/Items/Gems/SkillGemIceSpear	冰矛
Metadata/Items/Gems/SkillGemIceSpearRoyale	冰矛
Metadata/Items/Gems/SkillGemIceTrap	冰冻陷阱
Metadata/Items/Gems/SkillGemIceTrapRoyale	冰冻陷阱
Metadata/Items/Gems/SkillGemIcefire	霜火
Metadata/Items/Gems/SkillGemIgnite	点燃
Metadata/Items/Gems/SkillGemImmortalCall	不朽怒嚎
Metadata/Items/Gems/SkillGemIncinerate	烧毁
Metadata/Items/Gems/SkillGemIncinerateRoyale	烧毁
Metadata/Items/Gems/SkillGemInfernalBlow	炼狱之击
Metadata/Items/Gems/SkillGemInfernalBlowRoyale	炼狱之击
Metadata/Items/Gems/SkillGemInfernalSwarm	地狱火群
Metadata/Items/Gems/SkillGemInfernalSweep	炼狱裂击
Metadata/Items/Gems/SkillGemIntimidatingCry	威吓战吼
Metadata/Items/Gems/SkillGemIntuitiveLink	直觉羁绊
Metadata/Items/Gems/SkillGemKineticBlast	力量爆破
Metadata/Items/Gems/SkillGemKineticBolt	念动飞箭
Metadata/Items/Gems/SkillGemKineticFusillade	念动齐射
Metadata/Items/Gems/SkillGemKineticRain	念动之雨
Metadata/Items/Gems/SkillGemLacerate	破空斩
Metadata/Items/Gems/SkillGemLacerateRoyale	破空斩
Metadata/Items/Gems/SkillGemLancingSteel	断金之刃
Metadata/Items/Gems/SkillGemLeapSlam	跃击
Metadata/Items/Gems/SkillGemLeapSlamRoyale	跃击
Metadata/Items/Gems/SkillGemLightningArrow	闪电箭矢
Metadata/Items/Gems/SkillGemLightningArrowRoyale	闪电箭矢
Metadata/Items/Gems/SkillGemLightningChannel	闪电链结
Metadata/Items/Gems/SkillGemLightningCircle	雷霆之环
Metadata/Items/Gems/SkillGemLightningConduit	闪电通道
Metadata/Items/Gems/SkillGemLightningResistAura	闪电净化
Metadata/Items/Gems/SkillGemLightningStrike	闪电打击
Metadata/Items/Gems/SkillGemLightningTendrils	电能释放
Metadata/Items/Gems/SkillGemLightningTendrilsRoyale	电能释放
Metadata/Items/Gems/SkillGemLightningTowerTrap	电塔陷阱
Metadata/Items/Gems/SkillGemLightningTowerTrapRoyale	电塔陷阱
Metadata/Items/Gems/SkillGemLightningTrap	闪电陷阱
Metadata/Items/Gems/SkillGemLightningTrapRoyale	闪电陷阱
Metadata/Items/Gems/SkillGemLightningWarp	闪电传送
Metadata/Items/Gems/SkillGemLightningWarpRoyale	闪电传送
Metadata/Items/Gems/SkillGemMagmaOrb	熔岩奔涌
Metadata/Items/Gems/SkillGemMagmaOrbRoyale	熔岩奔涌
Metadata/Items/Gems/SkillGemManaInfusedStaff	注魔长杖
Metadata/Items/Gems/SkillGemManabond	缚魔电场
Metadata/Items/Gems/SkillGemMeleeTotem	先祖卫士
Metadata/Items/Gems/SkillGemMeleeTotemRoyale	先祖卫士
Metadata/Items/Gems/SkillGemMirrorArrow	魅影射击
Metadata/Items/Gems/SkillGemMoltenShell	熔岩护盾
Metadata/Items/Gems/SkillGemMoltenStrike	熔岩之击
Metadata/Items/Gems/SkillGemMoltenStrikeRoyale	熔岩之击
Metadata/Items/Gems/SkillGemNewArcticArmour	极地装甲
Metadata/Items/Gems/SkillGemNewBladeVortex	新飞刃风暴
Metadata/Items/Gems/SkillGemNewPhaseRun	暗影迷踪
Metadata/Items/Gems/SkillGemNewPunishment	新惩戒
Metadata/Items/Gems/SkillGemNewShockNova	新式闪电新星
Metadata/Items/Gems/SkillGemNewVulnerability	脆弱
Metadata/Items/Gems/SkillGemNewVulnerabilityRoyale	脆弱
Metadata/Items/Gems/SkillGemOrbOfStorms	风暴漩涡
Metadata/Items/Gems/SkillGemPactOfBeidat	贝达特契约
Metadata/Items/Gems/SkillGemPactOfGhorr	咕尔契约
Metadata/Items/Gems/SkillGemPactOfKtash	科塔席契约
Metadata/Items/Gems/SkillGemPactOfLycia	莉西娅契约
Metadata/Items/Gems/SkillGemPenanceBrand	忏悔烙印
Metadata/Items/Gems/SkillGemPerforate	凿击
Metadata/Items/Gems/SkillGemPestilentStrike	致疫打击
Metadata/Items/Gems/SkillGemPetrifiedBlood	赤血凝结
Metadata/Items/Gems/SkillGemPhaseRun	暗影迷踪
Metadata/Items/Gems/SkillGemPhaseRunRoyale	暗影迷踪
Metadata/Items/Gems/SkillGemPhysCascadeTrap	震波陷阱
Metadata/Items/Gems/SkillGemPlagueBearer	灾难使徒
Metadata/Items/Gems/SkillGemPlaytestAttack	无穷之击
Metadata/Items/Gems/SkillGemPlaytestSlam	无穷猛击
Metadata/Items/Gems/SkillGemPlaytestSpell	无穷法术
Metadata/Items/Gems/SkillGemPoachersMark	盗猎者印记
Metadata/Items/Gems/SkillGemPoachersMarkRoyale	盗猎者印记
Metadata/Items/Gems/SkillGemPoisonArrow	腐蚀箭矢
Metadata/Items/Gems/SkillGemPoisonArrowRoyale	腐蚀箭矢
Metadata/Items/Gems/SkillGemPoisonousConcoction	毒爆灵药
Metadata/Items/Gems/SkillGemPortal	时空之门
Metadata/Items/Gems/SkillGemPowerSiphon	力量抽取
Metadata/Items/Gems/SkillGemPrecision	精准
Metadata/Items/Gems/SkillGemPrecisionRoyale	精准
Metadata/Items/Gems/SkillGemPride	尊严
Metadata/Items/Gems/SkillGemProjectileWeakness	狙击印记
Metadata/Items/Gems/SkillGemProtectiveLink	防御羁绊
Metadata/Items/Gems/SkillGemPuncture	放血
Metadata/Items/Gems/SkillGemPunctureRoyale	放血
Metadata/Items/Gems/SkillGemPunishment	惩戒
Metadata/Items/Gems/SkillGemPurge	定罪波
Metadata/Items/Gems/SkillGemPurgeRoyale	定罪波
Metadata/Items/Gems/SkillGemPurity	元素净化
Metadata/Items/Gems/SkillGemQuickstep	疾步
Metadata/Items/Gems/SkillGemRageVortex	怒火漩涡
Metadata/Items/Gems/SkillGemRainOfArrows	箭雨
Metadata/Items/Gems/SkillGemRainOfArrowsRoyale	箭雨
Metadata/Items/Gems/SkillGemRaiseSpectre	召唤灵体
Metadata/Items/Gems/SkillGemRaiseZombie	魔卫复苏
Metadata/Items/Gems/SkillGemRallyingCry	激励战吼
Metadata/Items/Gems/SkillGemReave	冲击波
Metadata/Items/Gems/SkillGemRecallBrands	烙印召回
Metadata/Items/Gems/SkillGemReckoning	落刃风暴
Metadata/Items/Gems/SkillGemRejuvenationTotem	回春图腾
Metadata/Items/Gems/SkillGemRejuvenationTotemRoyale	回春图腾
Metadata/Items/Gems/SkillGemRendingSteel	裂肉铁刃
Metadata/Items/Gems/SkillGemRighteousFire	正义之火
Metadata/Items/Gems/SkillGemRighteousLightning	正义怒雷
Metadata/Items/Gems/SkillGemRiposte	冰川盾袭
Metadata/Items/Gems/SkillGemRiptide	激流
Metadata/Items/Gems/SkillGemSanctify	净化烈焰
Metadata/Items/Gems/SkillGemSanctifyRoyale	净化烈焰
Metadata/Items/Gems/SkillGemScourgeArrow	天灾之箭
Metadata/Items/Gems/SkillGemScourgeArrowRoyale	天灾之箭
Metadata/Items/Gems/SkillGemSearingBond	灼热连接
Metadata/Items/Gems/SkillGemSearingBondRoyale	灼热连接
Metadata/Items/Gems/SkillGemSeismicCry	震地战吼
Metadata/Items/Gems/SkillGemShadowBlades	幻影之刃
Metadata/Items/Gems/SkillGemShatteringSteel	破碎铁刃
Metadata/Items/Gems/SkillGemShatteringSteelRoyale	破碎铁刃
Metadata/Items/Gems/SkillGemShieldCharge	重盾冲锋
Metadata/Items/Gems/SkillGemShieldChargeRoyale	重盾冲锋
Metadata/Items/Gems/SkillGemShieldCrush	盾牌碾压
Metadata/Items/Gems/SkillGemShieldOfLight	光明之盾
Metadata/Items/Gems/SkillGemShockNova	闪电新星
Metadata/Items/Gems/SkillGemShockNovaRoyale	闪烁新星
Metadata/Items/Gems/SkillGemShockwaveTotem	震波图腾
Metadata/Items/Gems/SkillGemShockwaveTotemRoyale	震波图腾
Metadata/Items/Gems/SkillGemShrapnelBallista	散射弩炮
Metadata/Items/Gems/SkillGemShrapnelShot	电光箭
Metadata/Items/Gems/SkillGemShrapnelShotRoyale	电光箭
Metadata/Items/Gems/SkillGemShrapnelTrap	爆炸陷阱
Metadata/Items/Gems/SkillGemSiegeBallista	攻城炮台
Metadata/Items/Gems/SkillGemSiegeBallistaRoyale	攻城炮台
Metadata/Items/Gems/SkillGemSigilOfPower	威能法印
Metadata/Items/Gems/SkillGemSlashTotem	先祖大剑师
Metadata/Items/Gems/SkillGemSmite	惩击
Metadata/Items/Gems/SkillGemSmiteRoyale	惩击
Metadata/Items/Gems/SkillGemSmokeMine	烟雾地雷
Metadata/Items/Gems/SkillGemSmokeMineRoyale	烟雾地雷
Metadata/Items/Gems/SkillGemSomaticShell	念动壁垒
Metadata/Items/Gems/SkillGemSoulLink	灵魂羁绊
Metadata/Items/Gems/SkillGemSoulrend	裂魂术
Metadata/Items/Gems/SkillGemSpark	电球
Metadata/Items/Gems/SkillGemSpectralHelix	灵幻旋斩
Metadata/Items/Gems/SkillGemSpectralSpinningWeapon	灵体武器
Metadata/Items/Gems/SkillGemSpellDamageAura	奋锐光环
Metadata/Items/Gems/SkillGemSpellslinger	法术节魔
Metadata/Items/Gems/SkillGemSpiritOffering	灵魂奉献
Metadata/Items/Gems/SkillGemSplitArrow	分裂箭矢
Metadata/Items/Gems/SkillGemSplittingSteel	分裂钢刃
Metadata/Items/Gems/SkillGemStaticStrike	充能打击
Metadata/Items/Gems/SkillGemStaticTether	静电锁链
Metadata/Items/Gems/SkillGemSteelskin	钢铁之肤
Metadata/Items/Gems/SkillGemStormBind	缚雷之纹
Metadata/Items/Gems/SkillGemStormBrand	风暴烙印
Metadata/Items/Gems/SkillGemStormBurst	裂风雷球
Metadata/Items/Gems/SkillGemStormCall	风暴呼唤
Metadata/Items/Gems/SkillGemStormCallRoyale	风暴呼唤
Metadata/Items/Gems/SkillGemStormRain	暴雨箭
Metadata/Items/Gems/SkillGemStormblastMine	雷暴地雷
Metadata/Items/Gems/SkillGemSummonCarrionGolem	召唤腐化魔像
Metadata/Items/Gems/SkillGemSummonChaosGolem	召唤混沌魔像
Metadata/Items/Gems/SkillGemSummonFlameGolem	召唤烈焰魔像
Metadata/Items/Gems/SkillGemSummonIceGolem	召唤寒冰魔像
Metadata/Items/Gems/SkillGemSummonLightningGolem	召唤闪电魔像
Metadata/Items/Gems/SkillGemSummonRagingSpirit	召唤愤怒狂灵
Metadata/Items/Gems/SkillGemSummonRagingSpiritRoyale	召唤愤怒狂灵
Metadata/Items/Gems/SkillGemSummonReaper	召唤追命死灵
Metadata/Items/Gems/SkillGemSummonRelic	召唤圣物
Metadata/Items/Gems/SkillGemSummonRockGolem	召唤巨石魔像
Metadata/Items/Gems/SkillGemSummonSkeletons	召唤魔侍
Metadata/Items/Gems/SkillGemSummonSkeletonsRoyale	召唤魔侍
Metadata/Items/Gems/SkillGemSummonSkitterbots	召唤飞掠者
Metadata/Items/Gems/SkillGemSunder	大地震击
Metadata/Items/Gems/SkillGemSunderRoyale	残烬
Metadata/Items/Gems/SkillGemSweep	神圣横扫
Metadata/Items/Gems/SkillGemSweepRoyale	横扫
Metadata/Items/Gems/SkillGemTectonicSlam	破釜一击
Metadata/Items/Gems/SkillGemTempestShield	暴风之盾
Metadata/Items/Gems/SkillGemTemporalChains	时空锁链
Metadata/Items/Gems/SkillGemTemporalRift	时空裂隙
Metadata/Items/Gems/SkillGemThrownShieldProjectile	灵盾投掷
Metadata/Items/Gems/SkillGemThrownShieldProjectileRoyale	灵盾投掷
Metadata/Items/Gems/SkillGemThrownWeapon	灵体投掷
Metadata/Items/Gems/SkillGemThrownWeaponRoyale	灵体投掷
Metadata/Items/Gems/SkillGemThunderstorm	雷霆风暴
Metadata/Items/Gems/SkillGemTornado	龙卷旋风
Metadata/Items/Gems/SkillGemTornadoShot	龙卷射击
Metadata/Items/Gems/SkillGemTouchOfGod	天谴之拳
Metadata/Items/Gems/SkillGemToxicRain	毒雨
Metadata/Items/Gems/SkillGemToxicRainRoyale	毒雨
Metadata/Items/Gems/SkillGemVaalAbsolution	瓦尔：赦罪
Metadata/Items/Gems/SkillGemVaalAncestralWarchief	瓦尔：先祖战士长
Metadata/Items/Gems/SkillGemVaalAnimateWeapon	瓦尔：幻化武器
Metadata/Items/Gems/SkillGemVaalArc	瓦尔：电弧
Metadata/Items/Gems/SkillGemVaalArcticArmour	瓦尔：极地装甲
Metadata/Items/Gems/SkillGemVaalBladeVortex	瓦尔：飞刃风暴
Metadata/Items/Gems/SkillGemVaalBlight	瓦尔：枯萎
Metadata/Items/Gems/SkillGemVaalBurningArrow	瓦尔：燃烧箭矢
Metadata/Items/Gems/SkillGemVaalCausticArrow	瓦尔：腐蚀箭矢
Metadata/Items/Gems/SkillGemVaalChargedAttack	瓦尔：刀刃乱舞
Metadata/Items/Gems/SkillGemVaalClarity	瓦尔：清晰
Metadata/Items/Gems/SkillGemVaalCleave	瓦尔：劈砍
Metadata/Items/Gems/SkillGemVaalColdResistAura	瓦尔：不净之冰
Metadata/Items/Gems/SkillGemVaalColdSnap	瓦尔：霜暴
Metadata/Items/Gems/SkillGemVaalCyclone	瓦尔：旋风斩
Metadata/Items/Gems/SkillGemVaalDetonateDead	瓦尔：爆灵术
Metadata/Items/Gems/SkillGemVaalDiscipline	瓦尔：纪律
Metadata/Items/Gems/SkillGemVaalDomination	瓦尔：霸气之击
Metadata/Items/Gems/SkillGemVaalDoubleStrike	瓦尔：双重打击
Metadata/Items/Gems/SkillGemVaalEarthquake	瓦尔：震地
Metadata/Items/Gems/SkillGemVaalFireResistAura	瓦尔：不净之火
Metadata/Items/Gems/SkillGemVaalFireTrap	瓦尔：火焰陷阱
Metadata/Items/Gems/SkillGemVaalFireball	瓦尔：火球
Metadata/Items/Gems/SkillGemVaalFirestorm	瓦尔：烈炎风暴
Metadata/Items/Gems/SkillGemVaalFlameblast	瓦尔：烈焰爆破
Metadata/Items/Gems/SkillGemVaalFleshOffering	瓦尔：血肉奉献
Metadata/Items/Gems/SkillGemVaalFlickerStrike	瓦尔：闪现打击
Metadata/Items/Gems/SkillGemVaalGlacialHammer	瓦尔：冰霜之锤
Metadata/Items/Gems/SkillGemVaalGrace	瓦尔：优雅
Metadata/Items/Gems/SkillGemVaalGroundSlam	瓦尔：裂地之击
Metadata/Items/Gems/SkillGemVaalHaste	瓦尔：迅捷
Metadata/Items/Gems/SkillGemVaalHeavyStrike	瓦尔：重击
Metadata/Items/Gems/SkillGemVaalIceNova	瓦尔：冰霜新星
Metadata/Items/Gems/SkillGemVaalIceShot	瓦尔：冰霜射击
Metadata/Items/Gems/SkillGemVaalImmortalCall	瓦尔：不朽怒嚎
Metadata/Items/Gems/SkillGemVaalLightningArrow	瓦尔：闪电箭矢
Metadata/Items/Gems/SkillGemVaalLightningResistAura	瓦尔：不净之雷
Metadata/Items/Gems/SkillGemVaalLightningStrike	瓦尔：闪电打击
Metadata/Items/Gems/SkillGemVaalLightningTrap	瓦尔：闪电陷阱
Metadata/Items/Gems/SkillGemVaalLightningWarp	瓦尔：闪电传送
Metadata/Items/Gems/SkillGemVaalMoltenShell	瓦尔：熔岩护盾
Metadata/Items/Gems/SkillGemVaalMoltenStrike	瓦尔：熔岩之击
Metadata/Items/Gems/SkillGemVaalPortal	瓦尔：裂隙
Metadata/Items/Gems/SkillGemVaalPowerSiphon	瓦尔：力量抽取
Metadata/Items/Gems/SkillGemVaalRainOfArrows	瓦尔：箭雨
Metadata/Items/Gems/SkillGemVaalReap	瓦尔：绝命之镰
Metadata/Items/Gems/SkillGemVaalReave	瓦尔：冲击波
Metadata/Items/Gems/SkillGemVaalRejuvenationTotem	瓦尔：回春图腾
Metadata/Items/Gems/SkillGemVaalRighteousFire	瓦尔：正义之火
Metadata/Items/Gems/SkillGemVaalSmite	瓦尔：惩击
Metadata/Items/Gems/SkillGemVaalSpark	瓦尔：电球
Metadata/Items/Gems/SkillGemVaalSplitArrow	瓦尔：分裂箭矢
Metadata/Items/Gems/SkillGemVaalStormCall	瓦尔：风暴呼唤
Metadata/Items/Gems/SkillGemVaalSummonSkeletons	瓦尔：召唤魔侍
Metadata/Items/Gems/SkillGemVaalSweep	瓦尔：横扫
Metadata/Items/Gems/SkillGemVaalThrownWeapon	瓦尔：灵体投掷
Metadata/Items/Gems/SkillGemVaalVenomGyre	瓦尔：剧毒旋风
Metadata/Items/Gems/SkillGemVaalVolcanicFissure	瓦尔：火山裂缝
Metadata/Items/Gems/SkillGemVampiricLink	血灵羁绊
Metadata/Items/Gems/SkillGemVengeance	粉碎重拳
Metadata/Items/Gems/SkillGemVengefulCry	复仇咆哮
Metadata/Items/Gems/SkillGemVenomGyre	剧毒旋风
Metadata/Items/Gems/SkillGemVenomGyreRoyale	剧毒旋风
Metadata/Items/Gems/SkillGemVigilantStrike	戒备打击
Metadata/Items/Gems/SkillGemViperStrike	毒蛇打击
Metadata/Items/Gems/SkillGemViperStrikeRoyale	毒蛇打击
Metadata/Items/Gems/SkillGemVitality	活力
Metadata/Items/Gems/SkillGemVitalityRoyale	活力
Metadata/Items/Gems/SkillGemVoidSphere	虚空法球
Metadata/Items/Gems/SkillGemVoidSphereRoyale	虚空法球
Metadata/Items/Gems/SkillGemVolatileDead	灵体火球
Metadata/Items/Gems/SkillGemVolcanicFissure	火山裂缝
Metadata/Items/Gems/SkillGemVoltaxicBurst	雷电魔爆
Metadata/Items/Gems/SkillGemVortexMine	漩涡地雷
Metadata/Items/Gems/SkillGemVulnerability	绝望
Metadata/Items/Gems/SkillGemVulnerabilityRoyale	绝望
Metadata/Items/Gems/SkillGemWallOfForce	力场之墙
Metadata/Items/Gems/SkillGemWandTeleport	法杖传送
Metadata/Items/Gems/SkillGemWarBanner	战旗
Metadata/Items/Gems/SkillGemWarlordsMark	督军印记
Metadata/Items/Gems/SkillGemWarlordsMarkRoyale	督军印记
Metadata/Items/Gems/SkillGemWhirlingBlades	回旋之刃
Metadata/Items/Gems/SkillGemWhirlingBladesRoyale	回旋之刃
Metadata/Items/Gems/SkillGemWildStrike	野性打击
Metadata/Items/Gems/SkillGemWildStrikeRoyale	野性打击
Metadata/Items/Gems/SkillGemWinterOrb	寒冬宝珠
Metadata/Items/Gems/SkillGemWintertideBrand	冬潮烙印
Metadata/Items/Gems/SkillGemWither	死亡凋零
Metadata/Items/Gems/SkillGemWitheringStep	凋零步
Metadata/Items/Gems/SkillGemWrath	雷霆
Metadata/Items/Gems/SupportGemAddedChaosDamage	附加混沌伤害（辅）
Metadata/Items/Gems/SupportGemAddedChaosDamagePlus	附加混沌伤害（强辅）
Metadata/Items/Gems/SupportGemAddedColdDamage	附加冰霜伤害（辅）
Metadata/Items/Gems/SupportGemAddedColdDamagePlus	附加冰霜伤害（强辅）
Metadata/Items/Gems/SupportGemAddedColdDamageRoyale	附加冰霜伤害（辅）
Metadata/Items/Gems/SupportGemAddedFireDamage	附加火焰伤害（辅）
Metadata/Items/Gems/SupportGemAddedFireDamagePlus	附加火焰伤害（强辅）
Metadata/Items/Gems/SupportGemAddedLightningDamage	附加闪电伤害（辅）
Metadata/Items/Gems/SupportGemAddedLightningDamagePlus	附加闪电伤害（强辅）
Metadata/Items/Gems/SupportGemAddedLightningDamageRoyale	附加闪电伤害（辅）
Metadata/Items/Gems/SupportGemAdditionalAccuracy	额外命中（辅）
Metadata/Items/Gems/SupportGemAdditionalLevel	赋予（辅）
Metadata/Items/Gems/SupportGemAdditionalQuality	增幅（辅）
Metadata/Items/Gems/SupportGemAdditionalXP	启蒙（辅）
Metadata/Items/Gems/SupportGemAncestralCallPlus	先祖召唤（强辅）
Metadata/Items/Gems/SupportGemAnnihilation	抹灭（辅）
Metadata/Items/Gems/SupportGemArcaneSurge	秘术增强（辅）
Metadata/Items/Gems/SupportGemArchmage	大法师（辅）
Metadata/Items/Gems/SupportGemArrowNova	箭矢新星（辅）
Metadata/Items/Gems/SupportGemArrowNovaPlus	箭矢新星（强辅）
Metadata/Items/Gems/SupportGemArrowNovaRoyale	箭矢新星（辅）
Metadata/Items/Gems/SupportGemBarrage	弹幕（辅）
Metadata/Items/Gems/SupportGemBehead	斩首（辅）
Metadata/Items/Gems/SupportGemBlasphemy	诅咒光环（辅）
Metadata/Items/Gems/SupportGemBlasphemyPlus	渎神（强辅）
Metadata/Items/Gems/SupportGemBlasphemyRoyale	渎神（辅）
Metadata/Items/Gems/SupportGemBlessedCall	祝福呼唤（辅）
Metadata/Items/Gems/SupportGemBlind	致盲（辅）
Metadata/Items/Gems/SupportGemBlindRoyale	盲目（辅）
Metadata/Items/Gems/SupportGemBlockChanceReduction	减少格挡几率（辅）
Metadata/Items/Gems/SupportGemBloodMagic	赤嚣（辅）
Metadata/Items/Gems/SupportGemBloodlust	血怒（辅）
Metadata/Items/Gems/SupportGemBloodsoakedBanner	血染旗帜（辅）
Metadata/Items/Gems/SupportGemBloodthirst	血气（辅）
Metadata/Items/Gems/SupportGemBonechill	彻骨（辅）
Metadata/Items/Gems/SupportGemBonespire	白骨尖塔（辅）
Metadata/Items/Gems/SupportGemBrutality	残暴（辅）
Metadata/Items/Gems/SupportGemBrutalityPlus	残暴（强辅）
Metadata/Items/Gems/SupportGemBurningDamagePlus	增加燃烧伤害（强辅）
Metadata/Items/Gems/SupportGemCastOnCrit	暴击时施放（辅）
Metadata/Items/Gems/SupportGemCastOnCritPlus	暴击时施放（强辅）
Metadata/Items/Gems/SupportGemCastOnDamageTaken	受伤时施放（辅）
Metadata/Items/Gems/SupportGemCastOnDeath	死亡时施放（辅）
Metadata/Items/Gems/SupportGemCastOnDeathRoyale	死亡时施放（辅）
Metadata/Items/Gems/SupportGemCastOnKill	近战击败时施放（辅）
Metadata/Items/Gems/SupportGemCastOnStunned	晕眩时施放（辅）
Metadata/Items/Gems/SupportGemCastOnWardBreak	结界破碎时释放（辅）
Metadata/Items/Gems/SupportGemCastWhileChannelling	吟唱时施放（辅）
Metadata/Items/Gems/SupportGemCastWhileChannellingPlus	吟唱时施放（强辅）
Metadata/Items/Gems/SupportGemCastWhileChannellingRoyale	吟唱时施放（辅）
Metadata/Items/Gems/SupportGemChain	连锁（辅）
Metadata/Items/Gems/SupportGemChainPlus	连锁（强辅）
Metadata/Items/Gems/SupportGemChanceToBleed	几率流血（辅）
Metadata/Items/Gems/SupportGemChanceToBleedRoyale	流血几率（辅）
Metadata/Items/Gems/SupportGemChanceToFlee	几率逃跑（辅）
Metadata/Items/Gems/SupportGemChanceToIgnite	几率点燃（辅）
Metadata/Items/Gems/SupportGemChaosAttacks	凋零之触（辅）
Metadata/Items/Gems/SupportGemChargedMines	充能地雷（辅）
Metadata/Items/Gems/SupportGemCloseCombat	近战（辅）
Metadata/Items/Gems/SupportGemClusterTrap	散弹陷阱（辅）
Metadata/Items/Gems/SupportGemColdPenetration	冰霜穿透（辅）
Metadata/Items/Gems/SupportGemColdPenetrationPlus	冰霜穿透（强辅）
Metadata/Items/Gems/SupportGemColdToFire	寒冰转烈焰（辅）
Metadata/Items/Gems/SupportGemCompanionship	忠诚伙伴（辅）
Metadata/Items/Gems/SupportGemConcentratedEffect	集中效应（辅）
Metadata/Items/Gems/SupportGemConcentratedEffectRoyale	集中效应（辅）
Metadata/Items/Gems/SupportGemCongregation	亡灵大军（辅）
Metadata/Items/Gems/SupportGemControlledBlaze	精准炽炎（辅）
Metadata/Items/Gems/SupportGemControlledDestruction	精准破坏（辅）
Metadata/Items/Gems/SupportGemControlledDestructionPlus	精准破坏（强辅）
Metadata/Items/Gems/SupportGemCooldownRecovery	冷却回复（辅）
Metadata/Items/Gems/SupportGemCorruptingCry	腐化战吼（辅）
Metadata/Items/Gems/SupportGemCruelty	凌厉（辅）
Metadata/Items/Gems/SupportGemCrustaceousGrasp	冰电奔涌（辅）
Metadata/Items/Gems/SupportGemCrystalfall	水晶陨落（辅）
Metadata/Items/Gems/SupportGemCullTheWeak	弱肉强食（辅）
Metadata/Items/Gems/SupportGemCullingStrike	终结（辅）
Metadata/Items/Gems/SupportGemCurseOnHit	蛊咒（辅）
Metadata/Items/Gems/SupportGemCurseOnHitPlus	蛊咒（强辅）
Metadata/Items/Gems/SupportGemCursedGround	诅咒之地（辅）
Metadata/Items/Gems/SupportGemDamageAgainstChilled	急冻（辅）
Metadata/Items/Gems/SupportGemDeadlyAilments	致命异常状态（辅）
Metadata/Items/Gems/SupportGemDeadlyAilmentsPlus	致命异常状态（强辅）
Metadata/Items/Gems/SupportGemDeathmark	掠食（辅）
Metadata/Items/Gems/SupportGemDecay	腐蚀（辅）
Metadata/Items/Gems/SupportGemDevour	吞噬（辅）
Metadata/Items/Gems/SupportGemDivineBlessing	神圣祝福（辅）
Metadata/Items/Gems/SupportGemDivineSentinel	神圣哨兵（辅）
Metadata/Items/Gems/SupportGemEarthbreaker	裂地之灵（辅）
Metadata/Items/Gems/SupportGemEclipse	月蚀（辅）
Metadata/Items/Gems/SupportGemEdify	启发（辅）
Metadata/Items/Gems/SupportGemEfficacy	效能（辅）
Metadata/Items/Gems/SupportGemEldritchBlasphemy	古神亵渎（辅）
Metadata/Items/Gems/SupportGemElementalFocus	元素集中（辅）
Metadata/Items/Gems/SupportGemElementalFocusPlus	元素集中（强辅）
Metadata/Items/Gems/SupportGemElementalPenetration	元素穿透（辅）
Metadata/Items/Gems/SupportGemElementalProliferation	元素扩散（辅）
Metadata/Items/Gems/SupportGemEmpowerPlus	赋予（强辅）
Metadata/Items/Gems/SupportGemEnduranceChargeOnMeleeStun	近战击晕获得耐力球（辅）
Metadata/Items/Gems/SupportGemEnergyShieldLeech	能量偷取（辅）
Metadata/Items/Gems/SupportGemEnhancePlus	增幅（强辅）
Metadata/Items/Gems/SupportGemEnlightenPlus	启蒙（强辅）
Metadata/Items/Gems/SupportGemEternalBlessing	永恒祝福 （辅）
Metadata/Items/Gems/SupportGemExcommunicate	神圣驱逐（辅）
Metadata/Items/Gems/SupportGemExemplar	英勇典范（辅）
Metadata/Items/Gems/SupportGemExpertRetaliation	专擅反击（辅）
Metadata/Items/Gems/SupportGemFasterAttack	快速攻击（辅）
Metadata/Items/Gems/SupportGemFasterAttackRoyale	快速攻击（辅）
Metadata/Items/Gems/SupportGemFasterCast	快速施法（辅）
Metadata/Items/Gems/SupportGemFasterCastRoyale	快速施法（辅）
Metadata/Items/Gems/SupportGemFasterProjectiles	快速投射（辅）
Metadata/Items/Gems/SupportGemFasterProjectilesRoyale	快速投射（辅）
Metadata/Items/Gems/SupportGemFeedingFrenzy	狂噬（辅）
Metadata/Items/Gems/SupportGemFirePenetration	火焰穿透（辅）
Metadata/Items/Gems/SupportGemFirePenetrationPlus	火焰穿透（强辅）
Metadata/Items/Gems/SupportGemFissure	裂缝（辅）
Metadata/Items/Gems/SupportGemFistOfWar	战争铁拳（辅）
Metadata/Items/Gems/SupportGemFistOfWarRoyale	战争铁拳（辅）
Metadata/Items/Gems/SupportGemFlamewood	焚木烈火（辅）
Metadata/Items/Gems/SupportGemFocusedBallista	弩炮集火（辅）
Metadata/Items/Gems/SupportGemFocusedChannelling	专注吟唱（辅）
Metadata/Items/Gems/SupportGemFork	分裂（辅）
Metadata/Items/Gems/SupportGemForkPlus	分裂（强辅）
Metadata/Items/Gems/SupportGemFortify	护体（辅）
Metadata/Items/Gems/SupportGemFortifyRoyale	护体（辅）
Metadata/Items/Gems/SupportGemFoulgrasp	邪秽之握（辅）
Metadata/Items/Gems/SupportGemFrenzyChargeOnSlayingFrozenEnemy	霜咬（辅）
Metadata/Items/Gems/SupportGemFrenzyPowerOnTrapTrigger	充能陷阱（辅）
Metadata/Items/Gems/SupportGemFreshMeat	鲜肉（辅）
Metadata/Items/Gems/SupportGemFrigidBond	冰冽连接（辅）
Metadata/Items/Gems/SupportGemFrostmage	寒霜法师（辅）
Metadata/Items/Gems/SupportGemGenerosity	和善（辅）
Metadata/Items/Gems/SupportGemGenerosityPlus	和善（强辅）
Metadata/Items/Gems/SupportGemGluttony	暴食（辅）
Metadata/Items/Gems/SupportGemGreaterAncestralCall	高阶先祖召唤（辅）
Metadata/Items/Gems/SupportGemGreaterChain	高阶连锁（辅）
Metadata/Items/Gems/SupportGemGreaterDevour	高阶吞噬（辅）
Metadata/Items/Gems/SupportGemGreaterFork	高阶分裂（辅）
Metadata/Items/Gems/SupportGemGreaterKineticInstability	高阶念动失稳（辅）
Metadata/Items/Gems/SupportGemGreaterMultipleProjectiles	高阶多重投射（辅）
Metadata/Items/Gems/SupportGemGreaterMultipleProjectilesPlus	高阶多重投射（强辅）
Metadata/Items/Gems/SupportGemGreaterMultistrike	高阶多重打击（辅）
Metadata/Items/Gems/SupportGemGreaterSpellCascade	高阶多重范围施法（辅）
Metadata/Items/Gems/SupportGemGreaterSpellEcho	高阶施法回响（辅）
Metadata/Items/Gems/SupportGemGreaterUnleash	高阶释出（辅）
Metadata/Items/Gems/SupportGemGreaterVolley	高阶齐射（辅）
Metadata/Items/Gems/SupportGemGuardiansBlessing	守卫祝福（辅）
Metadata/Items/Gems/SupportGemHallow	圣化（辅）
Metadata/Items/Gems/SupportGemHandcastAnticipation	释出（辅）
Metadata/Items/Gems/SupportGemHandcastAnticipationRoyale	释出（辅）
Metadata/Items/Gems/SupportGemHandcastSpellBoost	法术凝聚（辅）
Metadata/Items/Gems/SupportGemHarrowingThrong	亡灵大军（辅）
Metadata/Items/Gems/SupportGemHexBloom	魔蛊绽放（辅）
Metadata/Items/Gems/SupportGemHexpass	魔蛊通道（辅）
Metadata/Items/Gems/SupportGemHextoad	魔蛊蟾蜍（辅）
Metadata/Items/Gems/SupportGemHighImpactMineSupport	高爆地雷（辅）
Metadata/Items/Gems/SupportGemHiveborn	裂隙虫群（辅）
Metadata/Items/Gems/SupportGemIgniteProliferation	点燃扩散（辅）
Metadata/Items/Gems/SupportGemImmolate	献祭（辅）
Metadata/Items/Gems/SupportGemImpale	穿刺（辅）
Metadata/Items/Gems/SupportGemImpendingDoom	末日将至（辅）
Metadata/Items/Gems/SupportGemImpendingDoomRoyale	末日将至（辅）
Metadata/Items/Gems/SupportGemIncreasedAreaOfEffect	增大范围（辅）
Metadata/Items/Gems/SupportGemIncreasedAreaOfEffectPlus	增大范围（强辅）
Metadata/Items/Gems/SupportGemIncreasedAreaOfEffectRoyale	增大范围（辅）
Metadata/Items/Gems/SupportGemIncreasedBurningDamage	增加燃烧伤害（辅）
Metadata/Items/Gems/SupportGemIncreasedCriticalDamage	提高暴击伤害（辅）
Metadata/Items/Gems/SupportGemIncreasedCriticalStrikes	提高暴击几率（辅）
Metadata/Items/Gems/SupportGemIncreasedCriticalStrikesRoyale	提高暴击（辅）
Metadata/Items/Gems/SupportGemIncreasedDuration	持续时间总增（辅）
Metadata/Items/Gems/SupportGemIncreasedDurationRoyale	延长时间（辅）
Metadata/Items/Gems/SupportGemInfernalLegion	炎军（辅）
Metadata/Items/Gems/SupportGemInvention	发明（辅）
Metadata/Items/Gems/SupportGemInvertTheRules	逆转规则（辅）
Metadata/Items/Gems/SupportGemIronGrip	钢铁之握（辅）
Metadata/Items/Gems/SupportGemIronWill	钢铁意志（辅）
Metadata/Items/Gems/SupportGemItemQuantity	物品数量增幅（辅）
Metadata/Items/Gems/SupportGemItemRarity	物品稀有度增幅（辅）
Metadata/Items/Gems/SupportGemKineticInstability	念动失稳（辅）
Metadata/Items/Gems/SupportGemKnockback	击退（辅）
Metadata/Items/Gems/SupportGemKnockbackRoyale	击退（辅）
Metadata/Items/Gems/SupportGemLesserMultipleProjectiles	多重投射（辅）
Metadata/Items/Gems/SupportGemLesserMultipleProjectilesRoyale	多重投射（辅）
Metadata/Items/Gems/SupportGemLesserPoison	低阶毒化（辅）
Metadata/Items/Gems/SupportGemLethalDose	致死剂量（辅）
Metadata/Items/Gems/SupportGemLifeGainOnHit	击中生命回复（辅）
Metadata/Items/Gems/SupportGemLifeLeech	生命偷取（辅）
Metadata/Items/Gems/SupportGemLifetap	赤炼（辅）
Metadata/Items/Gems/SupportGemLifetapRoyale	赤炼（辅）
Metadata/Items/Gems/SupportGemLightningPenetration	闪电穿透（辅）
Metadata/Items/Gems/SupportGemLightningPenetrationPlus	闪电穿透（强辅）
Metadata/Items/Gems/SupportGemLivingLightning	活体闪电（辅）
Metadata/Items/Gems/SupportGemLocusMine	核心地雷（辅）
Metadata/Items/Gems/SupportGemMachinations	诡诈阴谋（辅）
Metadata/Items/Gems/SupportGemMagnetism	磁力（辅）
Metadata/Items/Gems/SupportGemMaim	瘫痪（辅）
Metadata/Items/Gems/SupportGemMaimRoyale	瘫痪（辅）
Metadata/Items/Gems/SupportGemManaLeech	魔力偷取（辅）
Metadata/Items/Gems/SupportGemManaforgedArrows	法铸箭矢（辅）
Metadata/Items/Gems/SupportGemMarkOnHit	击中时施加印记（辅）
Metadata/Items/Gems/SupportGemMeatShield	肉盾（辅）
Metadata/Items/Gems/SupportGemMeleeDamageOnFullLife	满血伤害（辅）
Metadata/Items/Gems/SupportGemMeleePhysicalDamage	近战物理伤害（辅）
Metadata/Items/Gems/SupportGemMeleePhysicalDamagePlus	近战物理伤害（强辅）
Metadata/Items/Gems/SupportGemMeleeSplash	近战伤害扩散（辅）
Metadata/Items/Gems/SupportGemMeleeSplashPlus	近战伤害扩散（强辅）
Metadata/Items/Gems/SupportGemMeleeSplashRoyale	近战伤害扩散（辅）
Metadata/Items/Gems/SupportGemMinefield	地雷网（辅）
Metadata/Items/Gems/SupportGemMinionDamage	召唤生物伤害（辅）
Metadata/Items/Gems/SupportGemMinionDamagePlus	召唤生物伤害（强辅）
Metadata/Items/Gems/SupportGemMinionLife	召唤生物生命（辅）
Metadata/Items/Gems/SupportGemMinionPact	神圣宗派（辅）
Metadata/Items/Gems/SupportGemMinionSpeed	召唤生物速度（辅）
Metadata/Items/Gems/SupportGemMirageArcher	幻影射手（辅）
Metadata/Items/Gems/SupportGemMultiTotem	多重图腾（辅）
Metadata/Items/Gems/SupportGemMultiTotemRoyale	多重图腾（辅）
Metadata/Items/Gems/SupportGemMultiTrap	多重陷阱（辅）
Metadata/Items/Gems/SupportGemMulticast	施法回响（辅）
Metadata/Items/Gems/SupportGemMulticastRoyale	法术回响（辅）
Metadata/Items/Gems/SupportGemMultistrike	多重打击（辅）
Metadata/Items/Gems/SupportGemMultistrikePlus	多重打击（强辅）
Metadata/Items/Gems/SupportGemMultistrikeRoyale	多重打击（辅）
Metadata/Items/Gems/SupportGemNightblade	夜刃（辅）
Metadata/Items/Gems/SupportGemOnslaught	动量（辅）
Metadata/Items/Gems/SupportGemOnslaughtOnSlayingShockedEnemy	闪电支配（辅）
Metadata/Items/Gems/SupportGemOvercharge	过载（辅）
Metadata/Items/Gems/SupportGemOverexertion	超能增助（辅）
Metadata/Items/Gems/SupportGemOverheat	过热（辅）
Metadata/Items/Gems/SupportGemOverloadedIntensity	过载强度（辅）
Metadata/Items/Gems/SupportGemPacifism	和平主义（辅）
Metadata/Items/Gems/SupportGemParallelProjectiles	齐射（辅）
Metadata/Items/Gems/SupportGemParallelProjectilesRoyale	齐射（辅）
Metadata/Items/Gems/SupportGemPhysicalProjectileAttackDamage	邪恶投掷（辅）
Metadata/Items/Gems/SupportGemPhysicalToLightning	物理转闪电（辅）
Metadata/Items/Gems/SupportGemPierce	穿透（辅）
Metadata/Items/Gems/SupportGemPinpoint	会心一击（辅）
Metadata/Items/Gems/SupportGemPointBlank	零点射击（辅）
Metadata/Items/Gems/SupportGemPointBlankRoyale	零点射击（辅）
Metadata/Items/Gems/SupportGemPoison	毒化（辅）
Metadata/Items/Gems/SupportGemPowerChargeOnCrit	暴击获得暴击球（辅）
Metadata/Items/Gems/SupportGemPrismaticBurst	棱光魔爆（辅）
Metadata/Items/Gems/SupportGemPulverise	粉碎（辅）
Metadata/Items/Gems/SupportGemPyre	燃焰（辅）
Metadata/Items/Gems/SupportGemRage	怒火（辅）
Metadata/Items/Gems/SupportGemRageRoyale	怒火（辅）
Metadata/Items/Gems/SupportGemRangedAttackTotem	弩炮图腾（辅）
Metadata/Items/Gems/SupportGemRangedAttackTotemRoyale	弩炮图腾（辅）
Metadata/Items/Gems/SupportGemRapidDecay	极速腐化（辅）
Metadata/Items/Gems/SupportGemReducedDuration	持续时间总降（辅）
Metadata/Items/Gems/SupportGemReducedDurationRoyale	缩短时间（辅）
Metadata/Items/Gems/SupportGemReducedMana	启迪（辅）
Metadata/Items/Gems/SupportGemRemoteMine	链爆地雷（辅）
Metadata/Items/Gems/SupportGemReturningProjectiles	投射物归返（辅）
Metadata/Items/Gems/SupportGemRupture	残破（辅）
Metadata/Items/Gems/SupportGemRuthless	无情（辅）
Metadata/Items/Gems/SupportGemSacredWisps	圣洁鬼灵（辅）
Metadata/Items/Gems/SupportGemSacrifice	牺牲（辅）
Metadata/Items/Gems/SupportGemSadism	凌虐（辅）
Metadata/Items/Gems/SupportGemScornfulHerald	蔑视使者（辅）
Metadata/Items/Gems/SupportGemSecondWind	助力之风（辅）
Metadata/Items/Gems/SupportGemSecondWindRoyale	助力之风（辅）
Metadata/Items/Gems/SupportGemShockwave	震波（辅）
Metadata/Items/Gems/SupportGemSlowerProjectiles	投射物减速（辅）
Metadata/Items/Gems/SupportGemSpellCascade	多重范围施法（辅）
Metadata/Items/Gems/SupportGemSpellCascadePlus	多重范围施法（强辅）
Metadata/Items/Gems/SupportGemSpellCascadeRoyale	多重范围施法（辅）
Metadata/Items/Gems/SupportGemSpellEchoPlus	施法回响（强辅）
Metadata/Items/Gems/SupportGemSpellTotem	法术图腾（辅）
Metadata/Items/Gems/SupportGemSpellTotemRoyale	法术图腾（辅）
Metadata/Items/Gems/SupportGemSpellblade	碎影魔刃（辅）
Metadata/Items/Gems/SupportGemSpiritStrike	先祖召唤（辅）
Metadata/Items/Gems/SupportGemSpiritStrikeRoyale	先祖召唤（辅）
Metadata/Items/Gems/SupportGemSplit	投射物分裂（辅）
Metadata/Items/Gems/SupportGemStormBarrier	灌能吟唱（辅）
Metadata/Items/Gems/SupportGemStun	击晕（辅）
Metadata/Items/Gems/SupportGemStunRoyale	眩晕（辅）
Metadata/Items/Gems/SupportGemSummonElementalResistance	元素大军（辅）
Metadata/Items/Gems/SupportGemSummonGhostOnKill	召唤幻影（辅）
Metadata/Items/Gems/SupportGemSummonGhostOnKillRoyale	召唤幻影（辅）
Metadata/Items/Gems/SupportGemSwiftAfflictionPlus	极速腐化（强辅）
Metadata/Items/Gems/SupportGemSwiftAssembly	迅整（辅）
Metadata/Items/Gems/SupportGemSwiftbrand	迅猛烙印（辅）
Metadata/Items/Gems/SupportGemTemporaryForTutorial	低阶减小魔力消耗（辅）
Metadata/Items/Gems/SupportGemTransfusion	渗透（辅）
Metadata/Items/Gems/SupportGemTrap	陷阱（辅）
Metadata/Items/Gems/SupportGemTrapAndMineDamage	陷阱及地雷伤害（辅）
Metadata/Items/Gems/SupportGemTrapCooldown	陷阱冷却（辅）
Metadata/Items/Gems/SupportGemTrapCooldownRoyale	高级陷阱（辅）
Metadata/Items/Gems/SupportGemTrapRoyale	陷阱（辅）
Metadata/Items/Gems/SupportGemTrauma	内伤（辅）
Metadata/Items/Gems/SupportGemTrinity	三位一体（辅）
Metadata/Items/Gems/SupportGemUnboundAilments	异常爆发（辅）
Metadata/Items/Gems/SupportGemUnboundAilmentsPlus	异常爆发（强辅）
Metadata/Items/Gems/SupportGemUnholyTrinity	不洁三体（辅）
Metadata/Items/Gems/SupportGemUnleashPlus	释出（强辅）
Metadata/Items/Gems/SupportGemUrgentOrders	紧急号令（辅）
Metadata/Items/Gems/SupportGemVaalSacrifice	瓦尔献祭（辅）
Metadata/Items/Gems/SupportGemVaalSoulHarvesting	瓦尔：灵魂收割
Metadata/Items/Gems/SupportGemVaalTemptation	瓦尔诱惑（辅）
Metadata/Items/Gems/SupportGemViciousProjectilesPlus	邪恶投掷（强辅）
Metadata/Items/Gems/SupportGemVileToxins	猛毒（辅）
Metadata/Items/Gems/SupportGemVoidManipulation	虚空操纵（辅）
Metadata/Items/Gems/SupportGemVoidManipulationPlus	虚空操纵（强辅）
Metadata/Items/Gems/SupportGemVoidShockwave	虚空震波（辅）
Metadata/Items/Gems/SupportGemVoidstorm	虚空风暴（辅）
Metadata/Items/Gems/SupportGemVolatility	无常（辅）
Metadata/Items/Gems/SupportGemWard	结界（辅）
Metadata/Items/Gems/SupportGemWeaponElementalDamage	武器元素伤害（辅）
Metadata/Items/Gems/SupportGemWeaponElementalDamagePlus	武器元素伤害（强辅）
Metadata/Items/Gems/SupportGemWindburst	风爆术（辅）
Metadata/Items/GhostItems/GhostItem1x1	隐藏物品
Metadata/Items/GhostItems/GhostItem1x2	隐藏物品
Metadata/Items/GhostItems/GhostItem1x3	隐藏物品
Metadata/Items/GhostItems/GhostItem1x4	隐藏物品
Metadata/Items/GhostItems/GhostItem2x1	隐藏物品
Metadata/Items/GhostItems/GhostItem2x2	隐藏物品
Metadata/Items/GhostItems/GhostItem2x3	隐藏物品
Metadata/Items/GhostItems/GhostItem2x4	隐藏物品
Metadata/Items/GhostItems/GhostItem3x1	隐藏物品
Metadata/Items/GhostItems/GhostItem3x2	隐藏物品
Metadata/Items/GhostItems/GhostItem4x1	隐藏物品
Metadata/Items/Heist/HeistBlueprintControlBlocks	蓝图：堡垒
Metadata/Items/Heist/HeistBlueprintCourts	蓝图：档案处
Metadata/Items/Heist/HeistBlueprintDungeon	蓝图：实验室
Metadata/Items/Heist/HeistBlueprintLibrary	蓝图：禁断书库
Metadata/Items/Heist/HeistBlueprintMansion	蓝图：豪宅
Metadata/Items/Heist/HeistBlueprintMines	蓝图：珍宝之地
Metadata/Items/Heist/HeistBlueprintReliquary	蓝图：储藏库
Metadata/Items/Heist/HeistBlueprintRobotTunnels	蓝图：隧道
Metadata/Items/Heist/HeistBlueprintSewers	蓝图：薄弱之地
Metadata/Items/Heist/HeistCoin	赏金猎人印记
Metadata/Items/Heist/HeistContractControlBlocks	契约：堡垒
Metadata/Items/Heist/HeistContractCourts	契约：档案处
Metadata/Items/Heist/HeistContractDungeon	契约：实验室
Metadata/Items/Heist/HeistContractLibrary	契约：禁断书库
Metadata/Items/Heist/HeistContractMansion	契约：豪宅
Metadata/Items/Heist/HeistContractMines	契约：珍宝之地
Metadata/Items/Heist/HeistContractReliquary	契约：储藏库
Metadata/Items/Heist/HeistContractRobotTunnels	契约：隧道
Metadata/Items/Heist/HeistContractSewers	契约：薄弱之地
Metadata/Items/Heist/HeistEquipmentAgility1	鳗皮鞋底
Metadata/Items/Heist/HeistEquipmentAgility2	狐皮鞋底
Metadata/Items/Heist/HeistEquipmentAgility3	羽翼鞋底
Metadata/Items/Heist/HeistEquipmentAgility4	丝网鞋底
Metadata/Items/Heist/HeistEquipmentBrooch1	银色胸针
Metadata/Items/Heist/HeistEquipmentBrooch2	金色胸针
Metadata/Items/Heist/HeistEquipmentBrooch3	珐琅胸针
Metadata/Items/Heist/HeistEquipmentBrooch4	叶饰胸针
Metadata/Items/Heist/HeistEquipmentBruteForce1	皮革护腕
Metadata/Items/Heist/HeistEquipmentBruteForce2	镶钉护腕
Metadata/Items/Heist/HeistEquipmentBruteForce3	符文护腕
Metadata/Items/Heist/HeistEquipmentBruteForce4	钢制护腕
Metadata/Items/Heist/HeistEquipmentCaster1	卵石
Metadata/Items/Heist/HeistEquipmentCaster2	导线
Metadata/Items/Heist/HeistEquipmentCaster3	聚合魔符
Metadata/Items/Heist/HeistEquipmentCaster4	爆破带
Metadata/Items/Heist/HeistEquipmentCloak1	破旧披风
Metadata/Items/Heist/HeistEquipmentCloak2	破烂披风
Metadata/Items/Heist/HeistEquipmentCloak3	连帽披风
Metadata/Items/Heist/HeistEquipmentCloak4	隐匿披风
Metadata/Items/Heist/HeistEquipmentCounterThaumaturge1	粗制结界
Metadata/Items/Heist/HeistEquipmentCounterThaumaturge2	光辉结界
Metadata/Items/Heist/HeistEquipmentCounterThaumaturge3	闪耀结界
Metadata/Items/Heist/HeistEquipmentCounterThaumaturge4	奇术结界
Metadata/Items/Heist/HeistEquipmentDeception1	基础易容工具
Metadata/Items/Heist/HeistEquipmentDeception2	剧院易容工具
Metadata/Items/Heist/HeistEquipmentDeception3	间谍易容工具
Metadata/Items/Heist/HeistEquipmentDeception4	弑君易容工具
Metadata/Items/Heist/HeistEquipmentDemolition1	魔暴闪光粉
Metadata/Items/Heist/HeistEquipmentDemolition2	特拉珊闪光粉
Metadata/Items/Heist/HeistEquipmentDemolition3	蓝晶闪光粉
Metadata/Items/Heist/HeistEquipmentDemolition4	托麦迪克闪光粉
Metadata/Items/Heist/HeistEquipmentEngineering1	钢钻头
Metadata/Items/Heist/HeistEquipmentEngineering2	法兰钻头
Metadata/Items/Heist/HeistEquipmentEngineering3	硫磺喷灯
Metadata/Items/Heist/HeistEquipmentEngineering4	奇术喷灯
Metadata/Items/Heist/HeistEquipmentLockpicking1	朴素胸针
Metadata/Items/Heist/HeistEquipmentLockpicking2	标准解密工具
Metadata/Items/Heist/HeistEquipmentLockpicking3	良好解密工具
Metadata/Items/Heist/HeistEquipmentLockpicking4	卓越解密工具
Metadata/Items/Heist/HeistEquipmentMelee1	粗糙磨刀石
Metadata/Items/Heist/HeistEquipmentMelee2	标准磨刀石
Metadata/Items/Heist/HeistEquipmentMelee3	良好磨刀石
Metadata/Items/Heist/HeistEquipmentMelee4	黑曜磨刀石
Metadata/Items/Heist/HeistEquipmentPerception1	粗制感知魔符
Metadata/Items/Heist/HeistEquipmentPerception2	良好感知魔符
Metadata/Items/Heist/HeistEquipmentPerception3	抛光感知魔符
Metadata/Items/Heist/HeistEquipmentPerception4	奇术感知魔符
Metadata/Items/Heist/HeistEquipmentRanged1	法兰箭头
Metadata/Items/Heist/HeistEquipmentRanged2	裂片箭头
Metadata/Items/Heist/HeistEquipmentRanged3	中空箭头
Metadata/Items/Heist/HeistEquipmentRanged4	精准箭头
Metadata/Items/Heist/HeistEquipmentTrapDisarmament1	普通钥匙环
Metadata/Items/Heist/HeistEquipmentTrapDisarmament2	多用钥匙环
Metadata/Items/Heist/HeistEquipmentTrapDisarmament3	万能钥匙环
Metadata/Items/Heist/HeistEquipmentTrapDisarmament4	巅峰钥匙环
Metadata/Items/Heist/HeistFinalObjective1	法鲁德之瓮
Metadata/Items/Heist/HeistFinalObjective10	欧甘烛台
Metadata/Items/Heist/HeistFinalObjective11	长牙人骨
Metadata/Items/Heist/HeistFinalObjective12	天堂之石
Metadata/Items/Heist/HeistFinalObjective13	创世灰烬之瓮
Metadata/Items/Heist/HeistFinalObjective14	核心线圈
Metadata/Items/Heist/HeistFinalObjective19	特卡拉狄卜茨之镜
Metadata/Items/Heist/HeistFinalObjective2	特里庇希斯之箱
Metadata/Items/Heist/HeistFinalObjective20	卡斯皮罗皇帝的胸像
Metadata/Items/Heist/HeistFinalObjective21	金色赫扎帕神像
Metadata/Items/Heist/HeistFinalObjective22	维拉克斯烧瓶
Metadata/Items/Heist/HeistFinalObjective23	禁断灯
Metadata/Items/Heist/HeistFinalObjective24	水之女神
Metadata/Items/Heist/HeistFinalObjective25	金鹮
Metadata/Items/Heist/HeistFinalObjective26	罕见水晶
Metadata/Items/Heist/HeistFinalObjective27	活化冰
Metadata/Items/Heist/HeistFinalObjective28	月影之印
Metadata/Items/Heist/HeistFinalObjective29	金色马泰尔神像
Metadata/Items/Heist/HeistFinalObjective3	克斯熏香
Metadata/Items/Heist/HeistFinalObjective30	海珍珠的遗产
Metadata/Items/Heist/HeistFinalObjective31	日耀之印
Metadata/Items/Heist/HeistFinalObjective32	金色娜帕齐神像
Metadata/Items/Heist/HeistFinalObjective33	精华灶台
Metadata/Items/Heist/HeistFinalObjective34	古代封印
Metadata/Items/Heist/HeistFinalObjective35	纯净之血
Metadata/Items/Heist/HeistFinalObjective36	德卡拉的决心
Metadata/Items/Heist/HeistFinalObjective37	欧巴拉的第五次冒险
Metadata/Items/Heist/HeistFinalObjective38	罪恶吞噬者之杖
Metadata/Items/Heist/HeistFinalObjective39	逆世之剑
Metadata/Items/Heist/HeistFinalObjective4	艾兹麦之冠
Metadata/Items/Heist/HeistFinalObjective40	金色奴隶塑像
Metadata/Items/Heist/HeistFinalObjective41	金色夏卜拉利神像
Metadata/Items/Heist/HeistFinalObjective42	庆典酒杯
Metadata/Items/Heist/HeistFinalObjective43	金色戴冠神像
Metadata/Items/Heist/HeistFinalObjective44	金色庆典面具
Metadata/Items/Heist/HeistFinalObjective45	金色祈祷者塑像
Metadata/Items/Heist/HeistFinalObjective46	金色小丑
Metadata/Items/Heist/HeistFinalObjective47	金色祭符
Metadata/Items/Heist/HeistFinalObjective5	艾兹麦尔卷册
Metadata/Items/Heist/HeistFinalObjective6	阿利摩之手
Metadata/Items/Heist/HeistFinalObjective7	艾贝拉斯之角
Metadata/Items/Heist/HeistFinalObjective8	波克莱上将的烟斗
Metadata/Items/Heist/HeistFinalObjective9	炼金杯
Metadata/Items/Heist/QuestContracts/HeistContractQuestAdiyah1	契约：事关荣誉
Metadata/Items/Heist/QuestContracts/HeistContractQuestAdiyah2	契约：冒名顶替
Metadata/Items/Heist/QuestContracts/HeistContractQuestAdiyahRepeatable	家族契约
Metadata/Items/Heist/QuestContracts/HeistContractQuestFaustus1	契约：上将黑料
Metadata/Items/Heist/QuestContracts/HeistContractQuestFaustus2	契约：借力打力
Metadata/Items/Heist/QuestContracts/HeistContractQuestFaustusRepeatable	海军契约
Metadata/Items/Heist/QuestContracts/HeistContractQuestGianna1	契约：无名大戏
Metadata/Items/Heist/QuestContracts/HeistContractQuestGianna2	契约：最佳服饰
Metadata/Items/Heist/QuestContracts/HeistContractQuestHuck1	契约：伊诺克的下落
Metadata/Items/Heist/QuestContracts/HeistContractQuestHuck2	契约：伊诺克的遗骸
Metadata/Items/Heist/QuestContracts/HeistContractQuestIsla1	契约：伊斯拉的原型机
Metadata/Items/Heist/QuestContracts/HeistContractQuestIsla2	契约：伊斯拉设计图
Metadata/Items/Heist/QuestContracts/HeistContractQuestIslaRepeatable	预防契约
Metadata/Items/Heist/QuestContracts/HeistContractQuestKarst1	契约：失窃的工具箱
Metadata/Items/Heist/QuestContracts/HeistContractQuestKarst2	契约：为卡斯特复仇
Metadata/Items/Heist/QuestContracts/HeistContractQuestKarst3	契约：诚信至上
Metadata/Items/Heist/QuestContracts/HeistContractQuestKurai1	契约：定情之物
Metadata/Items/Heist/QuestContracts/HeistContractQuestKurai2	契约：讨价还价
Metadata/Items/Heist/QuestContracts/HeistContractQuestKurai3	契约：救援行动
Metadata/Items/Heist/QuestContracts/HeistContractQuestKuraiRepeatable	复仇契约
Metadata/Items/Heist/QuestContracts/HeistContractQuestNenet1	契约：亚曼拉之书
Metadata/Items/Heist/QuestContracts/HeistContractQuestNenetRepeatable	禁断契约
Metadata/Items/Heist/QuestContracts/HeistContractQuestNiles1	契约：理性工具
Metadata/Items/Heist/QuestContracts/HeistContractQuestNiles2	契约：平凡样本
Metadata/Items/Heist/QuestContracts/HeistContractQuestTibbs1	契约：寻找欧珀
Metadata/Items/Heist/QuestContracts/HeistContractQuestTibbs2	契约：欧珀的珠宝
Metadata/Items/Heist/QuestContracts/HeistContractQuestTullina1	契约：结婚礼服
Metadata/Items/Heist/QuestContracts/HeistContractQuestTullina2	契约：分崩离析
Metadata/Items/Heist/QuestContracts/HeistContractQuestVinderi1	契约：杂货清单
Metadata/Items/Heist/QuestContracts/HeistContractQuestVinderi2	契约：温氏炸弹
Metadata/Items/Heist/QuestContracts/HeistContractQuestWhakano1	契约：奴隶之怒
Metadata/Items/Heist/QuestContracts/HeistContractQuestWhakano2	契约：来龙去脉
Metadata/Items/Heist/QuestContracts/HeistContractQuestWhakanoRepeatable	义警契约
Metadata/Items/Heist/QuestContracts/HeistContractTutorial	契约：赛跑
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestAdiyah1	索瑞之矛
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestAdiyah2	纳希塔战争日志
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestAdiyah3	跟纳希塔对峙
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestFaustus1	达诺上将的文件
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestFaustus1B	达诺上将的文件
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestFaustus2	舰队命令
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestFaustus3	海军上将达诺
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestGianna1	《无名大戏》
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestGianna2	圣堂制服
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestHuck1	乌旗守卫私人文件
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestHuck2	伊诺克的标牌
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestIsla1	莫名其妙的垃圾堆
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestIsla2	费解的蓝图
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestIsla3	牢不可破装置
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestKarst1	卡斯特的解密工具
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestKarst2	《良夜之吻》
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestKarst3	下毒的解密工具
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestKurai1	《哀哉永恒》
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestKurai2	跟客户谈判
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestKurai3	拯救哈娜
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestKurai4	沃克斯兄弟
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestNenet1	亚曼拉之书
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestNenet2	传奇武士亚曼拉
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestNiles1	思想萃取器
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestNiles2	维里迪之指
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestTibbs1	人口普查记录
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestTibbs2	特卜斯的财宝
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestTullina1	莫薇儿的婚纱
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestTullina2	图林娜的婚戒
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestVinderi1	炼金工具
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestVinderi2	喷火焦油
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestWhakano1	哈比哈比的魔符
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestWhakano2	奴隶记录
Metadata/Items/Heist/QuestItems/HeistFinalObjectiveQuestWhakano3	染血塑像
Metadata/Items/Hideout/MTXSnakeOil	巨蛇萃取物
Metadata/Items/Incursion/IncursionBomb	闪光粉桶
Metadata/Items/Incursion/IncursionKey	通路灵石
Metadata/Items/Incursion/ItemisedTemple	阿佐亚特编年史
Metadata/Items/ItemisedCorpses/AdmiralHigh	完美海军军官
Metadata/Items/ItemisedCorpses/AdmiralLow	残次海军军官
Metadata/Items/ItemisedCorpses/AdmiralMid	海军军官
Metadata/Items/ItemisedCorpses/AnimatedSwordHigh	完美舞动之剑
Metadata/Items/ItemisedCorpses/AnimatedSwordLow	残次舞动之剑
Metadata/Items/ItemisedCorpses/AnimatedSwordMid	舞动之剑
Metadata/Items/ItemisedCorpses/BarrageDemonHigh	完美飞棘魔
Metadata/Items/ItemisedCorpses/BarrageDemonLow	残次飞棘魔
Metadata/Items/ItemisedCorpses/BarrageDemonMid	飞棘魔
Metadata/Items/ItemisedCorpses/BasaliskHigh	完美蠕蛇战士
Metadata/Items/ItemisedCorpses/BasaliskLow	残次蠕蛇战士
Metadata/Items/ItemisedCorpses/BasaliskMid	蠕蛇战士
Metadata/Items/ItemisedCorpses/CasterDemonHigh	完美苦痛尊师
Metadata/Items/ItemisedCorpses/CasterDemonLow	残次苦痛尊师
Metadata/Items/ItemisedCorpses/CasterDemonMid	苦痛尊师
Metadata/Items/ItemisedCorpses/CycloneDemonHigh	完美锯刃魔
Metadata/Items/ItemisedCorpses/CycloneDemonLow	残次锯刃魔
Metadata/Items/ItemisedCorpses/CycloneDemonMid	锯刃魔
Metadata/Items/ItemisedCorpses/DeathKnightHigh	完美无宁骑士
Metadata/Items/ItemisedCorpses/DeathKnightLow	残次无宁骑士
Metadata/Items/ItemisedCorpses/DeathKnightMid	无宁骑士
Metadata/Items/ItemisedCorpses/DemonBossHigh	完美血魔
Metadata/Items/ItemisedCorpses/DemonBossLow	残次血魔
Metadata/Items/ItemisedCorpses/DemonBossMid	血魔
Metadata/Items/ItemisedCorpses/DualstrikeDemonHigh	完美乱刃魔
Metadata/Items/ItemisedCorpses/DualstrikeDemonLow	残次乱刃魔
Metadata/Items/ItemisedCorpses/DualstrikeDemonMid	乱刃魔
Metadata/Items/ItemisedCorpses/FaridunAstralAcolyteHigh	扎洛卡
Metadata/Items/ItemisedCorpses/FaridunAstralAcolyteLow	扎洛卡
Metadata/Items/ItemisedCorpses/FaridunAstralAcolyteMid	扎洛卡
Metadata/Items/ItemisedCorpses/FaridunGolemancerHigh	完美星界巫妖
Metadata/Items/ItemisedCorpses/FaridunGolemancerLow	残次星界巫妖
Metadata/Items/ItemisedCorpses/FaridunGolemancerMid	星界巫妖
Metadata/Items/ItemisedCorpses/FaridunWarlockHigh	完美腐化咒师
Metadata/Items/ItemisedCorpses/FaridunWarlockLow	残次腐化咒师
Metadata/Items/ItemisedCorpses/FaridunWarlockMid	腐化咒师
Metadata/Items/ItemisedCorpses/FirefuryHigh	完美炽焰食人族
Metadata/Items/ItemisedCorpses/FirefuryLow	残次炽焰食人族
Metadata/Items/ItemisedCorpses/FirefuryMid	炽焰食人族
Metadata/Items/ItemisedCorpses/FlameblasterHigh	完美裂隙术士
Metadata/Items/ItemisedCorpses/FlameblasterLow	残次裂隙术士
Metadata/Items/ItemisedCorpses/FlameblasterMid	裂隙术士
Metadata/Items/ItemisedCorpses/FlaskloverHigh	完美德鲁伊炼金师
Metadata/Items/ItemisedCorpses/FlaskloverLow	残次德鲁伊炼金师
Metadata/Items/ItemisedCorpses/FlaskloverMid	德鲁伊炼金师
Metadata/Items/ItemisedCorpses/ForgeHoundHigh	完美逃逸的原型
Metadata/Items/ItemisedCorpses/ForgeHoundLow	残次逃逸的原型
Metadata/Items/ItemisedCorpses/ForgeHoundMid	逃逸的原型
Metadata/Items/ItemisedCorpses/GeofriHigh	完美亵渎者
Metadata/Items/ItemisedCorpses/GeofriLow	残次亵渎者
Metadata/Items/ItemisedCorpses/GeofriMid	亵渎者
Metadata/Items/ItemisedCorpses/GoddessHigh	完美审判之魂
Metadata/Items/ItemisedCorpses/GoddessLow	残次审判之魂
Metadata/Items/ItemisedCorpses/GoddessMid	审判之魂
Metadata/Items/ItemisedCorpses/HailrakeHigh	完美冰封食人族
Metadata/Items/ItemisedCorpses/HailrakeLow	残次冰封食人族
Metadata/Items/ItemisedCorpses/HailrakeMid	冰封食人族
Metadata/Items/ItemisedCorpses/HarvestBirdHigh	完美原始雷鸟
Metadata/Items/ItemisedCorpses/HarvestBirdLow	残次原始雷鸟
Metadata/Items/ItemisedCorpses/HarvestBirdMid	原始雷鸟
Metadata/Items/ItemisedCorpses/HydraHigh	完美九头蛇
Metadata/Items/ItemisedCorpses/HydraLow	残次九头蛇
Metadata/Items/ItemisedCorpses/HydraMid	九头蛇
Metadata/Items/ItemisedCorpses/KudukuHigh	完美运势之魂
Metadata/Items/ItemisedCorpses/KudukuLow	残次运势之魂
Metadata/Items/ItemisedCorpses/KudukuMid	运势之魂
Metadata/Items/ItemisedCorpses/ManaPhantasmHigh	完美原始匠神
Metadata/Items/ItemisedCorpses/ManaPhantasmLow	残次原始匠神
Metadata/Items/ItemisedCorpses/ManaPhantasmMid	原始匠神
Metadata/Items/ItemisedCorpses/MannequinHigh	完美黑暗木偶
Metadata/Items/ItemisedCorpses/MannequinLow	残次黑暗木偶
Metadata/Items/ItemisedCorpses/MannequinMid	黑暗木偶
Metadata/Items/ItemisedCorpses/MegaSkeletonHigh	完美符文魔侍
Metadata/Items/ItemisedCorpses/MegaSkeletonLow	残次符文魔侍
Metadata/Items/ItemisedCorpses/MegaSkeletonMid	符文魔侍
Metadata/Items/ItemisedCorpses/OakHigh	完美督军
Metadata/Items/ItemisedCorpses/OakLow	残次督军
Metadata/Items/ItemisedCorpses/OakMid	督军
Metadata/Items/ItemisedCorpses/ReaperHigh	完美黑暗死神
Metadata/Items/ItemisedCorpses/ReaperLow	残次黑暗死神
Metadata/Items/ItemisedCorpses/ReaperMid	黑暗死神
Metadata/Items/ItemisedCorpses/RobotArgusHigh	完美笨重畸怪
Metadata/Items/ItemisedCorpses/RobotArgusLow	残次笨重畸怪
Metadata/Items/ItemisedCorpses/RobotArgusMid	笨重畸怪
Metadata/Items/ItemisedCorpses/ShepherdHigh	完美血咒恶魔
Metadata/Items/ItemisedCorpses/ShepherdLow	残次血咒恶魔
Metadata/Items/ItemisedCorpses/ShepherdMid	血咒恶魔
Metadata/Items/ItemisedCorpses/SlammerDemonHigh	完美暗影狂徒
Metadata/Items/ItemisedCorpses/SlammerDemonLow	残次暗影狂徒
Metadata/Items/ItemisedCorpses/SlammerDemonMid	暗影狂徒
Metadata/Items/ItemisedCorpses/SpiderLeaderHigh	完美蛛巢主母
Metadata/Items/ItemisedCorpses/SpiderLeaderLow	残次蛛巢主母
Metadata/Items/ItemisedCorpses/SpiderLeaderMid	蛛巢主母
Metadata/Items/ItemisedCorpses/SynthesisGolemHigh	完美遗世巨像
Metadata/Items/ItemisedCorpses/SynthesisGolemLow	残次遗世巨像
Metadata/Items/ItemisedCorpses/SynthesisGolemMid	遗世巨像
Metadata/Items/ItemisedCorpses/TankyZombieHigh	完美血肉皮囊
Metadata/Items/ItemisedCorpses/TankyZombieLow	残次血肉皮囊
Metadata/Items/ItemisedCorpses/TankyZombieMid	血肉皮囊
Metadata/Items/ItemisedCorpses/TentacleMinionHigh	完美古灵之目
Metadata/Items/ItemisedCorpses/TentacleMinionLow	残次古灵之目
Metadata/Items/ItemisedCorpses/TentacleMinionMid	古灵之目
Metadata/Items/ItemisedCorpses/TigerHigh	完美森林猛虎
Metadata/Items/ItemisedCorpses/TigerLow	残次森林猛虎
Metadata/Items/ItemisedCorpses/TigerMid	森林猛虎
Metadata/Items/ItemisedCorpses/TurtleHigh	完美守卫巨龟
Metadata/Items/ItemisedCorpses/TurtleLow	残次守卫巨龟
Metadata/Items/ItemisedCorpses/TurtleMid	守卫巨龟
Metadata/Items/ItemisedCorpses/VaalOversoulHigh	完美暗影构造体
Metadata/Items/ItemisedCorpses/VaalOversoulLow	残次暗影构造体
Metadata/Items/ItemisedCorpses/VaalOversoulMid	暗影构造体
Metadata/Items/ItemisedCorpses/VikingHigh	完美森林战士
Metadata/Items/ItemisedCorpses/VikingLow	残次森林战士
Metadata/Items/ItemisedCorpses/VikingMid	森林战士
Metadata/Items/Jewels/JewelAbyssCaster	安睡之凝珠宝
Metadata/Items/Jewels/JewelAbyssConglomerate	聚合之凝珠宝
Metadata/Items/Jewels/JewelAbyssMelee	凶残之凝珠宝
Metadata/Items/Jewels/JewelAbyssRanged	锐利之凝珠宝
Metadata/Items/Jewels/JewelAbyssSummoner	苍白之凝珠宝
Metadata/Items/Jewels/JewelDex	翠绿珠宝
Metadata/Items/Jewels/JewelInt	钴蓝珠宝
Metadata/Items/Jewels/JewelPassiveTreeExpansionLarge	大型星团珠宝
Metadata/Items/Jewels/JewelPassiveTreeExpansionMedium	中型星团珠宝
Metadata/Items/Jewels/JewelPassiveTreeExpansionSmall	小型星团珠宝
Metadata/Items/Jewels/JewelPrismatic	三相珠宝
Metadata/Items/Jewels/JewelStr	赤红珠宝
Metadata/Items/Jewels/JewelTimeless	永恒珠宝
Metadata/Items/Labyrinth/BronzeKey	古铜钥匙
Metadata/Items/Labyrinth/GoldenKey	黄金钥匙
Metadata/Items/Labyrinth/OfferingToTheGoddess	女神祭品
Metadata/Items/Labyrinth/SilverKey	白银钥匙
Metadata/Items/Lake/Tablet	镜像桌台
Metadata/Items/Leaguestones/AmbushLeaguestone	伏击赛季石
Metadata/Items/Leaguestones/AnarchyLeaguestone	混乱赛季石
Metadata/Items/Leaguestones/BeyondLeaguestone	超越赛季石
Metadata/Items/Leaguestones/BloodlinesLeaguestone	血族赛季石
Metadata/Items/Leaguestones/BreachLeaguestone	裂隙赛季石
Metadata/Items/Leaguestones/DominationLeaguestone	支配赛季石
Metadata/Items/Leaguestones/EssenceLeaguestone	精华赛季石
Metadata/Items/Leaguestones/InvasionLeaguestone	侵略赛季石
Metadata/Items/Leaguestones/NemesisLeaguestone	复仇赛季石
Metadata/Items/Leaguestones/OnslaughtLeaguestone	猛攻赛季石
Metadata/Items/Leaguestones/PerandusLeaguestone	普兰德斯赛季石
Metadata/Items/Leaguestones/ProphecyLeaguestone	预言赛季石
Metadata/Items/Leaguestones/RampageLeaguestone	暴走赛季石
Metadata/Items/Leaguestones/TalismanLeaguestone	魔符赛季石
Metadata/Items/Leaguestones/TempestLeaguestone	风暴赛季石
Metadata/Items/Leaguestones/TormentLeaguestone	苦痛赛季石
Metadata/Items/Leaguestones/WarbandsLeaguestone	军团赛季石
Metadata/Items/Legion/CocoonedBodyArmour	雾隐胸甲
Metadata/Items/Legion/CocoonedBoots	雾隐皮靴
Metadata/Items/Legion/CocoonedGloves	雾隐手套
Metadata/Items/Legion/CocoonedHelmet	雾隐头盔
Metadata/Items/Legion/CocoonedShield	雾隐盾牌
Metadata/Items/MapFragments/340VaultKey	尘封圣物厅钥匙
Metadata/Items/MapFragments/AbyssPinnacleKeyGhastly	无尽之佐拉斯之眼
Metadata/Items/MapFragments/AbyssPinnacleKeyHypnotic	必然之佐拉斯之眼
Metadata/Items/MapFragments/AbyssPinnacleKeyMurderous	恶意之佐拉斯之眼
Metadata/Items/MapFragments/AbyssPinnacleKeySearching	威权之佐拉斯之眼
Metadata/Items/MapFragments/AtlasMemory/CurrencyBenevolenceKey	敬仰之回响
Metadata/Items/MapFragments/AtlasMemory/CurrencyFearKey	创伤之回响
Metadata/Items/MapFragments/AtlasMemory/CurrencyIgnoranceKey	孤寂之回响
Metadata/Items/MapFragments/AtlasMemory/QuestBenevolenceKey	敬仰之回响
Metadata/Items/MapFragments/AtlasMemory/QuestFearKey	创伤之回响
Metadata/Items/MapFragments/AtlasMemory/QuestIgnoranceKey	孤寂之回响
Metadata/Items/MapFragments/BetrayalAllflamePack	库勒马克之不灭余烬
Metadata/Items/MapFragments/BreachFragmentChaos	夏乌拉裂隙石
Metadata/Items/MapFragments/BreachFragmentCold	托沃裂隙石
Metadata/Items/MapFragments/BreachFragmentFire	索伏裂隙石
Metadata/Items/MapFragments/BreachFragmentLightning	艾许裂隙石
Metadata/Items/MapFragments/BreachFragmentPhysical	乌尔尼多裂隙石
Metadata/Items/MapFragments/ClassicVaultKey	古藏秘钥
Metadata/Items/MapFragments/CleansedAllflamePack	虚无之不灭余烬
Metadata/Items/MapFragments/Crucible	原始遗迹
Metadata/Items/MapFragments/CrucibleUber	起源遗迹
Metadata/Items/MapFragments/CurrencyAfflictionFragment	梦魇拟像
Metadata/Items/MapFragments/CurrencyBreachFragmentChaos	夏乌拉裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentChaos2	夏乌拉的充能裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentChaos3	夏乌拉的强化裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentChaos4	夏乌拉的纯净裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentChaos5	夏乌拉的无暇裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentCold	托沃裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentCold2	托沃的充能裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentCold3	托沃的强化裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentCold4	托沃的纯净裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentCold5	托沃的无暇裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentFire	索伏裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentFire2	索伏的充能裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentFire3	索伏的强化裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentFire4	索伏的纯净裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentFire5	索伏的无暇裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentLightning	艾许裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentLightning2	艾许的充能裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentLightning3	艾许的强化裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentLightning4	艾许的纯净裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentLightning5	艾许的无暇裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentPhysical	乌尔尼多裂隙石
Metadata/Items/MapFragments/CurrencyBreachFragmentPhysical2	乌尔尼多的充能裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentPhysical3	乌尔尼多的强化裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentPhysical4	乌尔尼多的纯净裂隙之石
Metadata/Items/MapFragments/CurrencyBreachFragmentPhysical5	乌尔尼多的无暇裂隙石
Metadata/Items/MapFragments/CurrencyBrequelBossKey	虫脑腺体
Metadata/Items/MapFragments/CurrencyElderFragment1	裂界守卫：奴役碎片
Metadata/Items/MapFragments/CurrencyElderFragment2	裂界守卫：寂灭碎片
Metadata/Items/MapFragments/CurrencyElderFragment3	裂界守卫：约束碎片
Metadata/Items/MapFragments/CurrencyElderFragment4	裂界守卫：净世碎片
Metadata/Items/MapFragments/CurrencyElderFragmentsComplete	腐坏之匙
Metadata/Items/MapFragments/CurrencyFaridunBossKey	漆黑巴雅
Metadata/Items/MapFragments/CurrencyFragmentPantheonFlask	禁灵之瓶
Metadata/Items/MapFragments/CurrencyHarvestBossKey	神圣之花
Metadata/Items/MapFragments/CurrencyLegionFragmentEternal	永恒帝国印记
Metadata/Items/MapFragments/CurrencyLegionFragmentEternalUber	不屈帝国印记
Metadata/Items/MapFragments/CurrencyLegionFragmentKarui	永恒卡鲁印记
Metadata/Items/MapFragments/CurrencyLegionFragmentKaruiUber	不屈卡鲁印记
Metadata/Items/MapFragments/CurrencyLegionFragmentMaraketh	永恒马拉克斯印记
Metadata/Items/MapFragments/CurrencyLegionFragmentMarakethUber	不屈马拉克斯印记
Metadata/Items/MapFragments/CurrencyLegionFragmentTemplar	永恒圣堂印记
Metadata/Items/MapFragments/CurrencyLegionFragmentTemplarUber	不屈圣堂印记
Metadata/Items/MapFragments/CurrencyLegionFragmentVaal	永恒瓦尔印记
Metadata/Items/MapFragments/CurrencyLegionFragmentVaalUber	不屈瓦尔印记
Metadata/Items/MapFragments/CurrencyMastermindsLair	辛迪加徽章
Metadata/Items/MapFragments/CurrencyMavenKey	贤主敕令
Metadata/Items/MapFragments/CurrencyMavenKeyFragment	新月裂片
Metadata/Items/MapFragments/CurrencyOfferingToTheGoddess	女神祭品
Metadata/Items/MapFragments/CurrencyOfferingToTheGoddessDedication	女神祭献
Metadata/Items/MapFragments/CurrencyOfferingToTheGoddessGift	女神之礼
Metadata/Items/MapFragments/CurrencyOfferingToTheGoddessTribute	女神贡品
Metadata/Items/MapFragments/CurrencyProphecyFragment1	依波之钥
Metadata/Items/MapFragments/CurrencyProphecyFragment2	亚瑞尔之钥
Metadata/Items/MapFragments/CurrencyProphecyFragment3	尹亚之钥
Metadata/Items/MapFragments/CurrencyProphecyFragment4	福库尔之钥
Metadata/Items/MapFragments/CurrencyProphecyFragmentsComplete	苍白议会碎片集
Metadata/Items/MapFragments/CurrencyShaperFragmentsComplete	熔魂之匙
Metadata/Items/MapFragments/CurrencySirusFragment1	阿尔赫兹敏之冠
Metadata/Items/MapFragments/CurrencySirusFragment2	巴兰之冠
Metadata/Items/MapFragments/CurrencySirusFragment3	狄洛克斯之冠
Metadata/Items/MapFragments/CurrencySirusFragment4	维利塔妮娅之冠
Metadata/Items/MapFragments/CurrencySirusFragmentsComplete	裂界屠杀者之冠
Metadata/Items/MapFragments/CurrencyUberBossKeyAnger	创痛碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyBenevolence	虔敬碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyCortex	追忆碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyEater	灭界碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyExarch	焚焰碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyIgnorance	孤寂碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyMaven	现实碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyShaper	寰宇碎片
Metadata/Items/MapFragments/CurrencyUberBossKeySirus	觉醒碎片
Metadata/Items/MapFragments/CurrencyUberBossKeyUberElder	枯败碎片
Metadata/Items/MapFragments/CurrencyUberElderFragment1	恐怖碎片
Metadata/Items/MapFragments/CurrencyUberElderFragment2	空虚碎片
Metadata/Items/MapFragments/CurrencyUberElderFragment3	塑形碎片
Metadata/Items/MapFragments/CurrencyUberElderFragment4	知识碎片
Metadata/Items/MapFragments/CurrencyUberElderFragmentsComplete	疯狂之物
Metadata/Items/MapFragments/CurrencyVaalFragment1_1	午夜的奉献
Metadata/Items/MapFragments/CurrencyVaalFragment1_2	黎明的奉献
Metadata/Items/MapFragments/CurrencyVaalFragment1_3	正午的奉献
Metadata/Items/MapFragments/CurrencyVaalFragment1_4	黄昏的奉献
Metadata/Items/MapFragments/CurrencyVaalFragment2_1	凡人的愤怒
Metadata/Items/MapFragments/CurrencyVaalFragment2_2	凡人的希望
Metadata/Items/MapFragments/CurrencyVaalFragment2_3	凡人的无知
Metadata/Items/MapFragments/CurrencyVaalFragment2_4	凡人的哀伤
Metadata/Items/MapFragments/CurrencyVaalFragments1Complete	献祭之礼
Metadata/Items/MapFragments/CurrencyVaalFragments2Complete	凡人三觉
Metadata/Items/MapFragments/FragmentPantheonFlask	禁灵之瓶
Metadata/Items/MapFragments/GoldAllflamePack	亮丽之不灭余烬
Metadata/Items/MapFragments/Maven/MavenMapAtlas1	贤主之邀：异界图鉴
Metadata/Items/MapFragments/Maven/MavenMapAtlas2	贤主之邀：异界图鉴
Metadata/Items/MapFragments/Maven/MavenMapAtlas3	贤主之邀：异界图鉴
Metadata/Items/MapFragments/Maven/MavenMapAtlas4	贤主之邀：异界图鉴
Metadata/Items/MapFragments/Maven/MavenMapAtlas5	贤主之邀：异界图鉴
Metadata/Items/MapFragments/Maven/MavenMapAtlas5New	贤主之邀：异界图鉴
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomLeft1	贤主之邀：格伦纳赫石冢
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomLeft2	贤主之邀：格伦纳赫石冢
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomLeft3	贤主之邀：格伦纳赫石冢
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomLeft4	贤主之邀：格伦纳赫石冢
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomLeft5	贤主之邀：格伦纳赫石冢
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomRight1	贤主之邀：瓦尔多之息
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomRight2	贤主之邀：瓦尔多之息
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomRight3	贤主之邀：瓦尔多之息
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomRight4	贤主之邀：瓦尔多之息
Metadata/Items/MapFragments/Maven/MavenMapInsideBottomRight5	贤主之邀：瓦尔多之息
Metadata/Items/MapFragments/Maven/MavenMapInsideTopLeft1	贤主之邀：提恩止境
Metadata/Items/MapFragments/Maven/MavenMapInsideTopLeft2	贤主之邀：提恩止境
Metadata/Items/MapFragments/Maven/MavenMapInsideTopLeft3	贤主之邀：提恩止境
Metadata/Items/MapFragments/Maven/MavenMapInsideTopLeft4	贤主之邀：提恩止境
Metadata/Items/MapFragments/Maven/MavenMapInsideTopLeft5	贤主之邀：提恩止境
Metadata/Items/MapFragments/Maven/MavenMapInsideTopRight1	贤主之邀：未来之律
Metadata/Items/MapFragments/Maven/MavenMapInsideTopRight2	贤主之邀：未来之律
Metadata/Items/MapFragments/Maven/MavenMapInsideTopRight3	贤主之邀：未来之律
Metadata/Items/MapFragments/Maven/MavenMapInsideTopRight4	贤主之邀：未来之律
Metadata/Items/MapFragments/Maven/MavenMapInsideTopRight5	贤主之邀：未来之律
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomLeft1	贤主之邀：新瓦斯蒂尔
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomLeft2	贤主之邀：新瓦斯蒂尔
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomLeft3	贤主之邀：新瓦斯蒂尔
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomLeft4	贤主之邀：新瓦斯蒂尔
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomLeft5	贤主之邀：新瓦斯蒂尔
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomRight1	贤主之邀：利拉亚森
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomRight2	贤主之邀：利拉亚森
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomRight3	贤主之邀：利拉亚森
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomRight4	贤主之邀：利拉亚森
Metadata/Items/MapFragments/Maven/MavenMapOutsideBottomRight5	贤主之邀：利拉亚森
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopLeft1	贤主之邀：海沃克村
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopLeft2	贤主之邀：海沃克村
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopLeft3	贤主之邀：海沃克村
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopLeft4	贤主之邀：海沃克村
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopLeft5	贤主之邀：海沃克村
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopRight1	贤主之邀：恩约利斯之律
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopRight2	贤主之邀：恩约利斯之律
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopRight3	贤主之邀：恩约利斯之律
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopRight4	贤主之邀：恩约利斯之律
Metadata/Items/MapFragments/Maven/MavenMapOutsideTopRight5	贤主之邀：恩约利斯之律
Metadata/Items/MapFragments/Maven/MavenMapVoid1	贤主之邀：塑界守卫
Metadata/Items/MapFragments/Maven/MavenMapVoid1New	贤主之邀：塑界守卫
Metadata/Items/MapFragments/Maven/MavenMapVoid2	贤主之邀：裂界守卫
Metadata/Items/MapFragments/Maven/MavenMapVoid2New	贤主之邀：裂界守卫
Metadata/Items/MapFragments/Maven/MavenMapVoid3	贤主之邀：虚空忆境
Metadata/Items/MapFragments/Maven/MavenMapVoid3New	贤主之邀：虚空忆境
Metadata/Items/MapFragments/Maven/MavenMapVoid4	贤主之邀：裂隙领主
Metadata/Items/MapFragments/Maven/MavenMapVoid4New	贤主之邀：裂隙领主
Metadata/Items/MapFragments/Maven/MavenMapVoid5	贤主之邀：恐惧
Metadata/Items/MapFragments/Maven/MavenMapVoid5New	贤主之邀：恐惧
Metadata/Items/MapFragments/Maven/MavenMapVoid6	贤主之邀：裂界屠杀者
Metadata/Items/MapFragments/Maven/MavenMapVoid6New	贤主之邀：裂界屠杀者
Metadata/Items/MapFragments/MeatSackAllflamePack	血肉之不灭余烬
Metadata/Items/MapFragments/MercenaryWarrant	佣兵凭证
Metadata/Items/MapFragments/Primordial/CurrencyCleansingFireBossKey	炽焰的邀请
Metadata/Items/MapFragments/Primordial/CurrencyCleansingFireKey	极星的邀请
Metadata/Items/MapFragments/Primordial/CurrencyTangleBossKey	咆哮的邀请
Metadata/Items/MapFragments/Primordial/CurrencyTangleKey	蠕动的邀请
Metadata/Items/MapFragments/Primordial/QuestCleansingFireBossKey	炽焰的邀请
Metadata/Items/MapFragments/Primordial/QuestCleansingFireKey	极星的邀请
Metadata/Items/MapFragments/Primordial/QuestTangleBossKey	咆哮的邀请
Metadata/Items/MapFragments/Primordial/QuestTangleKey	蠕动的邀请
Metadata/Items/MapFragments/PropagationAllflamePack	传播之不灭余烬
Metadata/Items/MapFragments/ProphecyFragment1	依波之钥
Metadata/Items/MapFragments/ProphecyFragment2	亚瑞尔之钥
Metadata/Items/MapFragments/ProphecyFragment3	尹亚之钥
Metadata/Items/MapFragments/ProphecyFragment4	福库尔之钥
Metadata/Items/MapFragments/RatsAllflamePack	鼠患之不灭余烬
Metadata/Items/MapFragments/ResplendenceAllflamePack	炫灿之不灭余烬
Metadata/Items/MapFragments/RitualBossFragment	谒王之约
Metadata/Items/MapFragments/RitualFragment	浸血法器
Metadata/Items/MapFragments/TencentVoidbornVaultKey	圣物厅钥匙：虚空血脉
Metadata/Items/MapFragments/ToadAllflamePack	蟾蜍之不灭余烬
Metadata/Items/MapFragments/UberBenevolenceVaultKey	圣物厅钥匙：虔敬
Metadata/Items/MapFragments/UberEaterOfWorldsVaultKey	圣物厅钥匙：内脏
Metadata/Items/MapFragments/UberIgnoranceVaultKey	圣物厅钥匙：创痛
Metadata/Items/MapFragments/UberMavenVaultKey	圣物厅钥匙：闪亮
Metadata/Items/MapFragments/UberNeglectVaultKey	圣物厅钥匙：孤寂
Metadata/Items/MapFragments/UberSearingExarchVaultKey	圣物厅钥匙：书库
Metadata/Items/MapFragments/UberShaperVaultKey	圣物厅钥匙：宇宙
Metadata/Items/MapFragments/UberSirusVaultKey	圣物厅钥匙：地牢
Metadata/Items/MapFragments/UberUberElderVaultKey	圣物厅钥匙：腐蚀
Metadata/Items/MapFragments/UberVenariusVaultKey	圣物厅钥匙：忘却
Metadata/Items/MapFragments/VaalFragment1_1	午夜的奉献
Metadata/Items/MapFragments/VaalFragment1_2	黎明的奉献
Metadata/Items/MapFragments/VaalFragment1_3	正午的奉献
Metadata/Items/MapFragments/VaalFragment1_4	黄昏的奉献
Metadata/Items/MapFragments/VaalFragment2_1	凡人的愤怒
Metadata/Items/MapFragments/VaalFragment2_2	凡人的希望
Metadata/Items/MapFragments/VaalFragment2_3	凡人的无知
Metadata/Items/MapFragments/VaalFragment2_4	凡人的哀伤
Metadata/Items/MapFragments/VaalVaultKey	瓦尔圣物厅钥匙
Metadata/Items/MapFragments/VoidbornVaultKey	圣物厅钥匙：虚空血脉
Metadata/Items/MapFragments/WildwoodAllflamePack	荒林之不灭余烬
Metadata/Items/Maps/Map2Tier10_1	魔影墓场
Metadata/Items/Maps/Map2Tier10_2	海风高原
Metadata/Items/Maps/Map2Tier10_3	远古市集
Metadata/Items/Maps/Map2Tier10_4	火山炎域
Metadata/Items/Maps/Map2Tier10_5	古堡
Metadata/Items/Maps/Map2Tier11_1	熔岩之殿
Metadata/Items/Maps/Map2Tier11_2	苦行之域
Metadata/Items/Maps/Map2Tier11_3	恶灵学院
Metadata/Items/Maps/Map2Tier11_4	孢子空谷
Metadata/Items/Maps/Map2Tier12_1	炽炎船坞
Metadata/Items/Maps/Map2Tier12_2	长草遗迹
Metadata/Items/Maps/Map2Tier12_3	幽影遗址
Metadata/Items/Maps/Map2Tier12_4	古兵工厂
Metadata/Items/Maps/Map2Tier13_1	荒地
Metadata/Items/Maps/Map2Tier13_2	奇术之庭
Metadata/Items/Maps/Map2Tier13_3	挖掘场
Metadata/Items/Maps/Map2Tier13_4	危机水道
Metadata/Items/Maps/Map2Tier14_1	神域之殿
Metadata/Items/Maps/Map2Tier14_2	奇术秘殿
Metadata/Items/Maps/Map2Tier14_3	冥神之域
Metadata/Items/Maps/Map2Tier14_4	瓦尔密殿
Metadata/Items/Maps/Map2Tier14_5	广场
Metadata/Items/Maps/Map2Tier15_1	核心
Metadata/Items/Maps/Map2Tier15_2	寂灵之渊
Metadata/Items/Maps/Map2Tier15_3	大决斗场
Metadata/Items/Maps/Map2Tier1_1	咒怨陵墓
Metadata/Items/Maps/Map2Tier1_2	禁魂炎狱
Metadata/Items/Maps/Map2Tier1_3	幽暗地穴
Metadata/Items/Maps/Map2Tier1_4	暮色沙丘
Metadata/Items/Maps/Map2Tier1_5	巨坑
Metadata/Items/Maps/Map2Tier1_6	晴空幽岛
Metadata/Items/Maps/Map2Tier1_7	贫瘠之地
Metadata/Items/Maps/Map2Tier2_1	剧毒水道
Metadata/Items/Maps/Map2Tier2_2	秘密通道
Metadata/Items/Maps/Map2Tier2_3	惊惧树丛
Metadata/Items/Maps/Map2Tier2_4	滨海山丘
Metadata/Items/Maps/Map2Tier2_5	晨曦墓地
Metadata/Items/Maps/Map2Tier2_6	崩坏长廊
Metadata/Items/Maps/Map2Tier2_7	毒牙海港
Metadata/Items/Maps/Map2Tier3_1	赤贫居所
Metadata/Items/Maps/Map2Tier3_2	巨蛛巢穴
Metadata/Items/Maps/Map2Tier3_3	瓦尔金字塔
Metadata/Items/Maps/Map2Tier3_4	危机海礁
Metadata/Items/Maps/Map2Tier3_5	水晶洞穴
Metadata/Items/Maps/Map2Tier3_6	阴晦泥滩
Metadata/Items/Maps/Map2Tier3_7	古博物馆
Metadata/Items/Maps/Map2Tier4_1	竞技场
Metadata/Items/Maps/Map2Tier4_2	密草神殿
Metadata/Items/Maps/Map2Tier4_3	冰冷通道
Metadata/Items/Maps/Map2Tier4_4	暮光海滩
Metadata/Items/Maps/Map2Tier4_5	巨蛛之林
Metadata/Items/Maps/Map2Tier4_6	月色回廊
Metadata/Items/Maps/Map2Tier4_7	魔灵幻狱
Metadata/Items/Maps/Map2Tier5_1	地底之河
Metadata/Items/Maps/Map2Tier5_2	怒浪之港
Metadata/Items/Maps/Map2Tier5_3	瘴气泥沼
Metadata/Items/Maps/Map2Tier5_4	堕影墓场
Metadata/Items/Maps/Map2Tier5_5	疾风峡湾
Metadata/Items/Maps/Map2Tier5_6	魅影别墅
Metadata/Items/Maps/Map2Tier6_1	夺魂之殿
Metadata/Items/Maps/Map2Tier6_2	异蛛巢穴
Metadata/Items/Maps/Map2Tier6_3	致命岩滩
Metadata/Items/Maps/Map2Tier6_4	旱木林地
Metadata/Items/Maps/Map2Tier6_5	激战柱廊
Metadata/Items/Maps/Map2Tier6_6	古石陵墓
Metadata/Items/Maps/Map2Tier7_1	远古街区
Metadata/Items/Maps/Map2Tier7_2	死寂泥沟
Metadata/Items/Maps/Map2Tier7_3	积水矿坑
Metadata/Items/Maps/Map2Tier7_4	剧毒林谷
Metadata/Items/Maps/Map2Tier7_5	花园迷宫
Metadata/Items/Maps/Map2Tier8_1	幽魂监牢
Metadata/Items/Maps/Map2Tier8_2	炙阳峡谷
Metadata/Items/Maps/Map2Tier8_3	夜语幽林
Metadata/Items/Maps/Map2Tier8_4	干潮林地
Metadata/Items/Maps/Map2Tier8_5	密林果园
Metadata/Items/Maps/Map2Tier9_1	滨海幽穴
Metadata/Items/Maps/Map2Tier9_2	荒芜湖域
Metadata/Items/Maps/Map2Tier9_3	冰川
Metadata/Items/Maps/Map2Tier9_4	神主居所
Metadata/Items/Maps/Map2Tier9_5	畸形亡域
Metadata/Items/Maps/MapAtlasAbyss	寂灵之渊
Metadata/Items/Maps/MapAtlasAcademy	恶灵学院
Metadata/Items/Maps/MapAtlasAcidLakes	强酸洞穴
Metadata/Items/Maps/MapAtlasArachnidNest	异蛛巢穴
Metadata/Items/Maps/MapAtlasArachnidTomb	灵虫墓穴
Metadata/Items/Maps/MapAtlasArcade	崩坏长廊
Metadata/Items/Maps/MapAtlasArena	竞技场
Metadata/Items/Maps/MapAtlasAridLake	荒芜湖域
Metadata/Items/Maps/MapAtlasArmory	装备库
Metadata/Items/Maps/MapAtlasArsenal	古兵工厂
Metadata/Items/Maps/MapAtlasAtoll	滨海山丘
Metadata/Items/Maps/MapAtlasBarrows	山林秘穴
Metadata/Items/Maps/MapAtlasBazaar	远古市集
Metadata/Items/Maps/MapAtlasBeach	危岩海滩
Metadata/Items/Maps/MapAtlasBeacon	孤岛灯塔
Metadata/Items/Maps/MapAtlasBog	瘴气泥沼
Metadata/Items/Maps/MapAtlasBurialChambers	幽闭墓领
Metadata/Items/Maps/MapAtlasCanyon	炙阳峡谷
Metadata/Items/Maps/MapAtlasCastleRuins	旧城废墟
Metadata/Items/Maps/MapAtlasCatacomb	古石陵墓
Metadata/Items/Maps/MapAtlasCavern	积水矿坑
Metadata/Items/Maps/MapAtlasCells	幽魂监牢
Metadata/Items/Maps/MapAtlasCemetery	晨曦墓地
Metadata/Items/Maps/MapAtlasChannel	秘密通道
Metadata/Items/Maps/MapAtlasChateau	古堡
Metadata/Items/Maps/MapAtlasChimera	奇美拉领域
Metadata/Items/Maps/MapAtlasColonnade	激战柱廊
Metadata/Items/Maps/MapAtlasColosseum	大决斗场
Metadata/Items/Maps/MapAtlasCore	核心
Metadata/Items/Maps/MapAtlasCourtyard	奇术之庭
Metadata/Items/Maps/MapAtlasCoves	疾风峡湾
Metadata/Items/Maps/MapAtlasCrematorium	熔岩之殿
Metadata/Items/Maps/MapAtlasCrypt	咒怨陵墓
Metadata/Items/Maps/MapAtlasCrystalOre	冰冷通道
Metadata/Items/Maps/MapAtlasDarkForest	夜语幽林
Metadata/Items/Maps/MapAtlasDesert	贫瘠之地
Metadata/Items/Maps/MapAtlasDryPeninsula	干潮林地
Metadata/Items/Maps/MapAtlasDryWoods	旱木林地
Metadata/Items/Maps/MapAtlasDunes	暮色沙丘
Metadata/Items/Maps/MapAtlasDungeon	禁魂炎狱
Metadata/Items/Maps/MapAtlasEstuary	赤寒河岸
Metadata/Items/Maps/MapAtlasExcavation	挖掘场
Metadata/Items/Maps/MapAtlasFactory	工厂遗迹
Metadata/Items/Maps/MapAtlasGhetto	赤贫居所
Metadata/Items/Maps/MapAtlasGorge	冰川
Metadata/Items/Maps/MapAtlasGraveyard	堕影墓场
Metadata/Items/Maps/MapAtlasGrotto	幽暗地穴
Metadata/Items/Maps/MapAtlasHarbingerHigh	先驱者地图
Metadata/Items/Maps/MapAtlasHarbingerLow	先驱者地图
Metadata/Items/Maps/MapAtlasHarbingerMid	先驱者地图
Metadata/Items/Maps/MapAtlasHighGardens	海滨台地
Metadata/Items/Maps/MapAtlasHydra	九头蛇巢穴
Metadata/Items/Maps/MapAtlasIvoryTemple	白玉神庙
Metadata/Items/Maps/MapAtlasJungleValley	剧毒林谷
Metadata/Items/Maps/MapAtlasLair	巢穴
Metadata/Items/Maps/MapAtlasMalformation	畸形亡域
Metadata/Items/Maps/MapAtlasMarshes	绝望沼泽
Metadata/Items/Maps/MapAtlasMaze	冥神之域
Metadata/Items/Maps/MapAtlasMesa	赤红山地
Metadata/Items/Maps/MapAtlasMineralPools	废弃矿山
Metadata/Items/Maps/MapAtlasMinotaur	牛头人迷宫
Metadata/Items/Maps/MapAtlasMudGeyser	阴晦泥滩
Metadata/Items/Maps/MapAtlasMuseum	古博物馆
Metadata/Items/Maps/MapAtlasNecropolis	魔影墓场
Metadata/Items/Maps/MapAtlasOasis	荒漠绿洲
Metadata/Items/Maps/MapAtlasOrchard	密林果园
Metadata/Items/Maps/MapAtlasOvergrownRuin	长草遗迹
Metadata/Items/Maps/MapAtlasOvergrownShrine	密草神殿
Metadata/Items/Maps/MapAtlasPalace	神域之殿
Metadata/Items/Maps/MapAtlasPhantasmagoria	魔灵幻狱
Metadata/Items/Maps/MapAtlasPhoenix	不死鸟锻台
Metadata/Items/Maps/MapAtlasPier	怒浪之港
Metadata/Items/Maps/MapAtlasPit	巨坑
Metadata/Items/Maps/MapAtlasPlateau	海风高原
Metadata/Items/Maps/MapAtlasPlaza	广场
Metadata/Items/Maps/MapAtlasPrecinct	苦行之域
Metadata/Items/Maps/MapAtlasPrimordialPool	起源之池
Metadata/Items/Maps/MapAtlasPromenade	月色回廊
Metadata/Items/Maps/MapAtlasQuarry	水晶洞穴
Metadata/Items/Maps/MapAtlasQuay	中转码头
Metadata/Items/Maps/MapAtlasRacecourse	巨型竞技场
Metadata/Items/Maps/MapAtlasRamparts	奇迹之墙
Metadata/Items/Maps/MapAtlasReef	危机海礁
Metadata/Items/Maps/MapAtlasResidence	神主居所
Metadata/Items/Maps/MapAtlasScriptorium	破旧书库
Metadata/Items/Maps/MapAtlasSewer	剧毒水道
Metadata/Items/Maps/MapAtlasShapersRealm	创世之境
Metadata/Items/Maps/MapAtlasShipyard	炽炎船坞
Metadata/Items/Maps/MapAtlasShore	暮光海滩
Metadata/Items/Maps/MapAtlasShrine	奇术秘殿
Metadata/Items/Maps/MapAtlasSpiderForest	巨蛛之林
Metadata/Items/Maps/MapAtlasSpiderLair	巨蛛巢穴
Metadata/Items/Maps/MapAtlasSprings	孢子空谷
Metadata/Items/Maps/MapAtlasStrand	致命岩滩
Metadata/Items/Maps/MapAtlasSulphurWastes	荒凉原野
Metadata/Items/Maps/MapAtlasTemple	夺魂之殿
Metadata/Items/Maps/MapAtlasTerrace	花园迷宫
Metadata/Items/Maps/MapAtlasThicket	惊惧树丛
Metadata/Items/Maps/MapAtlasTortureChamber	远古街区
Metadata/Items/Maps/MapAtlasTower	高塔
Metadata/Items/Maps/MapAtlasTropicalIsland	晴空幽岛
Metadata/Items/Maps/MapAtlasUndergroundRiver	地底之河
Metadata/Items/Maps/MapAtlasUndergroundSea	滨海幽穴
Metadata/Items/Maps/MapAtlasVaalCity	远古之城
Metadata/Items/Maps/MapAtlasVaalPyramid	瓦尔金字塔
Metadata/Items/Maps/MapAtlasVaalTemple	瓦尔密殿
Metadata/Items/Maps/MapAtlasVault	机关宝库
Metadata/Items/Maps/MapAtlasVilla	魅影别墅
Metadata/Items/Maps/MapAtlasVolcano	火山炎域
Metadata/Items/Maps/MapAtlasWastePool	死寂泥沟
Metadata/Items/Maps/MapAtlasWasteland	荒地
Metadata/Items/Maps/MapAtlasWaterways	危机水道
Metadata/Items/Maps/MapAtlasWharf	毒牙海港
Metadata/Items/Maps/MapKeyNightmareBoss	梦魇地图
Metadata/Items/Maps/MapKeyReliquary	瓦尔多地图
Metadata/Items/Maps/MapKeyShaperGuardian	塑界守卫地图
Metadata/Items/Maps/MapKeyTier1	地图（1 阶）
Metadata/Items/Maps/MapKeyTier10	地图（10 阶）
Metadata/Items/Maps/MapKeyTier11	地图（11 阶）
Metadata/Items/Maps/MapKeyTier12	地图（12 阶）
Metadata/Items/Maps/MapKeyTier13	地图（13 阶）
Metadata/Items/Maps/MapKeyTier14	地图（14 阶）
Metadata/Items/Maps/MapKeyTier15	地图（15 阶）
Metadata/Items/Maps/MapKeyTier16	地图（16 阶）
Metadata/Items/Maps/MapKeyTier2	地图（2 阶）
Metadata/Items/Maps/MapKeyTier3	地图（3 阶）
Metadata/Items/Maps/MapKeyTier4	地图（4 阶）
Metadata/Items/Maps/MapKeyTier5	地图（5 阶）
Metadata/Items/Maps/MapKeyTier6	地图（6 阶）
Metadata/Items/Maps/MapKeyTier7	地图（7 阶）
Metadata/Items/Maps/MapKeyTier8	地图（8 阶）
Metadata/Items/Maps/MapKeyTier9	地图（9 阶）
Metadata/Items/Maps/MapKeyVaalTemple	瓦尔密殿地图
Metadata/Items/Maps/MapTier10_1	魔影墓场
Metadata/Items/Maps/MapTier10_2	海风高原
Metadata/Items/Maps/MapTier10_3	远古市集
Metadata/Items/Maps/MapTier11_1	熔岩之殿
Metadata/Items/Maps/MapTier11_2	苦行之域
Metadata/Items/Maps/MapTier11_3	恶灵学院
Metadata/Items/Maps/MapTier12_1	炽炎船坞
Metadata/Items/Maps/MapTier12_2	奇术秘殿
Metadata/Items/Maps/MapTier13_1	神域之殿
Metadata/Items/Maps/MapTier13_2	奇术之庭
Metadata/Items/Maps/MapTier14_1	瓦尔密殿
Metadata/Items/Maps/MapTier1_1	咒怨陵墓
Metadata/Items/Maps/MapTier1_2	禁魂炎狱
Metadata/Items/Maps/MapTier1_3	幽暗地穴
Metadata/Items/Maps/MapTier1_4	长草遗迹
Metadata/Items/Maps/MapTier1_5	暮色沙丘
Metadata/Items/Maps/MapTier1_6	荒芜湖域
Metadata/Items/Maps/MapTier1_7	晴空幽岛
Metadata/Items/Maps/MapTier1_8	密林果园
Metadata/Items/Maps/MapTier2_1	毒牙海港
Metadata/Items/Maps/MapTier2_2	古兵工厂
Metadata/Items/Maps/MapTier2_3	惊惧树丛
Metadata/Items/Maps/MapTier2_4	滨海山丘
Metadata/Items/Maps/MapTier2_5	晨曦墓地
Metadata/Items/Maps/MapTier2_6	剧毒水道
Metadata/Items/Maps/MapTier2_7	崩坏长廊
Metadata/Items/Maps/MapTier3_1	赤贫居所
Metadata/Items/Maps/MapTier3_2	巨蛛巢穴
Metadata/Items/Maps/MapTier3_3	瓦尔金字塔
Metadata/Items/Maps/MapTier3_4	危机海礁
Metadata/Items/Maps/MapTier3_5	孢子空谷
Metadata/Items/Maps/MapTier3_6	阴晦泥滩
Metadata/Items/Maps/MapTier3_7	古博物馆
Metadata/Items/Maps/MapTier4_1	古石陵墓
Metadata/Items/Maps/MapTier4_2	密草神殿
Metadata/Items/Maps/MapTier4_3	冰冷通道
Metadata/Items/Maps/MapTier4_4	暮光海滩
Metadata/Items/Maps/MapTier4_5	巨蛛之林
Metadata/Items/Maps/MapTier4_6	月色回廊
Metadata/Items/Maps/MapTier5_1	地底之河
Metadata/Items/Maps/MapTier5_2	怒浪之港
Metadata/Items/Maps/MapTier5_3	瘴气泥沼
Metadata/Items/Maps/MapTier5_4	堕影墓场
Metadata/Items/Maps/MapTier5_5	疾风峡湾
Metadata/Items/Maps/MapTier5_6	魅影别墅
Metadata/Items/Maps/MapTier6_1	夺魂之殿
Metadata/Items/Maps/MapTier6_2	异蛛巢穴
Metadata/Items/Maps/MapTier6_3	致命岩滩
Metadata/Items/Maps/MapTier6_4	旱木林地
Metadata/Items/Maps/MapTier6_5	激战柱廊
Metadata/Items/Maps/MapTier7_1	远古街区
Metadata/Items/Maps/MapTier7_2	死寂泥沟
Metadata/Items/Maps/MapTier7_3	积水矿坑
Metadata/Items/Maps/MapTier7_4	剧毒林谷
Metadata/Items/Maps/MapTier7_5	花园迷宫
Metadata/Items/Maps/MapTier8_1	幽魂监牢
Metadata/Items/Maps/MapTier8_2	炙阳峡谷
Metadata/Items/Maps/MapTier8_3	夜语幽林
Metadata/Items/Maps/MapTier8_4	干潮林地
Metadata/Items/Maps/MapTier9_1	滨海幽穴
Metadata/Items/Maps/MapTier9_2	冥神之域
Metadata/Items/Maps/MapTier9_3	冰川
Metadata/Items/Maps/MapTier9_4	神主居所
Metadata/Items/Maps/MapWorldsAbomination	憎恨之地
Metadata/Items/Maps/MapWorldsAcademy	恶灵学院
Metadata/Items/Maps/MapWorldsAcidLakes	强酸洞穴
Metadata/Items/Maps/MapWorldsAlleyways	危城巷弄
Metadata/Items/Maps/MapWorldsAncientCity	远古之城
Metadata/Items/Maps/MapWorldsArachnidNest	异蛛巢穴
Metadata/Items/Maps/MapWorldsArachnidTomb	灵虫墓穴
Metadata/Items/Maps/MapWorldsArcade	崩坏长廊
Metadata/Items/Maps/MapWorldsArena	竞技场
Metadata/Items/Maps/MapWorldsAridLake	荒芜湖域
Metadata/Items/Maps/MapWorldsArmoury	装备库
Metadata/Items/Maps/MapWorldsArsenal	古兵工厂
Metadata/Items/Maps/MapWorldsAshenWood	旱木林地
Metadata/Items/Maps/MapWorldsAtoll	滨海山丘
Metadata/Items/Maps/MapWorldsBarrows	山林秘穴
Metadata/Items/Maps/MapWorldsBasilica	神圣大教堂
Metadata/Items/Maps/MapWorldsBazaar	远古市集
Metadata/Items/Maps/MapWorldsBeach	危岩海滩
Metadata/Items/Maps/MapWorldsBelfry	钟楼
Metadata/Items/Maps/MapWorldsBog	瘴气泥沼
Metadata/Items/Maps/MapWorldsBoneCrypt	古石陵墓
Metadata/Items/Maps/MapWorldsBrambleValley	黑棘谷地
Metadata/Items/Maps/MapWorldsBurialChambers	幽闭墓领
Metadata/Items/Maps/MapWorldsCage	恶念牢笼
Metadata/Items/Maps/MapWorldsCaldera	寂灵之渊
Metadata/Items/Maps/MapWorldsCanyon	炙阳峡谷
Metadata/Items/Maps/MapWorldsCarcass	恶臭死域
Metadata/Items/Maps/MapWorldsCastleRuins	幽影遗址
Metadata/Items/Maps/MapWorldsCells	幽魂监牢
Metadata/Items/Maps/MapWorldsCemetery	晨曦墓地
Metadata/Items/Maps/MapWorldsChambersOfImpurity	不净之殿地图
Metadata/Items/Maps/MapWorldsChannel	秘密通道
Metadata/Items/Maps/MapWorldsChateau	古堡
Metadata/Items/Maps/MapWorldsChimera	奇美拉领域
Metadata/Items/Maps/MapWorldsCitadel	幽闭城塞
Metadata/Items/Maps/MapWorldsCitySquare	城中广场
Metadata/Items/Maps/MapWorldsColdRiver	寒霜之河
Metadata/Items/Maps/MapWorldsColonnade	激战柱廊
Metadata/Items/Maps/MapWorldsColosseum	大决斗场
Metadata/Items/Maps/MapWorldsConservatory	古塔内堂
Metadata/Items/Maps/MapWorldsCoralRuins	珊瑚遗迹
Metadata/Items/Maps/MapWorldsCore	核心
Metadata/Items/Maps/MapWorldsCourthouse	失序教院
Metadata/Items/Maps/MapWorldsCourtyard	奇术之庭
Metadata/Items/Maps/MapWorldsCourtyardOfWasting	荒废之庭地图
Metadata/Items/Maps/MapWorldsCoves	疾风峡湾
Metadata/Items/Maps/MapWorldsCrimsonTemple	玫红神殿
Metadata/Items/Maps/MapWorldsCrimsonTownship	绯红小镇
Metadata/Items/Maps/MapWorldsCrystalOre	冰冷通道
Metadata/Items/Maps/MapWorldsCursedCrypt	咒怨陵墓
Metadata/Items/Maps/MapWorldsDarkForest	夜语幽林
Metadata/Items/Maps/MapWorldsDefiledCathedral	不洁教堂
Metadata/Items/Maps/MapWorldsDesert	贫瘠之地
Metadata/Items/Maps/MapWorldsDesertSpring	荒漠绿洲
Metadata/Items/Maps/MapWorldsDig	掘地之牢
Metadata/Items/Maps/MapWorldsDrySea	干枯之海
Metadata/Items/Maps/MapWorldsDunes	暮色沙丘
Metadata/Items/Maps/MapWorldsDungeon	禁魂炎狱
Metadata/Items/Maps/MapWorldsEstuary	赤寒河岸
Metadata/Items/Maps/MapWorldsExcavation	挖掘场
Metadata/Items/Maps/MapWorldsFactory	工厂遗迹
Metadata/Items/Maps/MapWorldsFields	无边原野
Metadata/Items/Maps/MapWorldsFloodedMine	积水矿坑
Metadata/Items/Maps/MapWorldsForbiddenWoods	禁断之林
Metadata/Items/Maps/MapWorldsForkingRiver	分叉之河
Metadata/Items/Maps/MapWorldsFortress	上古堡垒
Metadata/Items/Maps/MapWorldsFoundry	锻晶车间
Metadata/Items/Maps/MapWorldsFrozenCabins	冻结之舱
Metadata/Items/Maps/MapWorldsGardens	花园迷宫
Metadata/Items/Maps/MapWorldsGeode	水晶洞穴
Metadata/Items/Maps/MapWorldsGhetto	赤贫居所
Metadata/Items/Maps/MapWorldsGorge	冰川
Metadata/Items/Maps/MapWorldsGraveTrough	荒坟凹地
Metadata/Items/Maps/MapWorldsGraveyard	堕影墓场
Metadata/Items/Maps/MapWorldsGrotto	幽暗地穴
Metadata/Items/Maps/MapWorldsHarbingerHigh	先驱者地图
Metadata/Items/Maps/MapWorldsHarbingerLow	先驱者地图
Metadata/Items/Maps/MapWorldsHarbingerMid	先驱者地图
Metadata/Items/Maps/MapWorldsHarbingerUber	先驱者地图
Metadata/Items/Maps/MapWorldsHauntedMansion	幽魂宅邸
Metadata/Items/Maps/MapWorldsHydra	九头蛇巢穴
Metadata/Items/Maps/MapWorldsIceberg	极寒冰原
Metadata/Items/Maps/MapWorldsInfestedValley	疫源林谷
Metadata/Items/Maps/MapWorldsIvoryTemple	白玉神庙
Metadata/Items/Maps/MapWorldsJungleValley	剧毒林谷
Metadata/Items/Maps/MapWorldsLaboratory	实验密室
Metadata/Items/Maps/MapWorldsLair	巢穴
Metadata/Items/Maps/MapWorldsLavaChamber	熔岩之殿
Metadata/Items/Maps/MapWorldsLavaLake	熔岩之湖
Metadata/Items/Maps/MapWorldsLeyline	荒凉原野
Metadata/Items/Maps/MapWorldsLighthouse	孤岛灯塔
Metadata/Items/Maps/MapWorldsLookout	危墙之地
Metadata/Items/Maps/MapWorldsMalformation	畸形亡域
Metadata/Items/Maps/MapWorldsMarshes	绝望沼泽
Metadata/Items/Maps/MapWorldsMausoleum	王陵
Metadata/Items/Maps/MapWorldsMaze	冥神之域
Metadata/Items/Maps/MapWorldsMesa	赤红山地
Metadata/Items/Maps/MapWorldsMineralPools	废弃矿山
Metadata/Items/Maps/MapWorldsMinotaur	牛头人迷宫
Metadata/Items/Maps/MapWorldsMoonTemple	月影神殿
Metadata/Items/Maps/MapWorldsMudGeyser	阴晦泥滩
Metadata/Items/Maps/MapWorldsMuseum	古博物馆
Metadata/Items/Maps/MapWorldsNecropolis	魔影墓场
Metadata/Items/Maps/MapWorldsOrchard	密林果园
Metadata/Items/Maps/MapWorldsOvergrownRuin	长草遗迹
Metadata/Items/Maps/MapWorldsOvergrownShrine	密草神殿
Metadata/Items/Maps/MapWorldsPalace	神域之殿
Metadata/Items/Maps/MapWorldsPark	寂夜林苑
Metadata/Items/Maps/MapWorldsPen	隐晦牢狱
Metadata/Items/Maps/MapWorldsPeninsula	干潮林地
Metadata/Items/Maps/MapWorldsPhantasmagoria	魔灵幻狱
Metadata/Items/Maps/MapWorldsPhoenix	不死鸟锻台
Metadata/Items/Maps/MapWorldsPier	怒浪之港
Metadata/Items/Maps/MapWorldsPit	巨坑
Metadata/Items/Maps/MapWorldsPlateau	海风高原
Metadata/Items/Maps/MapWorldsPlaza	广场
Metadata/Items/Maps/MapWorldsPort	中转码头
Metadata/Items/Maps/MapWorldsPrecinct	苦行之域
Metadata/Items/Maps/MapWorldsPrimordialPool	起源之池
Metadata/Items/Maps/MapWorldsPromenade	月色回廊
Metadata/Items/Maps/MapWorldsRacecourse	巨型竞技场
Metadata/Items/Maps/MapWorldsRamparts	奇迹之墙
Metadata/Items/Maps/MapWorldsReef	危机海礁
Metadata/Items/Maps/MapWorldsRelicChambers	古藏密室
Metadata/Items/Maps/MapWorldsResidence	神主居所
Metadata/Items/Maps/MapWorldsSanctuary	没落圣所
Metadata/Items/Maps/MapWorldsScriptorium	破旧书库
Metadata/Items/Maps/MapWorldsSepulchre	阴暗墓冢
Metadata/Items/Maps/MapWorldsShapersRealm	创世之境
Metadata/Items/Maps/MapWorldsShipyard	炽炎船坞
Metadata/Items/Maps/MapWorldsShore	暮光海滩
Metadata/Items/Maps/MapWorldsShrine	奇术秘殿
Metadata/Items/Maps/MapWorldsSiege	围城
Metadata/Items/Maps/MapWorldsSilo	圆形秘窖
Metadata/Items/Maps/MapWorldsSpiderForest	巨蛛之林
Metadata/Items/Maps/MapWorldsSpiderLair	巨蛛巢穴
Metadata/Items/Maps/MapWorldsSprings	孢子空谷
Metadata/Items/Maps/MapWorldsStagnation	停滞区
Metadata/Items/Maps/MapWorldsStrand	致命岩滩
Metadata/Items/Maps/MapWorldsSulphurVents	硫磺蚀岸
Metadata/Items/Maps/MapWorldsSummit	寒顶之巅
Metadata/Items/Maps/MapWorldsSunkenCity	沉沦之城
Metadata/Items/Maps/MapWorldsSynthesisedWorld	幻境地图
Metadata/Items/Maps/MapWorldsTemple	夺魂之殿
Metadata/Items/Maps/MapWorldsTerrace	海滨台地
Metadata/Items/Maps/MapWorldsTheatreOfLies	谎言剧院地图
Metadata/Items/Maps/MapWorldsThicket	惊惧树丛
Metadata/Items/Maps/MapWorldsTortureChamber	远古街区
Metadata/Items/Maps/MapWorldsTower	高塔
Metadata/Items/Maps/MapWorldsToxicSewer	剧毒水道
Metadata/Items/Maps/MapWorldsTrialmaster	符文致命贪婪
Metadata/Items/Maps/MapWorldsTribunal	陨坑
Metadata/Items/Maps/MapWorldsTropicalIsland	晴空幽岛
Metadata/Items/Maps/MapWorldsUndergroundRiver	地底之河
Metadata/Items/Maps/MapWorldsUndergroundSea	滨海幽穴
Metadata/Items/Maps/MapWorldsVaalPyramid	瓦尔金字塔
Metadata/Items/Maps/MapWorldsVaalTemple	瓦尔密殿
Metadata/Items/Maps/MapWorldsVault	机关宝库
Metadata/Items/Maps/MapWorldsVilla	魅影别墅
Metadata/Items/Maps/MapWorldsVolcano	火山炎域
Metadata/Items/Maps/MapWorldsWastePool	死寂泥沟
Metadata/Items/Maps/MapWorldsWasteland	荒地
Metadata/Items/Maps/MapWorldsWaterways	危机水道
Metadata/Items/Maps/MapWorldsWharf	毒牙海港
Metadata/Items/Maps/MapWorldsZiggurat	灵祭塔庙
Metadata/Items/Masters/PirateTreasureKey	主钥
Metadata/Items/MemoryLines/MemoryLineAlva	阿尔瓦的回忆
Metadata/Items/MemoryLines/MemoryLineEinhar	伊恩哈尔的回忆
Metadata/Items/MemoryLines/MemoryLineKirac	奇拉克的回忆
Metadata/Items/MemoryLines/MemoryLineNiko	尼克的回忆
Metadata/Items/Metamorphosis/MetamorphosisBrain	灾变中枢
Metadata/Items/Metamorphosis/MetamorphosisEye	灾变视界
Metadata/Items/Metamorphosis/MetamorphosisHeart	灾变核心
Metadata/Items/Metamorphosis/MetamorphosisLiver	灾变转化
Metadata/Items/Metamorphosis/MetamorphosisLung	灾变呼吸
Metadata/Items/MicrotransactionCurrency/GiftBox1x1	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox1x2	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox1x3	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox1x4	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox2x1	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox2x2	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox2x3	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox2x4	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox3x1	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox3x2	礼物包裹
Metadata/Items/MicrotransactionCurrency/GiftBox4x1	礼物包裹
Metadata/Items/MicrotransactionCurrency/HiddenItem1x1	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem1x1Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem1x2	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem1x2Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem1x3	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem1x3Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem1x4	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem1x4Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x1	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x1Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x2	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x2Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x3	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x3Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x4	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem2x4Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem3x1	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem3x1Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem3x2	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem3x2Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem4x1	隐藏物品
Metadata/Items/MicrotransactionCurrency/HiddenItem4x1Ritual	隐藏物品
Metadata/Items/MicrotransactionCurrency/MicrotransactionMysteryBoxWrapper	神秘宝箱
Metadata/Items/MicrotransactionCurrency/MicrotransactionTencentEventCoin4	劳动勋章
Metadata/Items/MicrotransactionCurrency/MicrotransactionWrapper1x1	商城物品礼盒
Metadata/Items/MicrotransactionCurrency/MicrotransactionWrapper1x2	商城物品礼盒
Metadata/Items/MicrotransactionCurrency/MicrotransactionWrapper2x1	商城物品礼盒
Metadata/Items/MicrotransactionCurrency/MicrotransactionWrapper2x2	商城物品礼盒
Metadata/Items/MicrotransactionCurrency/MicrotransactionWrapper2x3	商城物品礼盒
Metadata/Items/NecropolisPacks/AbyssNecropolisPack	深渊之不灭余烬
Metadata/Items/NecropolisPacks/AbyssNecropolisPackFlaring	深渊之耀焰不灭余烬
Metadata/Items/NecropolisPacks/ArohonguiNecropolisPack	亚欧红古之不灭余烬
Metadata/Items/NecropolisPacks/AzmeriGruthkulNecropolisPack	荒林野兽之不灭余烬
Metadata/Items/NecropolisPacks/AzmeriTreantNecropolisPack	荒林树精之不灭余烬
Metadata/Items/NecropolisPacks/AzmeriVoodooNecropolisPack	荒林教徒之不灭余烬
Metadata/Items/NecropolisPacks/AzmeriVoodooNecropolisPackFlaring	荒林教徒之耀焰不灭余烬
Metadata/Items/NecropolisPacks/BestiaryNecropolisPackFlaring	初生之耀焰不灭余烬
Metadata/Items/NecropolisPacks/BetrayalAssassin	辛迪加刺客之不灭余烬
Metadata/Items/NecropolisPacks/BetrayalCart	辛迪加护卫队之不灭余烬
Metadata/Items/NecropolisPacks/BetrayalFortress	辛迪加守卫之不灭余烬
Metadata/Items/NecropolisPacks/BetrayalLaboratory	辛迪加研究者之不灭余烬
Metadata/Items/NecropolisPacks/BreachChaosNecropolisPack	夏乌拉之不灭余烬
Metadata/Items/NecropolisPacks/BreachColdNecropolisPack	托沃之不灭余烬
Metadata/Items/NecropolisPacks/BreachFireNecropolisPack	索伏之不灭余烬
Metadata/Items/NecropolisPacks/BreachLightningNecropolisPack	艾许之不灭余烬
Metadata/Items/NecropolisPacks/BreachPhysicalNecropolisPack	乌尔尼多之不灭余烬
Metadata/Items/NecropolisPacks/CrusaderNecropolisPack	圣战者之不灭余烬
Metadata/Items/NecropolisPacks/CurrencyPack	具现财富之不灭余烬
Metadata/Items/NecropolisPacks/ElderNecropolisPack	裂界者之不灭余烬
Metadata/Items/NecropolisPacks/ExpeditionDannigNecropolisPack	烈日骑士之不灭余烬
Metadata/Items/NecropolisPacks/ExpeditionGwennenNecropolisPack	裂环之不灭余烬
Metadata/Items/NecropolisPacks/ExpeditionNecropolisPackFlaring	卡古兰之耀焰不灭余烬
Metadata/Items/NecropolisPacks/ExpeditionRogNecropolisPack	圣杯教团之不灭余烬
Metadata/Items/NecropolisPacks/ExpeditionTujenNecropolisPack	黑镰之不灭余烬
Metadata/Items/NecropolisPacks/FlaringAtziri	瓦尔之耀焰不灭余烬
Metadata/Items/NecropolisPacks/FlaringBreachlords	裂隙领主之耀焰不灭余烬
Metadata/Items/NecropolisPacks/FrogsNecropolisPack	蛙群之不灭余烬
Metadata/Items/NecropolisPacks/GemlingCold2NecropolisPack	炮击古灵之不灭余烬
Metadata/Items/NecropolisPacks/GemlingColdNecropolisPack	霜法古灵之不灭余烬
Metadata/Items/NecropolisPacks/GemlingFire2NecropolisPack	狂暴古灵之不灭余烬
Metadata/Items/NecropolisPacks/GemlingFireNecropolisPack	争斗古灵之不灭余烬
Metadata/Items/NecropolisPacks/GemlingLightningNecropolisPack	灵法古灵之不灭余烬
Metadata/Items/NecropolisPacks/HeistScientistNecropolisPackFlaring	科学家之耀焰不灭余烬
Metadata/Items/NecropolisPacks/HinekoraNecropolisPack	辛格拉之不灭余烬
Metadata/Items/NecropolisPacks/HunterNecropolisPack	猎人之不灭余烬
Metadata/Items/NecropolisPacks/KitavaNecropolisPack	奇塔弗之不灭余烬
Metadata/Items/NecropolisPacks/LegionEternalNecropolisPack	永恒军团之不灭余烬
Metadata/Items/NecropolisPacks/LegionKaruiNecropolisPack	卡鲁军团之不灭余烬
Metadata/Items/NecropolisPacks/LegionMarakethNecropolisPack	马拉克斯军团之不灭余烬
Metadata/Items/NecropolisPacks/LegionTemplarNecropolisPack	圣堂军团之不灭余烬
Metadata/Items/NecropolisPacks/LegionVaalNecropolisPack	瓦尔军团之不灭余烬
Metadata/Items/NecropolisPacks/MeatsackNecropolisPack	血肉皮囊之不灭余烬
Metadata/Items/NecropolisPacks/NgamahuNecropolisPack	努葛玛呼之不灭余烬
Metadata/Items/NecropolisPacks/RamakoNecropolisPack	雷默科之不灭余烬
Metadata/Items/NecropolisPacks/RangokuraiNecropolisPack	隆戈库莱之不灭余烬
Metadata/Items/NecropolisPacks/RatsNecropolisPack	鼠群之不灭余烬
Metadata/Items/NecropolisPacks/RedeemerNecropolisPack	救赎者之不灭余烬
Metadata/Items/NecropolisPacks/RogueExiles	混乱之不灭余烬
Metadata/Items/NecropolisPacks/ScourgeDemonNecropolisPack	科塔席之不灭余烬
Metadata/Items/NecropolisPacks/ScourgeFleshNecropolisPack	咕尔之不灭余烬
Metadata/Items/NecropolisPacks/ScourgePaleNecropolisPack	贝达特之不灭余烬
Metadata/Items/NecropolisPacks/ShaperNecropolisPack	塑界者之不灭余烬
Metadata/Items/NecropolisPacks/SulphiteNecropolisPack	亚硫酸之不灭余烬
Metadata/Items/NecropolisPacks/SynthesisBeasts	融合狂怒之不灭余烬
Metadata/Items/NecropolisPacks/TasalioNecropolisPack	塔萨里奥之不灭余烬
Metadata/Items/NecropolisPacks/TawhoaNecropolisPack	塔赫亚之不灭余烬
Metadata/Items/NecropolisPacks/TotemPack	伪神之不灭余烬
Metadata/Items/NecropolisPacks/TukohamaNecropolisPack	图克哈玛之不灭余烬
Metadata/Items/NecropolisPacks/UltimatumChaosGolems	试炼核心之不灭余烬
Metadata/Items/NecropolisPacks/UltimatumGuards	试炼守卫之不灭余烬
Metadata/Items/NecropolisPacks/UntainedBeastsNecropolisPack	纯净野兽之不灭余烬
Metadata/Items/NecropolisPacks/UntaintedFrogsNecropolisPack	纯净裂齿兽之不灭余烬
Metadata/Items/NecropolisPacks/UntaintedIguanasNecropolisPack	纯净龙蜥之不灭余烬
Metadata/Items/NecropolisPacks/UntaintedMonkeysNecropolisPack	纯净灵猿之不灭余烬
Metadata/Items/NecropolisPacks/UntaintedRhoasNecropolisPack	纯净恐喙鸟之不灭余烬
Metadata/Items/NecropolisPacks/UntaintedRootspidersNecropolisPack	纯净吞噬者之不灭余烬
Metadata/Items/NecropolisPacks/UntaintedSandspittersNecropolisPack	纯净吐沙蟹之不灭余烬
Metadata/Items/NecropolisPacks/ValakoNecropolisPack	瓦拉克之不灭余烬
Metadata/Items/NecropolisPacks/WarlordNecropolisPack	督军之不灭余烬
Metadata/Items/PantheonSouls/PantheonSoulAbberathUpgrade1	已捕获的撼地者米福德之魂
Metadata/Items/PantheonSouls/PantheonSoulArakaaliUpgrade1	已捕获的切断者马雷格罗之魂
Metadata/Items/PantheonSouls/PantheonSoulArakaaliUpgrade2	已捕获的寡妇制造者阿玛拉之魂
Metadata/Items/PantheonSouls/PantheonSoulArakaaliUpgrade3	已捕获的旱地恐喙鸟之魂
Metadata/Items/PantheonSouls/PantheonSoulBrineKingUpgrade1	已捕获的海之雄狮娜萨之魂
Metadata/Items/PantheonSouls/PantheonSoulBrineKingUpgrade2	已捕获的幽足坦纳尔队长之魂
Metadata/Items/PantheonSouls/PantheonSoulBrineKingUpgrade3	已捕获的恐惧之雷之魂
Metadata/Items/PantheonSouls/PantheonSoulGarukhanUpgrade1	已捕获的恶灵铁匠之魂
Metadata/Items/PantheonSouls/PantheonSoulGruthkulUpgrade1	已捕获的雷吉加候灵魂
Metadata/Items/PantheonSouls/PantheonSoulLunarisUpgrade1	已捕获的被诅咒的克莱奔船长之魂
Metadata/Items/PantheonSouls/PantheonSoulLunarisUpgrade2	已捕获的冬之碎片之魂
Metadata/Items/PantheonSouls/PantheonSoulLunarisUpgrade3	已捕获的冻灵之魂
Metadata/Items/PantheonSouls/PantheonSoulRalakeshUpgrade1	已捕获的权利猎人德里克之魂
Metadata/Items/PantheonSouls/PantheonSoulRyslathaUpgrade1	已捕获的传奇神盗罗格斯之魂
Metadata/Items/PantheonSouls/PantheonSoulShakariUpgrade1	已捕获的漂泊畏灵之魂
Metadata/Items/PantheonSouls/PantheonSoulSolarisUpgrade1	已捕获的巨力欧克之魂
Metadata/Items/PantheonSouls/PantheonSoulSolarisUpgrade2	已捕获的毁灭者奇塔弗之魂
Metadata/Items/PantheonSouls/PantheonSoulSolarisUpgrade3	已捕获的烈焰之森之魂
Metadata/Items/PantheonSouls/PantheonSoulTukohamaUpgrade1	已捕获的起乱者塔辛之魂
Metadata/Items/PantheonSouls/PantheonSoulYugulUpgrade1	已捕获的微光巨侍法赫西之魂
Metadata/Items/QuestItems/Act10/AvariusStaff	纯净之杖
Metadata/Items/QuestItems/Act10/Book-a10q3	技能之书
Metadata/Items/QuestItems/Act10/Book-a10q4	后悔之书
Metadata/Items/QuestItems/Act10/Book-a10q6	技能之书
Metadata/Items/QuestItems/Act10/Potion	真爱药水
Metadata/Items/QuestItems/Act10/Teardrop	海神之泪
Metadata/Items/QuestItems/Act11/CleansingFireMapDeviceAlteration	锃亮的星盘
Metadata/Items/QuestItems/Act11/DominusKey	宝库钥匙
Metadata/Items/QuestItems/Act11/MavenMapDeviceAlteration	贤主信标
Metadata/Items/QuestItems/Act11/TangleMapDeviceAlteration	血肉罗盘
Metadata/Items/QuestItems/Act4/Book-a4q6	技能之书
Metadata/Items/QuestItems/Act4/DaressoGem	欲望之眼
Metadata/Items/QuestItems/Act4/KaomGem	愤怒之眼
Metadata/Items/QuestItems/Act4/RedBanner	迪虚瑞特的红旗
Metadata/Items/QuestItems/Act5/Book-a5q3	技能之书
Metadata/Items/QuestItems/Act5/Book-a5q7	技能之书
Metadata/Items/QuestItems/Act5/KitavaKey	纯净之印
Metadata/Items/QuestItems/Act5/Miasmeter	米亚斯表
Metadata/Items/QuestItems/Act5/TemplarCourtKey	狂巫之眼
Metadata/Items/QuestItems/Act5/Torment1	图克哈玛之牙
Metadata/Items/QuestItems/Act5/Torment2	辛格拉之发
Metadata/Items/QuestItems/Act5/Torment3	瓦拉克之颚
Metadata/Items/QuestItems/Act5/VaultKeyLeft	奉献之钥
Metadata/Items/QuestItems/Act5/VaultKeyRight	力量之钥
Metadata/Items/QuestItems/Act6/BestelsManuscript	毕斯特的手稿
Metadata/Items/QuestItems/Act6/BlackFlag	黑旗
Metadata/Items/QuestItems/Act6/Book-a6q3	技能之书
Metadata/Items/QuestItems/Act6/Book-a6q4	后悔之书
Metadata/Items/QuestItems/Act6/Book-a6q6	技能之书
Metadata/Items/QuestItems/Act6/Book-a6q7	技能之书
Metadata/Items/QuestItems/Act6/KaruiEye	征服之眼
Metadata/Items/QuestItems/Act7/BlackVenom	灾厄毒液
Metadata/Items/QuestItems/Act7/Book-a7q1	技能之书
Metadata/Items/QuestItems/Act7/Book-a7q3	技能之书
Metadata/Items/QuestItems/Act7/Book-a7q6	技能之书
Metadata/Items/QuestItems/Act7/Book-a7q9	技能之书
Metadata/Items/QuestItems/Act7/Firefly1	萤火虫
Metadata/Items/QuestItems/Act7/Firefly2	萤火虫
Metadata/Items/QuestItems/Act7/Firefly3	萤火虫
Metadata/Items/QuestItems/Act7/Firefly4	萤火虫
Metadata/Items/QuestItems/Act7/Firefly5	萤火虫
Metadata/Items/QuestItems/Act7/Firefly6	萤火虫
Metadata/Items/QuestItems/Act7/Firefly7	萤火虫
Metadata/Items/QuestItems/Act7/GreustNecklace	古斯特的项链
Metadata/Items/QuestItems/Act7/KisharaStar	琪莎拉之星
Metadata/Items/QuestItems/Act7/MaligaroMap	马雷格罗的地图
Metadata/Items/QuestItems/Act7/ObsidianKey	黑曜石钥匙
Metadata/Items/QuestItems/Act7/SilverLocket	银色吊坠
Metadata/Items/QuestItems/Act8/AnkhOfEternity	永恒十字架
Metadata/Items/QuestItems/Act8/Book-a8q4	技能之书
Metadata/Items/QuestItems/Act8/Book-a8q6	技能之书
Metadata/Items/QuestItems/Act8/Book-a8q7	技能之书
Metadata/Items/QuestItems/Act8/LunarisOrb	月影法珠
Metadata/Items/QuestItems/Act8/SolarisOrb	日耀法珠
Metadata/Items/QuestItems/Act8/WingsOfVastiri	瓦斯提里之翼
Metadata/Items/QuestItems/Act9/Book-a9q2	技能之书
Metadata/Items/QuestItems/Act9/Book-a9q4	后悔之书
Metadata/Items/QuestItems/Act9/Book-a9q5	技能之书
Metadata/Items/QuestItems/Act9/BottledStorm	风暴之瓶
Metadata/Items/QuestItems/Act9/Calendar	命运之历
Metadata/Items/QuestItems/Act9/Ingredient1	特拉珊粉
Metadata/Items/QuestItems/Act9/Ingredient2	蛇怪酸液
Metadata/Items/QuestItems/Act9/SekhemaFeather	领袖之羽
Metadata/Items/QuestItems/Act9/StormSword	风暴之刃
Metadata/Items/QuestItems/AllFlameLantern1	不灭之火
Metadata/Items/QuestItems/AllFlameLanternDeepwater	不灭之火
Metadata/Items/QuestItems/BanditAmulets/CombinedAmulet	巨灵之印
Metadata/Items/QuestItems/BanditAmulets/DexAmulet	克雷顿的古灵之记
Metadata/Items/QuestItems/BanditAmulets/IntAmulet	阿莉亚的古灵之记
Metadata/Items/QuestItems/BanditAmulets/StrAmulet	欧克的古灵之记
Metadata/Items/QuestItems/BossAllflameDeepwater	维尔卡的不灭之火
Metadata/Items/QuestItems/Busts/Bust1	赫克特：提图瑟的半身像
Metadata/Items/QuestItems/Busts/Bust2	盖厄斯：山特立的半身像
Metadata/Items/QuestItems/Busts/Bust3	穆希尔斯：狮眼的半身像
Metadata/Items/QuestItems/Chayula/BodyPart1	荆棘之颅
Metadata/Items/QuestItems/Chayula/BodyPart10	尖刺之肢
Metadata/Items/QuestItems/Chayula/BodyPart2	紧扣之颅
Metadata/Items/QuestItems/Chayula/BodyPart3	口噬之手
Metadata/Items/QuestItems/Chayula/BodyPart4	棘藤之爪
Metadata/Items/QuestItems/Chayula/BodyPart5	凋零之肢
Metadata/Items/QuestItems/Chayula/BodyPart6	畸生之肢
Metadata/Items/QuestItems/Chayula/BodyPart7	秽污之手
Metadata/Items/QuestItems/Chayula/BodyPart8	弗伦之首
Metadata/Items/QuestItems/Chayula/BodyPart9	裂隙领主肢体
Metadata/Items/QuestItems/Deepwater/DeepwaterQuestDucat1	贪婪深渊之纪念币
Metadata/Items/QuestItems/Deepwater/DeepwaterQuestDucat2	邪秽血族之纪念币
Metadata/Items/QuestItems/Deepwater/DeepwaterQuestDucat3	索阿萨赠礼之纪念币
Metadata/Items/QuestItems/Deepwater/DeepwaterQuestDucat4	不死之海之纪念币
Metadata/Items/QuestItems/Deepwater/DeepwaterQuestDucat5	魔虾岛之纪念币
Metadata/Items/QuestItems/Deepwater/DeepwaterQuestDucat6	陨星之纪念币
Metadata/Items/QuestItems/Deepwater/DeepwaterUpgradePiece1	招魂风箱
Metadata/Items/QuestItems/Deepwater/DeepwaterUpgradePiece2	硫磺滤器
Metadata/Items/QuestItems/Deepwater/DeepwaterUpgradePiece3	幽魂灌注器
Metadata/Items/QuestItems/Deepwater/DeepwaterUpgradePiece4	炼金交换器
Metadata/Items/QuestItems/Deepwater/DeepwaterUpgradePiece5	禁断经卷
Metadata/Items/QuestItems/Fairgraves/Decanter	聚魂美酒
Metadata/Items/QuestItems/Fairgraves/Fruit	切特斯的梅果
Metadata/Items/QuestItems/Glyphs/Glyph1	雕纹:孔螺
Metadata/Items/QuestItems/Glyphs/Glyph2	雕纹:菊纹
Metadata/Items/QuestItems/Glyphs/Glyph3	雕纹:长春花
Metadata/Items/QuestItems/GoldenHand	黄金之手
Metadata/Items/QuestItems/GoldenPages/Page1	黄金之页
Metadata/Items/QuestItems/GoldenPages/Page2	黄金之页
Metadata/Items/QuestItems/GoldenPages/Page3	黄金之页
Metadata/Items/QuestItems/GoldenPages/Page4	黄金之页
Metadata/Items/QuestItems/Hellscape/BloodCrucible	赤炼玄炉
Metadata/Items/QuestItems/Hellscape/DreamFurnace	梦想熔炉
Metadata/Items/QuestItems/Hellscape/VisceraCauldron	脏腑之炉
Metadata/Items/QuestItems/InfernalTalc	炼狱之粉
Metadata/Items/QuestItems/Labyrinth/Trinkets/BaneOfTheLoyal	忠臣之灾
Metadata/Items/QuestItems/Labyrinth/Trinkets/BlackRoseOfAnarchy	混沌蔷薇
Metadata/Items/QuestItems/Labyrinth/Trinkets/CogsOfDisruption	瓦解之轮
Metadata/Items/QuestItems/Labyrinth/Trinkets/CubeOfAbsorption	融合方晶
Metadata/Items/QuestItems/Labyrinth/Trinkets/HeartOfTheGargoyle	石像之心
Metadata/Items/QuestItems/Labyrinth/Trinkets/OrbOfElementalEssence	元素核心之球
Metadata/Items/QuestItems/Labyrinth/Trinkets/PortalShredder	时空之门破坏者
Metadata/Items/QuestItems/Labyrinth/Trinkets/RodOfDetonation	爆裂之杖
Metadata/Items/QuestItems/Labyrinth/Trinkets/SandOfEternity	永恒之沙
Metadata/Items/QuestItems/Labyrinth/Trinkets/VialOfPower	力量药剂
Metadata/Items/QuestItems/MapUpgrades/MapUpgradeTierTo16	裂界之玉
Metadata/Items/QuestItems/MedicineSet1	医药箱
Metadata/Items/QuestItems/PoisonSkillGem	邪影宝石
Metadata/Items/QuestItems/PoisonSpear	马雷格罗的尖刺
Metadata/Items/QuestItems/RibbonSpool	缎带之轴
Metadata/Items/QuestItems/Sanctum/SanctumKeyQuest	湮灭永生死灵之书
Metadata/Items/QuestItems/Sentinel/Controller	近卫控制器
Metadata/Items/QuestItems/SewerKeys	下水道钥匙
Metadata/Items/QuestItems/ShaperKey	塑界者之钥
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookBlackStar	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookCleansingFire	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookElder	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookFirstMemoryBoss	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookInfiniteHunger	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookMaven	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookSecondMemoryBoss	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookTangle	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/AtlasSkillBookThirdMemoryBoss	异界图鉴技能之书
Metadata/Items/QuestItems/SkillBooks/BanditRespecAlira	抉择之书
Metadata/Items/QuestItems/SkillBooks/BanditRespecEramir	抉择之书
Metadata/Items/QuestItems/SkillBooks/BanditRespecKraityn	抉择之书
Metadata/Items/QuestItems/SkillBooks/BanditRespecOak	抉择之书
Metadata/Items/QuestItems/SkillBooks/Book-a1q6	技能之书
Metadata/Items/QuestItems/SkillBooks/Book-a1q7	技能之书
Metadata/Items/QuestItems/SkillBooks/Book-a1q8	后悔之书
Metadata/Items/QuestItems/SkillBooks/Book-a1q9	技能之书
Metadata/Items/QuestItems/SkillBooks/Book-a2q5	技能之书
Metadata/Items/QuestItems/SkillBooks/Book-a3q11v0	技能之书
Metadata/Items/QuestItems/SkillBooks/Book-a3q11v1	技能之书
Metadata/Items/QuestItems/SkillBooks/Book-a3q11v2	技能之书
Metadata/Items/QuestItems/SkillBooks/Book-a3q9	技能之书
Metadata/Items/QuestItems/SkillBooks/DelevelBook	逆行之书
Metadata/Items/QuestItems/SkillBooks/Descent2_1	技能之书
Metadata/Items/QuestItems/SkillBooks/Descent2_2	技能之书
Metadata/Items/QuestItems/SkillBooks/Descent2_3	技能之书
Metadata/Items/QuestItems/SkillBooks/Descent2_4	技能之书
Metadata/Items/QuestItems/SpikeSealKey	奇术徽章
Metadata/Items/QuestItems/SulphiteFlask	托麦迪克亚硫酸
Metadata/Items/QuestItems/TolmanBracelet	托尔曼的手镯
Metadata/Items/QuestItems/TowerKey	神塔之钥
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
Metadata/Items/Quivers/QuiverGamble	随机箭袋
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
Metadata/Items/Relics/AtlasRelic1x1	小型雕像
Metadata/Items/Relics/AtlasRelic1x1Gamble	随机小型雕像
Metadata/Items/Relics/AtlasRelic1x2	卡马萨雕像
Metadata/Items/Relics/AtlasRelic1x2Gamble	随机卡马萨雕像
Metadata/Items/Relics/AtlasRelic1x3	图腾雕像
Metadata/Items/Relics/AtlasRelic1x3Gamble	随机图腾雕像
Metadata/Items/Relics/AtlasRelic2x1	权贵雕像
Metadata/Items/Relics/AtlasRelic2x1Gamble	随机权贵雕像
Metadata/Items/Relics/AtlasRelic2x2	征服者雕像
Metadata/Items/Relics/AtlasRelic2x2Gamble	随机征服者雕像
Metadata/Items/Relics/AtlasRelic3x1	埋葬雕像
Metadata/Items/Relics/AtlasRelic3x1Gamble	随机埋葬雕像
Metadata/Items/Relics/Relic1x2	[请勿使用]香炉遗物
Metadata/Items/Relics/Relic1x3	[请勿使用]圣歌遗物
Metadata/Items/Relics/Relic1x4	[请勿使用]烛台遗物
Metadata/Items/Relics/Relic2x1	[请勿使用]壶瓮遗物
Metadata/Items/Relics/Relic2x2	[请勿使用]匣柜遗物
Metadata/Items/Relics/Relic3x1	[请勿使用]典籍遗物
Metadata/Items/Relics/Relic4x1	[请勿使用]纸草遗物
Metadata/Items/Relics/SanctumRelic1x2	香炉遗物
Metadata/Items/Relics/SanctumRelic1x3	圣歌遗物
Metadata/Items/Relics/SanctumRelic1x4	烛台遗物
Metadata/Items/Relics/SanctumRelic2x1	壶瓮遗物
Metadata/Items/Relics/SanctumRelic2x2	匣柜遗物
Metadata/Items/Relics/SanctumRelic3x1	典籍遗物
Metadata/Items/Relics/SanctumRelic4x1	纸草遗物
Metadata/Items/Relics/SanctumSpecialRelic1	圣洁遗物
Metadata/Items/Relics/SanctumSpecialRelic2	圣洁遗物
Metadata/Items/Relics/SanctumSpecialRelic3	圣洁遗物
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
Metadata/Items/Rings/RingGamble	随机戒指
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
Metadata/Items/Sanctum/SanctumFloor1	禁域档案室研究
Metadata/Items/Sanctum/SanctumFloor2	禁域宝库研究
Metadata/Items/Sanctum/SanctumFloor3	禁域教堂研究
Metadata/Items/Sanctum/SanctumFloor4	禁域墓场研究
Metadata/Items/Sanctum/SanctumKey	禁域典籍
Metadata/Items/Scarabs/ScarabAbyss1	锈蚀的深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyss2	闪耀的深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyss3	镀金的深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyss4	有翼的深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyssNew1	深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyssNew2	结群之深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyssNew3	下降之深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyssNew4	水晶之深渊圣甲虫
Metadata/Items/Scarabs/ScarabAbyssNew5	配偶之深渊圣甲虫
Metadata/Items/Scarabs/ScarabAnarchy1	混乱圣甲虫
Metadata/Items/Scarabs/ScarabAnarchy2	巨化之混乱圣甲虫
Metadata/Items/Scarabs/ScarabAnarchy3	结伴之混乱圣甲虫
Metadata/Items/Scarabs/ScarabAnarchy4	卓越之混乱圣甲虫
Metadata/Items/Scarabs/ScarabBeasts1	锈蚀的猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBeasts2	闪耀的猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBeasts3	镀金的猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBeasts4	有翼的猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBeasts4a	大地之诱
Metadata/Items/Scarabs/ScarabBeasts4b	苍空之诱
Metadata/Items/Scarabs/ScarabBeasts4c	暗夜之诱
Metadata/Items/Scarabs/ScarabBeasts4d	深海之诱
Metadata/Items/Scarabs/ScarabBeastsNew1	猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBeastsNew2	兽群之猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBeastsNew3	复制之猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBeastsNew4	暮鸦之猎魔圣甲虫
Metadata/Items/Scarabs/ScarabBetrayal1	背叛者圣甲虫
Metadata/Items/Scarabs/ScarabBetrayal2	不灭余烬之背叛者圣甲虫
Metadata/Items/Scarabs/ScarabBetrayal3	增援之背叛者圣甲虫
Metadata/Items/Scarabs/ScarabBetrayal4	不破之背叛者圣甲虫
Metadata/Items/Scarabs/ScarabBeyond1	超越圣甲虫
Metadata/Items/Scarabs/ScarabBeyond2	腐化之超越圣甲虫
Metadata/Items/Scarabs/ScarabBeyond3	放血之超越圣甲虫
Metadata/Items/Scarabs/ScarabBeyond4	复兴之超越圣甲虫
Metadata/Items/Scarabs/ScarabBeyond5	侵袭之超越圣甲虫
Metadata/Items/Scarabs/ScarabBlight1	锈蚀的菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlight2	闪耀的菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlight3	镀金的菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlight4	有翼的菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlightNew1	菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlightNew2	丰饶之菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlightNew3	菌心之菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlightNew4	繁茂之菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBlightNew5	活跃之菌潮圣甲虫
Metadata/Items/Scarabs/ScarabBreach1	锈蚀的裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreach2	闪耀的裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreach3	镀金的裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreach4	有翼的裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreachNew1	虫群之裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreachNew2	逐梦者之圣甲虫
Metadata/Items/Scarabs/ScarabBreachNew3	不稳之裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreachNew4	元帅之裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreachNew5	狂怒虫群之裂隙圣甲虫
Metadata/Items/Scarabs/ScarabBreachNew6	增涌共鸣之裂隙圣甲虫
Metadata/Items/Scarabs/ScarabDelirium1	惊悸迷雾圣甲虫
Metadata/Items/Scarabs/ScarabDelirium2	狂躁之惊悸迷雾圣甲虫
Metadata/Items/Scarabs/ScarabDelirium3	偏执之惊悸迷雾圣甲虫
Metadata/Items/Scarabs/ScarabDelirium4	神经之惊悸迷雾圣甲虫
Metadata/Items/Scarabs/ScarabDelirium5	妄念之惊悸迷雾圣甲虫
Metadata/Items/Scarabs/ScarabDivinationCards1	锈蚀的神恩圣甲虫
Metadata/Items/Scarabs/ScarabDivinationCards2	闪耀的神恩圣甲虫
Metadata/Items/Scarabs/ScarabDivinationCards3	镀金的神恩圣甲虫
Metadata/Items/Scarabs/ScarabDivinationCards4	有翼的神恩圣甲虫
Metadata/Items/Scarabs/ScarabDivinationCardsNew1	遁世之神恩圣甲虫
Metadata/Items/Scarabs/ScarabDivinationCardsNew2	充裕之神恩圣甲虫
Metadata/Items/Scarabs/ScarabDivinationCardsNew3	搜掠之神恩圣甲虫
Metadata/Items/Scarabs/ScarabDomination1	支配圣甲虫
Metadata/Items/Scarabs/ScarabDomination2	幽灵之支配圣甲虫
Metadata/Items/Scarabs/ScarabDomination3	进化之支配圣甲虫
Metadata/Items/Scarabs/ScarabDomination4	惊魂之支配圣甲虫
Metadata/Items/Scarabs/ScarabElderRares1	锈蚀的裂界者圣甲虫
Metadata/Items/Scarabs/ScarabElderRares2	闪耀的裂界者圣甲虫
Metadata/Items/Scarabs/ScarabElderRares3	镀金的裂界者圣甲虫
Metadata/Items/Scarabs/ScarabElderRares4	有翼的裂界者圣甲虫
Metadata/Items/Scarabs/ScarabEssence1	精华圣甲虫
Metadata/Items/Scarabs/ScarabEssence2	升格之精华圣甲虫
Metadata/Items/Scarabs/ScarabEssence3	稳定之精华圣甲虫
Metadata/Items/Scarabs/ScarabEssence4	钙化之精华圣甲虫
Metadata/Items/Scarabs/ScarabEssence5	应变之精华圣甲虫
Metadata/Items/Scarabs/ScarabExpedition1	先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabExpedition2	觅符之先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabExpedition3	维金之先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabExpedition4	灌注之先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabExpedition5	考古之先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabHarbinger1	锈蚀的先驱圣甲虫
Metadata/Items/Scarabs/ScarabHarbinger2	闪耀的先驱圣甲虫
Metadata/Items/Scarabs/ScarabHarbinger3	镀金的先驱圣甲虫
Metadata/Items/Scarabs/ScarabHarbinger4	有翼的先驱者圣甲虫
Metadata/Items/Scarabs/ScarabHarbingerNew1	先驱圣甲虫
Metadata/Items/Scarabs/ScarabHarbingerNew2	尖碑之先驱圣甲虫
Metadata/Items/Scarabs/ScarabHarbingerNew3	代位之先驱圣甲虫
Metadata/Items/Scarabs/ScarabHarbingerNew4	战利之先驱圣甲虫
Metadata/Items/Scarabs/ScarabHarvest1	庄园圣甲虫
Metadata/Items/Scarabs/ScarabHarvest2	倍增之庄园圣甲虫
Metadata/Items/Scarabs/ScarabHarvest3	富饶之庄园圣甲虫
Metadata/Items/Scarabs/ScarabIncursion1	穿越圣甲虫
Metadata/Items/Scarabs/ScarabIncursion2	侵入之穿越圣甲虫
Metadata/Items/Scarabs/ScarabIncursion3	冠军之穿越圣甲虫
Metadata/Items/Scarabs/ScarabIncursion4	时流之穿越圣甲虫
Metadata/Items/Scarabs/ScarabInfluenceNew1	塑界者之影响圣甲虫
Metadata/Items/Scarabs/ScarabInfluenceNew2	裂界者之影响圣甲虫
Metadata/Items/Scarabs/ScarabInfluenceNew3	部落之影响圣甲虫
Metadata/Items/Scarabs/ScarabInfluenceNew4	干涉之影响圣甲虫
Metadata/Items/Scarabs/ScarabLegion1	锈蚀的军团圣甲虫
Metadata/Items/Scarabs/ScarabLegion2	闪耀的军团圣甲虫
Metadata/Items/Scarabs/ScarabLegion3	镀金的军团圣甲虫
Metadata/Items/Scarabs/ScarabLegion4	有翼的军团圣甲虫
Metadata/Items/Scarabs/ScarabLegionNew1	军团圣甲虫
Metadata/Items/Scarabs/ScarabLegionNew2	军官之军团圣甲虫
Metadata/Items/Scarabs/ScarabLegionNew3	宝藏之军团圣甲虫
Metadata/Items/Scarabs/ScarabLegionNew4	丝克玛之军团圣甲虫
Metadata/Items/Scarabs/ScarabLegionNew5	永战之军团圣甲虫
Metadata/Items/Scarabs/ScarabMaps1	锈蚀的制图者圣甲虫
Metadata/Items/Scarabs/ScarabMaps2	闪耀的的制图者圣甲虫
Metadata/Items/Scarabs/ScarabMaps3	镀金的制图者圣甲虫
Metadata/Items/Scarabs/ScarabMaps4	有翼的制图者圣甲虫
Metadata/Items/Scarabs/ScarabMapsNew1	激增之制图者圣甲虫
Metadata/Items/Scarabs/ScarabMapsNew2	险地之制图者圣甲虫
Metadata/Items/Scarabs/ScarabMapsNew3	奇异之制图者圣甲虫
Metadata/Items/Scarabs/ScarabMapsNew4	腐化之制图者圣甲虫
Metadata/Items/Scarabs/ScarabMapsNew5	维度之制图者圣甲虫
Metadata/Items/Scarabs/ScarabMercenaries1	特拉特斯圣甲虫
Metadata/Items/Scarabs/ScarabMercenaries2	恶名之特拉特斯圣甲虫
Metadata/Items/Scarabs/ScarabMercenaries3	威名之特拉特斯圣甲虫
Metadata/Items/Scarabs/ScarabMercenaries4	意外联盟之特拉特斯圣甲虫
Metadata/Items/Scarabs/ScarabMetamorph1	锈蚀的致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabMetamorph2	闪耀的致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabMetamorph3	镀金的致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabMetamorph4	有翼的致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabMisc1	庞大世系之圣甲虫
Metadata/Items/Scarabs/ScarabMisc10	右旋之圣甲虫
Metadata/Items/Scarabs/ScarabMisc11	辉煌风暴之圣甲虫
Metadata/Items/Scarabs/ScarabMisc2	强敌之圣甲虫
Metadata/Items/Scarabs/ScarabMisc3	神性之圣甲虫
Metadata/Items/Scarabs/ScarabMisc4	追猎叛徒之圣甲虫
Metadata/Items/Scarabs/ScarabMisc5	稳定之圣甲虫
Metadata/Items/Scarabs/ScarabMisc6	统帅之圣甲虫
Metadata/Items/Scarabs/ScarabMisc7	进化之圣甲虫
Metadata/Items/Scarabs/ScarabMisc8	鬼灵之圣甲虫
Metadata/Items/Scarabs/ScarabMisc9	左旋之圣甲虫
Metadata/Items/Scarabs/ScarabPerandus1	锈蚀的先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabPerandus2	闪耀的先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabPerandus3	镀金的先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabPerandus4	有翼的先祖秘藏圣甲虫
Metadata/Items/Scarabs/ScarabRitual1	选择之仪式圣甲虫
Metadata/Items/Scarabs/ScarabRitual2	鬼灵之仪式圣甲虫
Metadata/Items/Scarabs/ScarabRitual3	丰沛之仪式圣甲虫
Metadata/Items/Scarabs/ScarabRitual4	尸骸之仪式圣甲虫
Metadata/Items/Scarabs/ScarabSettlers1	卡古兰圣甲虫
Metadata/Items/Scarabs/ScarabSettlers2	森严重宝之卡古兰圣甲虫
Metadata/Items/Scarabs/ScarabSettlers3	精炼之卡古兰圣甲虫
Metadata/Items/Scarabs/ScarabSettlers4	富足之卡古兰圣甲虫
Metadata/Items/Scarabs/ScarabShaperRares1	锈蚀的塑界者圣甲虫
Metadata/Items/Scarabs/ScarabShaperRares2	闪耀的塑界者圣甲虫
Metadata/Items/Scarabs/ScarabShaperRares3	镀金的塑界者圣甲虫
Metadata/Items/Scarabs/ScarabShaperRares4	有翼的塑界者圣甲虫
Metadata/Items/Scarabs/ScarabStrongbox1	锈蚀的强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongbox2	闪耀的强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongbox3	镀金的强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongbox4	有翼的强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongboxNew1	强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongboxNew2	暗格之强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongboxNew3	效能之强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongboxNew4	收容之强袭圣甲虫
Metadata/Items/Scarabs/ScarabStrongboxNew5	鉴赏之强袭圣甲虫
Metadata/Items/Scarabs/ScarabSulphite1	锈蚀的亚硫酸圣甲虫
Metadata/Items/Scarabs/ScarabSulphite2	闪耀的亚硫酸圣甲虫
Metadata/Items/Scarabs/ScarabSulphite3	镀金的亚硫酸盐圣甲虫
Metadata/Items/Scarabs/ScarabSulphite4	有翼的亚硫酸圣甲虫
Metadata/Items/Scarabs/ScarabSulphiteNew1	亚硫酸圣甲虫
Metadata/Items/Scarabs/ScarabSulphiteNew2	贪婪之亚硫酸圣甲虫
Metadata/Items/Scarabs/ScarabSulphiteNew3	烟尘之亚硫酸圣甲虫
Metadata/Items/Scarabs/ScarabTorment1	锈蚀的苦痛圣甲虫
Metadata/Items/Scarabs/ScarabTorment2	闪耀的苦痛圣甲虫
Metadata/Items/Scarabs/ScarabTorment3	镀金的苦痛圣甲虫
Metadata/Items/Scarabs/ScarabTorment4	有翼的苦痛圣甲虫
Metadata/Items/Scarabs/ScarabTormentNew1	苦痛圣甲虫
Metadata/Items/Scarabs/ScarabTormentNew2	怪奇之苦痛圣甲虫
Metadata/Items/Scarabs/ScarabTormentNew3	解脱之苦痛圣甲虫
Metadata/Items/Scarabs/ScarabTormentNew4	附身之苦痛圣甲虫
Metadata/Items/Scarabs/ScarabUber1	血族之犄角圣甲虫
Metadata/Items/Scarabs/ScarabUber2	死地之犄角圣甲虫
Metadata/Items/Scarabs/ScarabUber3	恩护之犄角圣甲虫
Metadata/Items/Scarabs/ScarabUber4	觉醒之犄角圣甲虫
Metadata/Items/Scarabs/ScarabUber5	传统之犄角圣甲虫
Metadata/Items/Scarabs/ScarabUber6	闪光之犄角圣甲虫
Metadata/Items/Scarabs/ScarabUber7	魔域之犄角圣甲虫
Metadata/Items/Scarabs/ScarabUltimatum1	致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabUltimatum2	贿赂之致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabUltimatum3	决斗之致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabUltimatum4	催化之致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabUltimatum5	战书之致命贪婪圣甲虫
Metadata/Items/Scarabs/ScarabUniques1	锈蚀的遗物厅圣甲虫
Metadata/Items/Scarabs/ScarabUniques2	闪耀的遗物厅圣甲虫
Metadata/Items/Scarabs/ScarabUniques3	镀金的遗物厅圣甲虫
Metadata/Items/Scarabs/ScarabUniques4	有翼的遗物厅圣甲虫
Metadata/Items/Scarabs/ScarabUniquesNew1	泰坦圣甲虫
Metadata/Items/Scarabs/ScarabUniquesNew2	宝藏之泰坦圣甲虫
Metadata/Items/Scarabs/ScarabUniquesNew3	传奇之泰坦圣甲虫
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
Metadata/Items/Tinctures/Tincture1	虹彩酊剂
Metadata/Items/Tinctures/Tincture10	孢花酊剂
Metadata/Items/Tinctures/Tincture2	玫棘酊剂
Metadata/Items/Tinctures/Tincture3	铁木酊剂
Metadata/Items/Tinctures/Tincture4	烬皮酊剂
Metadata/Items/Tinctures/Tincture5	冽木酊剂
Metadata/Items/Tinctures/Tincture6	雷岩酊剂
Metadata/Items/Tinctures/Tincture7	毒莓酊剂
Metadata/Items/Tinctures/Tincture8	血脂酊剂
Metadata/Items/Tinctures/Tincture9	橡枝酊剂
Metadata/Items/Tinctures/TinctureBleed	血脂酊剂
Metadata/Items/Tinctures/TinctureCriticalStrike	玫棘酊剂
Metadata/Items/Tinctures/TinctureCullingStrike	橡枝酊剂
Metadata/Items/Tinctures/TinctureFreeze	冽木酊剂
Metadata/Items/Tinctures/TinctureIgnite	烬皮酊剂
Metadata/Items/Tinctures/TincturePoison	毒莓酊剂
Metadata/Items/Tinctures/TinctureShock	雷岩酊剂
Metadata/Items/Tinctures/TinctureStun	铁木酊剂
Metadata/Items/TradeProxy/AgilityHeistContract	灵敏合同
Metadata/Items/TradeProxy/BlightedMap	菌潮地图
Metadata/Items/TradeProxy/BruteForceHeistContract	凶蛮之力合同
Metadata/Items/TradeProxy/ConstrictorOccupiedMap	裂界守卫：绞杀占领的地图
Metadata/Items/TradeProxy/CounterThaumaturgyHeistContract	逆向奇术合同
Metadata/Items/TradeProxy/CrusaderCitadelMap	巴兰要塞地图
Metadata/Items/TradeProxy/DeceptionHeistContract	欺诈合同
Metadata/Items/TradeProxy/DemolitionHeistContract	爆破合同
Metadata/Items/TradeProxy/EngineeringHeistContract	工程学合同
Metadata/Items/TradeProxy/EnslaverOccupiedMap	裂界守卫：奴役占领的地图
Metadata/Items/TradeProxy/EradicatorOccupiedMap	裂界守卫：寂灭占领的地图
Metadata/Items/TradeProxy/HeistBlueprint	蓝图
Metadata/Items/TradeProxy/HunterCitadelMap	阿尔赫兹敏要塞地图
Metadata/Items/TradeProxy/LockpickingHeistContract	解密术合同
Metadata/Items/TradeProxy/MapKey	地图
Metadata/Items/TradeProxy/PerceptionContract	洞察合同
Metadata/Items/TradeProxy/PurifierOccupiedMap	裂界守卫：净世占领的地图
Metadata/Items/TradeProxy/RedeemerCitadelMap	维利塔妮娅要塞地图
Metadata/Items/TradeProxy/TrapDisarmamentHeistContract	解除陷阱合同
Metadata/Items/TradeProxy/UberBlightedMap	菌潮灭绝地图
Metadata/Items/TradeProxy/WarlordCitadelMap	狄洛克斯要塞地图
Metadata/Items/Trinkets/Trinket1	赏金猎人饰品
Metadata/Items/Ultimatum/ItemisedTrial	贪婪战书
Metadata/Items/UniqueFragments/FragmentUniqueAmulet1_1	始源碎片
Metadata/Items/UniqueFragments/FragmentUniqueAmulet1_2	始源碎片
Metadata/Items/UniqueFragments/FragmentUniqueAmulet1_3	始源碎片
Metadata/Items/UniqueFragments/FragmentUniqueAmulet1_4	始源碎片
Metadata/Items/UniqueFragments/FragmentUniqueMap26_1	瓦尔之相
Metadata/Items/UniqueFragments/FragmentUniqueMap26_2	瓦尔之相
Metadata/Items/UniqueFragments/FragmentUniqueMap26_3	瓦尔之相
Metadata/Items/UniqueFragments/FragmentUniqueMap26_4	瓦尔之相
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
Metadata/Items/Weapons/OneHandWeapons/Claws/ClawGamble	随机爪类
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
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerGamble	随机匕首
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerM1	尖耙短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerM2	三叉短匕
Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerM3	战叉
Metadata/Items/Weapons/OneHandWeapons/Daggers/EtherealBlade1	虚空飞刃
Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerE1	火焰刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerE2	闪火刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerE3	炼狱刀
Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerGamble	随机符文匕首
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
Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeGamble	随机单手斧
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
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceGamble	随机单手锤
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
Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreGamble	随机短杖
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
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordGamble	随机单手剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordM1	钩爪剑
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordM2	捕捉者
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordM3	虎钩
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/StormBladeOneHand	能量之刃
Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/ThrustingOneHandSwordGamble	随机细剑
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
Metadata/Items/Weapons/OneHandWeapons/Wands/WandGamble	随机法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandK1	肉体法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandK2	爆破法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandK3	念动法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandM1	异教法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandM2	异徒法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandM3	亵渎法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandMinion1	召唤法杖
Metadata/Items/Weapons/OneHandWeapons/Wands/WandMinion2	召集法杖
Metadata/Items/Weapons/TwoHandWeapon/FishingRods/FishingRod1	鱼竿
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
Metadata/Items/Weapons/TwoHandWeapons/Bows/BowGamble	随机弓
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
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffGamble	随机长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffM1	新月长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffM2	月神长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffM3	月蚀长杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffE1	载荷之杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffE2	潜力之杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffE3	潜能之杖
Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffGamble	随机战杖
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
Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeGamble	随机双手斧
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
Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceGamble	随机双手锤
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
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordGamble	随机双手剑
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordM1	弯刃
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordM2	细刃
Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordM3	精致之刃
Metadata/items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordC	查兰之剑
Metadata/items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordDemigods1	金色之刃
Metallic Fossil	金属化石
Metamorph Brain	灾变中枢
Metamorph Eye	灾变视界
Metamorph Heart	灾变核心
Metamorph Liver	灾变转化
Metamorph Lung	灾变呼吸
Miasmeter	米亚斯表
Micro-Distillery Belt	低酿腰带
Midnight Blade	夜语长剑
Might is Right	正气
Military Staff	军用长杖
Mind Cage	灵能之笼
Minefield Support	地雷网（辅）
Mineral Pools Map	废弃矿山
Minion Damage Support	召唤生物伤害（辅）
Minion Life Support	召唤生物生命（辅）
Minion Speed Support	召唤生物速度（辅）
Minor Idol	小型雕像
Mirage Archer Support	幻影射手（辅）
Miraged Incubator	幻境孕育石
Mirror Arrow	魅影射击
Mirror Shard	卡兰德的魔镜碎片
Mirror of Kalandra	卡兰德的魔镜
Mirror of Teklatipitzi	特卡拉狄卜茨之镜
Mirrored Spiked Shield	钢镜刺盾
Mirrored Tablet	镜像桌台
Misery in Darkness	黑暗之苦
Mitts	露指手套
Molten Shell	熔岩护盾
Molten Strike	熔岩之击
Molten Xophgraft	熔火的索伏之嫁接
Momentum Support	动量（辅）
Monkey Paw Talisman	猴掌魔符
Monkey Twins Talisman	双猴魔符
Monochrome	黑白世界
Moon Orb	月影法珠
Moon Staff	月神长杖
Moon Temple Map	月影神殿
Moonlit Circlet	月辉之冠
Moonstone Ring	月光石戒指
More Duration Support	持续时间总增（辅）
More is Never Enough	永不知足
Morning Star	晨星
Mortal Grief	凡人的哀伤
Mortal Hope	凡人的希望
Mortal Ignorance	凡人的无知
Mortal Rage	凡人的愤怒
Mortal Set	凡人三觉
Mosaic Kite Shield	厚装鸢盾
Mountain Rune	崇山符文
Mud Geyser Map	阴晦泥滩
Multiple Projectiles Support	多重投射（辅）
Multiple Totems Support	多重图腾（辅）
Multiple Traps Support	多重陷阱（辅）
Multistrike Support	多重打击（辅）
Murder Boots	暗影者长靴
Murder Mitts	暗影者护手
Murderous Eye Jewel	凶残之凝珠宝
Museum Map	古博物馆
Muttering Essence of Anger	愤怒之呢喃精华
Muttering Essence of Contempt	轻视之呢喃精华
Muttering Essence of Fear	恐惧之呢喃精华
Muttering Essence of Greed	贪婪之呢喃精华
Muttering Essence of Hatred	憎恨之呢喃精华
Muttering Essence of Sorrow	哀惜之呢喃精华
Muttering Essence of Torment	折磨之呢喃精华
Muttering Essence of Woe	悲痛之呢喃精华
Mysterious Incubator	神秘孕育石
Mysterious Wombgift	神秘孕育赠礼
Mystery Box	神秘宝箱
Mystery Leaguestone	神秘赛季石
Nailed Fist	拳钉
Nameless Astrolabe	无名星盘
Nameless Ring	无名戒指
Nashta's War Journal	纳希塔战争日志
Naval Contract	海军契约
Naval Officer	海军军官
Necromancer Circlet	操灵者之冠
Necromancer Silks	操灵者背心
Necromancy Net	召唤师猎魔夹
Necropolis Map	魔影墓场
Necrotic Armour	幽魂之甲
Needle Horror	飞棘魔
Negotiate with the Client	跟客户谈判
Nemesis Leaguestone	复仇赛季石
New Blade Vortex	新飞刃风暴
New Shock Nova	新式闪电新星
NewPunishment	新惩戒
Nexus Gloves	枢纽手套
Nightblade Support	夜刃（辅）
Nightmare Bascinet	梦魇战盔
Nightmare Mace	梦魇之锤
Nightmare Map	梦魇地图
Nightweave Robe	夜纹之袍
Nightwind Slippers	夜风之鞋
Niko's Memory	尼克的回忆
No Traces	无迹可寻
Noble Axe	权贵巨斧
Noble Claw	贵族战爪
Noble Idol	权贵雕像
Noble Tricorne	贵族三角帽
Nook's Crown	诺克之冠
Noxious Catalyst	有害催化剂
Nubuck Boots	砂影短靴
Nubuck Gloves	砂影手套
Oak Buckler	橡木轻盾
Oak's Amulet	欧克的古灵之记
Oakbranch Tincture	橡枝酊剂
Obscured Delirium Orb	朦胧的雾魇宝珠
Obscured Incubator	朦胧孕育石
Obsidian Apex Sentinel	黑曜巅峰护卫
Obsidian Key	黑曜石钥匙
Obsidian Pandemonium Sentinel	黑曜魔域护卫
Obsidian Sharpening Stone	黑曜磨刀石
Obsidian Stalker Sentinel	黑曜追猎护卫
Occultist's Vestment	秘术长衣
Ochre Sceptre	赤色短杖
Octopus Talisman	章鱼魔符
Offering to the Goddess	女神祭品
Ogham Candelabra	欧甘烛台
Oil Extractor	圣油萃取器
Oiled Coat	防水外衣
Oiled Vest	防水背心
Omen Wand	灵兆法杖
Omen of Acceleration	加速预兆
Omen of Adrenaline	肾上腺素预兆
Omen of Amelioration	进步预兆
Omen of Bequeathal	遗赠预兆
Omen of Brilliance	才华预兆
Omen of Connections	连接预兆
Omen of Death's Door	笑傲死亡预兆
Omen of Death-dancing	死舞预兆
Omen of Fortune	命运预兆
Omen of Refreshment	恢复预兆
Omen of Resurgence	复苏预兆
Omen of Return	回返预兆
Omen of Revenge	复仇预兆
Omen of Trichromatism	三色预兆
Omen of the Jeweller	珠宝商预兆
Omen of the Soul Devourer	噬魂预兆
One Last Score	最后一票
Onslaught Leaguestone	猛攻赛季石
Onyx Amulet	黑曜护身符
Opal Ring	蛋白石戒指
Opal Sceptre	灵石短杖
Opal Wand	灵石法杖
Opalescent Oil	乳白圣油
Operative's Scouting Report	侦探侦察报告
Opulent Fossil	丰裕化石
Orb of Alchemy	点金石
Orb of Alteration	改造石
Orb of Annulment	剥离石
Orb of Augmentation	增幅石
Orb of Binding	高阶点金石
Orb of Chance	机会石
Orb of Conflict	冲突石
Orb of Dominance	统御宝珠
Orb of Elemental Dispersion	元素核心之球
Orb of Fusing	链结石
Orb of Horizons	平行石
Orb of Intention	意念石
Orb of Regret	后悔石
Orb of Remembrance	铭记石
Orb of Scouring	重铸石
Orb of Storms	风暴漩涡
Orb of Transmutation	蜕变石
Orb of Unmaking	粉碎石
Orb of Unravelling	解析石
Orbala's Fifth Adventure	欧巴拉的第五次冒险
Orchard Map	密林果园
Order: To me!	命令：来我身边！
Organic Ring	有机戒指
Originator Voidstone	起源虚空石
Ornate Incubator	豪华孕育石
Ornate Mace	华丽之锤
Ornate Quiver	华美箭袋
Ornate Ringmail	华丽环甲
Ornate Spiked Shield	华丽刺盾
Ornate Sword	名贵巨剑
Oscillating Sceptre	摇摆短杖
Otherworldly Incubator	异界行者孕育石
Otherworldly Scouting Report	异界侦察报告
Oubliette Reliquary Key	圣物厅钥匙：地牢
Outfoxed	以计取胜
Overcharge Support	过载（辅）
Overcharged Sinews	血肉过载
Overexertion Support	超能增助（辅）
Overgrown Ruin Map	长草遗迹
Overgrown Shrine Map	密草神殿
Overheat Support	过热（辅）
Overloaded Intensity Support	过载强度（辅）
Pacifism Support	和平主义（辅）
Pact of Beidat	贝达特契约
Pact of Ghorr	咕尔契约
Pact of K'Tash	科塔席契约
Pact of Lycia	莉西娅契约
Padded Jacket	长袖棉袄
Padded Vest	薄衬衣
Pagan Wand	异教法杖
Pain Artist	苦痛尊师
Painted Buckler	彩绘轻盾
Painted Tower Shield	彩绘塔盾
Palace Map	神域之殿
Paladin Boots	圣骑士长靴
Paladin Crown	圣骑士头冠
Paladin Gloves	圣骑士手套
Paladin's Hauberk	圣骑士链甲
Pale Court Set	苍白议会碎片集
Papyrus Relic	纸草遗物
Parasitic Passengers	寄生客
Park Map	寂夜林苑
Paua Amulet	海灵护身符
Paua Ring	海灵戒指
Peaceful Moments	安宁之时
Pearlescent Amulet	珠光项链
Pearls Before Swine	明珠暗投
Pecoraro	寒光刺剑
Pen Map	隐晦牢狱
Penance Brand	忏悔烙印
Penetrating Arrow Quiver	穿射箭袋
Peninsula Map	干潮林地
Penitent Mask	忏悔面具
Penumbra Ring	戒指：半影
Perandus Coin	普兰德斯金币
Perandus Leaguestone	普兰德斯赛季石
Perception Contract	洞察合同
Perfect Adherent of Zarokh	扎洛卡
Perfect Astral Lich	完美星界巫妖
Perfect Blasphemer	完美亵渎者
Perfect Blood Demon	完美血魔
Perfect Conjuror of Rot	完美腐化咒师
Perfect Dancing Sword	完美舞动之剑
Perfect Dark Marionette	完美黑暗木偶
Perfect Dark Reaper	完美黑暗死神
Perfect Druidic Alchemist	完美德鲁伊炼金师
Perfect Eldritch Eye	完美古灵之目
Perfect Escaped Prototype	完美逃逸的原型
Perfect Fiery Cannibal	完美炽焰食人族
Perfect Forest Tiger	完美森林猛虎
Perfect Forest Warrior	完美森林战士
Perfect Frozen Cannibal	完美冰封食人族
Perfect Guardian Turtle	完美守卫巨龟
Perfect Half-remembered Goliath	完美遗世巨像
Perfect Hulking Miscreation	完美笨重畸怪
Perfect Hydra	完美九头蛇
Perfect Judgemental Spirit	完美审判之魂
Perfect Meatsack	完美血肉皮囊
Perfect Naval Officer	完美海军军官
Perfect Needle Horror	完美飞棘魔
Perfect Pain Artist	完美苦痛尊师
Perfect Primal Demiurge	完美原始匠神
Perfect Primal Thunderbird	完美原始雷鸟
Perfect Restless Knight	完美无宁骑士
Perfect Riftcaster	完美裂隙术士
Perfect Runic Skeleton	完美符文魔侍
Perfect Sanguimancer Demon	完美血咒恶魔
Perfect Sawblade Horror	完美锯刃魔
Perfect Serpent Warrior	完美蠕蛇战士
Perfect Shadow Berserker	完美暗影狂徒
Perfect Shadow Construct	完美暗影构造体
Perfect Slashing Horror	完美乱刃魔
Perfect Spider Matriarch	完美蛛巢主母
Perfect Spirit of Fortune	完美运势之魂
Perfect Warlord	完美督军
Perfection	至臻完美
Perforate	凿击
Pernach	锋刃重锤
Pestilent Strike	致疫打击
Petrified Blood	赤血凝结
Petrified Club	坚石木棒
Phantasmagoria Map	魔灵幻狱
Phantom Boots	幻影长靴
Phantom Mace	幻象之锤
Phantom Mitts	幻影护手
Phase Run	暗影迷踪
Physical to Lightning Support	物理转闪电（辅）
Pier Map	怒浪之港
Pierce Support	穿透（辅）
Pig-Faced Bascinet	猪面头盔
Pile of Inexplicable Junk	莫名其妙的垃圾堆
Piledriver	扫荡者
Pine Buckler	松木轻盾
Pinnacle Tower Shield	坚毅塔盾
Pinpoint Support	会心一击（辅）
Pit Map	巨坑
Pit of the Chimera Map	奇美拉领域
Pitbull Talisman	斗牛犬魔符
Plague Bearer	灾难使徒
Plague Mask	疫灾之面
Plagued Arachnid Talisman	瘟疫异蛛魔符
Plank Kite Shield	朽木鸢盾
Plate Vest	铁制背心
Plateau Map	海风高原
Plated Gauntlets	坚铁护手
Plated Greaves	坚铁胫甲
Plated Maul	华丽重锤
Platinum Glennach Cairns Watchstone	铂金格伦纳赫石冢守望石
Platinum Haewark Hamlet Watchstone	铂金海沃克村守望石
Platinum Kris	白金波刃
Platinum Lex Ejoris Watchstone	铂金恩约利斯之律守望石
Platinum Lex Proxima Watchstone	铂金未来之律守望石
Platinum Lira Arthain Watchstone	铂金利拉亚森守望石
Platinum New Vastir Watchstone	铂金新瓦斯蒂尔守望石
Platinum Sceptre	白金短杖
Platinum Tirn's End Watchstone	铂金提恩止境守望石
Platinum Valdo's Rest Watchstone	铂金瓦尔多之息守望石
Playtest Attack	无穷之击
Playtest Slam	无穷猛击
Playtest Spell	无穷法术
Plaza Map	广场
Pneumatic Dagger	气动匕首
Poacher's Mark	盗猎者印记
Poignard	夺命刺
Point Blank Support	零点射击（辅）
Poisonberry Tincture	毒莓酊剂
Poisoned Faith	毒浸信仰
Poisoned Lockpick	下毒的解密工具
Poisonous Concoction	毒爆灵药
Polar Buckler	极地轻盾
Polaric Invitation	极星的邀请
Poleaxe	巨战斧
Polished Abyss Scarab	闪耀的深渊圣甲虫
Polished Ambush Scarab	闪耀的强袭圣甲虫
Polished Bestiary Scarab	闪耀的猎魔圣甲虫
Polished Blight Scarab	闪耀的菌潮圣甲虫
Polished Breach Scarab	闪耀的裂隙圣甲虫
Polished Cartography Scarab	闪耀的的制图者圣甲虫
Polished Divination Scarab	闪耀的神恩圣甲虫
Polished Elder Scarab	闪耀的裂界者圣甲虫
Polished Expedition Scarab	闪耀的先祖秘藏圣甲虫
Polished Harbinger Scarab	闪耀的先驱圣甲虫
Polished Legion Scarab	闪耀的军团圣甲虫
Polished Reliquary Scarab	闪耀的遗物厅圣甲虫
Polished Sensing Charm	抛光感知魔符
Polished Shaper Scarab	闪耀的塑界者圣甲虫
Polished Spiked Shield	光辉刺盾
Polished Sulphite Scarab	闪耀的亚硫酸圣甲虫
Polished Torment Scarab	闪耀的苦痛圣甲虫
Polished Ultimatum Scarab	闪耀的致命贪婪圣甲虫
Port Map	中转码头
Portal	时空之门
Portal Scroll	传送卷轴
Portal Shredder	时空之门破坏者
Potent Alchemical Resonator	强能炼金共振器
Potent Chaotic Resonator	强能混乱共振器
Potentiality Rod	潜力之杖
Power Charge On Critical Support	暴击获得暴击球（辅）
Power Core	力量核心
Power Rune	威能符文
Power Siphon	力量抽取
Powerful Alchemical Resonator	巨能炼金共振器
Powerful Chaotic Resonator	巨能混乱共振器
Praetor Crown	领主战冠
Precinct Map	苦行之域
Precise Arrowhead	精准箭头
Precision	精准
Precursor Gauntlets	先驱护手
Precursor Greaves	先驱胫甲
Predator Support	掠食（辅）
Prehistoric Claw	史前战爪
Prejudice	成见
Preserving Gauntlets	历战手甲
Preserving Stillness	静谧守恒
Pressurised Dagger	冲压匕首
Preventative Contract	预防契约
Pride	尊严
Pride Before the Fall	骄者必败
Pride of the First Ones	先祖的代价
Primal Arrow Quiver	原矢箭袋
Primal Crystallised Lifeforce	原始蓝晶命能
Primal Delirium Orb	原始的雾魇宝珠
Primal Demiurge	原始匠神
Primal Incubator	原始孕育石
Primal Skull Talisman	皇骨魔符
Primal Thunderbird	原始雷鸟
Primal Wisps	原始鬼灵
Prime Alchemical Resonator	威能炼金共振器
Prime Chaotic Resonator	威能混乱共振器
Prime Cleaver	首要砍刀
Prime Regrading Lens	主要矫正透镜
Prime Sextant	原始六分仪
Primeval Apex Sentinel	原始巅峰护卫
Primeval Pandemonium Sentinel	原始魔域护卫
Primeval Rapier	古典刺剑
Primeval Remnant	原始遗迹
Primeval Stalker Sentinel	原始追猎护卫
Primitive Alchemical Resonator	原始炼金共振器
Primitive Chaotic Resonator	原始混乱共振器
Primitive Staff	粗制长杖
Primordial Blocks Map	远古街区
Primordial Fragment	始源碎片
Primordial Pool Map	起源之池
Primordial Remnant	起源遗迹
Primordial Staff	史典长杖
Prismatic Burst Support	棱光魔爆（辅）
Prismatic Catalyst	棱光催化剂
Prismatic Fossil	五彩化石
Prismatic Jewel	三相珠宝
Prismatic Oil	虹彩圣油
Prismatic Ring	三相戒指
Prismatic Tincture	虹彩酊剂
Pristine Fossil	原始化石
Processional Relic	圣歌遗物
Profane Wand	亵渎法杖
Promenade Map	月色回廊
Prometheus' Armoury	普罗米修斯之备
Prong Dagger	尖耙短匕
Prophecy	预言
Prophecy Leaguestone	预言赛季石
Prophecy Wand	箴言法杖
Prophet Crown	箴言战冠
Prospecting Astrolabe	勘探星盘
Prosperity	兴盛
Protective Link	防御羁绊
Provisioning Wombgift	供养孕育赠礼
Psychotic Axe	癫狂斧
Pulverise Support	粉碎（辅）
Puncture	放血
Punishment	惩戒
Purifier-Occupied Map	裂界守卫：净世占领的地图
Purifying Flame	净化烈焰
Purity of Elements	元素净化
Purity of Fire	火焰净化
Purity of Ice	冰霜净化
Purity of Lightning	闪电净化
Pyre Support	燃焰（辅）
Pyroclast Mine	火屑地雷
Quarterstaff	细柄长杖
Quartz Flask	石英药剂
Quartz Sceptre	石英短杖
Quartz Wand	石英法杖
Quicksilver Flask	水银药剂
Quickstep	疾步
Quilted Jacket	菱纹外衣
Racecourse Map	巨型竞技场
Rage Support	怒火（辅）
Rage Vortex	怒火漩涡
Rain Tempter	诱惑之雨
Rain of Arrows	箭雨
Rain of Chaos	混沌之雨
Raise Spectre	召唤灵体
Raise Zombie	魔卫复苏
Rallying Cry	激励战吼
Rampage Leaguestone	暴走赛季石
Ramparts Map	奇迹之墙
Random Amulet	随机项链
Random Armour Body	随机护甲胸甲
Random Armour Boots	随机护甲靴子
Random Armour Gloves	随机护甲手套
Random Armour Helmet	随机护甲头盔
Random Armour Shield	随机护甲盾牌
Random Armour and Energy Shield Body	随机护甲和能量护盾胸甲
Random Armour and Energy Shield Boots	随机护甲和能量护盾靴子
Random Armour and Energy Shield Gloves	随机护甲和能量护盾手套
Random Armour and Energy Shield Helmet	随机护甲和能量护盾头盔
Random Armour and Energy Shield Shield	随机护甲和能量护盾盾牌
Random Armour and Evasion Body	随机护甲和闪避胸甲
Random Armour and Evasion Boots	随机护甲和闪避靴子
Random Armour and Evasion Gloves	随机护甲和闪避手套
Random Armour and Evasion Helmet	随机护甲和闪避头盔
Random Armour and Evasion Shield	随机护甲和闪避盾牌
Random Belt	随机腰带
Random Bow	随机弓
Random Burial Idol	随机埋葬雕像
Random Claw	随机爪类
Random Conqueror Idol	随机征服者雕像
Random Dagger	随机匕首
Random Energy Shield Body	随机能量护盾胸甲
Random Energy Shield Boots	随机能量护盾靴子
Random Energy Shield Gloves	随机能量护盾手套
Random Energy Shield Helmet	随机能量护盾头盔
Random Energy Shield Shield	随机能量护盾盾牌
Random Evasion Body	随机闪避胸甲
Random Evasion Boots	随机闪避靴子
Random Evasion Gloves	随机闪避手套
Random Evasion Helmet	随机闪避头盔
Random Evasion Shield	随机闪避盾牌
Random Evasion and Energy Shield Body	随机闪避和能量护盾胸甲
Random Evasion and Energy Shield Boots	随机闪避和能量护盾靴子
Random Evasion and Energy Shield Gloves	随机闪避和能量护盾手套
Random Evasion and Energy Shield Helmet	随机闪避和能量护盾头盔
Random Evasion and Energy Shield Shield	随机闪避和能量护盾盾牌
Random Kamasan Idol	随机卡马萨雕像
Random Minor Idol	随机小型雕像
Random Noble Idol	随机权贵雕像
Random One Hand Axe	随机单手斧
Random One Hand Mace	随机单手锤
Random One Hand Sword	随机单手剑
Random Quiver	随机箭袋
Random Rapier	随机细剑
Random Ring	随机戒指
Random Rune Dagger	随机符文匕首
Random Sceptre	随机短杖
Random Staff	随机长杖
Random Totemic Idol	随机图腾雕像
Random Two Hand Axe	随机双手斧
Random Two Hand Mace	随机双手锤
Random Two Hand Sword	随机双手剑
Random Wand	随机法杖
Random Warstaff	随机战杖
Ranger Bow	游侠弓
Ratcheting Ring	渐变戒指
Rats	鼠辈
Raven Mask	祸鸦之面
Rawhide Boots	生皮短靴
Rawhide Gloves	生皮手套
Rawhide Tower Shield	生皮塔盾
Reality Fragment	现实碎片
Reap	绝命之镰
Reave	冲击波
Reaver Axe	残暴之斧
Reaver Helmet	掠夺者之盔
Reaver Sword	残暴巨剑
Rebirth	重生
Rebirth and Renewal	重生与新生
Rebuking Blade	责难刀
Reciprocation Staff	交换长杖
Reckless Ambition	莽撞的野心
Recurve Bow	反曲弓
Red Packet	劳动勋章
Redeemer's Exalted Orb	救赎者的崇高石
Redwood Spiked Shield	红木刺盾
Reef Map	危机海礁
Reflecting Mist	倒映薄雾
Reflection of the Heart	心之倒影
Reflective Oil	反光圣油
Reflex Bow	反射弓
Refracting Fog	折射之雾
Regal Implant	富豪植入体
Regal Orb	富豪石
Regal Shard	富豪石碎片
Regicide Disguise Kit	弑君易容工具
Regicide Mask	弑君之面
Reinforced Greaves	强化胫甲
Reinforced Iron Net	精炼的锻铁猎魔夹
Reinforced Kite Shield	强化鸢盾
Reinforced Rope Net	精炼的粗绳猎魔夹
Reinforced Steel Net	精炼的炼钢猎魔夹
Reinforced Tower Shield	强化塔盾
Rejuvenation Totem	回春图腾
Relic Chambers Map	古藏密室
Remembrance	铭记
Remnant of Corruption	遗忘的腐化器皿
Rending Steel	裂肉铁刃
Replicating Eshgraft	复制的艾许之嫁接
Rescue Hana	拯救哈娜
Residence Map	神主居所
Restless Knight	无宁骑士
Retch Talisman	反刍鸟魔符
Return to Dust	归于尘土
Returning Projectiles Support	投射物归返（辅）
Reverent Fragment	虔敬碎片
Reverent Reliquary Key	圣物厅钥匙：虔敬
Rhex Talisman	凶鸟魔符
Rhoa Talisman	恐喙鸟魔符
Ribbon Spool	缎带之轴
Riftcaster	裂隙术士
Righteous Fire	正义之火
Righteous Lightning	正义怒雷
Ring	戒指
Ringmail Boots	环甲筒靴
Ringmail Coat	环甲外套
Ringmail Gloves	环甲手套
Riptide	激流
Ritual Scarab of Abundance	丰沛之仪式圣甲虫
Ritual Scarab of Corpses	尸骸之仪式圣甲虫
Ritual Scarab of Selectiveness	选择之仪式圣甲虫
Ritual Scarab of Wisps	鬼灵之仪式圣甲虫
Ritual Sceptre	祭仪短杖
Ritual Splinter	驱灵裂片
Ritual Vessel	驱灵法器
River Rune	河川符文
Riveted Boots	仪式短靴
Riveted Gloves	仪式手套
Rock Breaker	破岩锤
Rod of Detonation	爆裂之杖
Rogue's Marker	赏金猎人印记
Rolling Magma	熔岩奔涌
Rosethorn Tincture	玫棘酊剂
Roseus Glyph	雕纹:长春花
Rot Head Talisman	腐首魔符
Rotfeather Talisman	死羽魔符
Rotmother's Ducat	腐母纪念币
Rotted Round Shield	朽木圆盾
Rough Sharpening Stone	粗糙磨刀石
Royal Axe	皇家之斧
Royal Bow	皇家猎弓
Royal Burgonet	皇室坚盔
Royal Plate	皇家战铠
Royal Sceptre	皇家短杖
Royal Skean	皇家短匕
Royal Staff	皇家长杖
Ruby Amulet	血色护身符
Ruby Flask	红玉药剂
Ruby Ring	红玉戒指
Rugged Quiver	冰晶箭袋
Runed Bracers	符文护腕
Runegraft of Bellows	咆哮之符文嵌板
Runegraft of Blasphemy	渎神之符文嵌板
Runegraft of Connection	联结之符文嵌板
Runegraft of Consecration	奉献之符文嵌板
Runegraft of Fury	狂怒之符文嵌板
Runegraft of Gemcraft	宝石工艺之符文嵌板
Runegraft of Loyalty	忠诚之符文嵌板
Runegraft of Quaffing	畅饮之符文嵌板
Runegraft of Rallying	奋锐之符文嵌板
Runegraft of Refraction	折射之符文嵌板
Runegraft of Restitching	缝合之符文嵌板
Runegraft of Resurgence	复苏之符文嵌板
Runegraft of Rotblood	腐血之符文嵌板
Runegraft of Stability	稳定之符文嵌板
Runegraft of Suffering	苦难之符文嵌板
Runegraft of Time	时光之符文嵌板
Runegraft of Treachery	背叛之符文嵌板
Runegraft of the Agile	灵巧之符文嵌板
Runegraft of the Angler	渔夫之符文嵌板
Runegraft of the Bound	束缚之符文嵌板
Runegraft of the Combatant	战士之符文嵌板
Runegraft of the Fortress	堡垒之符文嵌板
Runegraft of the Gauche	叉刃之符文嵌板
Runegraft of the Imbued	灌注之符文嵌板
Runegraft of the Jeweller	珠宝匠之符文嵌板
Runegraft of the Novamark	新星印记之符文嵌板
Runegraft of the River	河川之符文嵌板
Runegraft of the Sinistral	左旋之符文嵌板
Runegraft of the Soulwick	魂芯之符文嵌板
Runegraft of the Spellbound	着魔之符文嵌板
Runegraft of the Warp	曲空之符文嵌板
Runegraft of the Witchmark	女巫印记之符文嵌板
Runic Astrolabe	符文星盘
Runic Crest	符文之冠
Runic Crown	符文王冠
Runic Gages	符文笼手
Runic Gauntlets	符文手甲
Runic Gloves	符文手套
Runic Greaves	符文胫甲
Runic Hatchet	密文之斧
Runic Helm	符文头盔
Runic Luck	符文幸运
Runic Sabatons	符文战靴
Runic Skeleton	符文魔侍
Runic Sollerets	符文护腿
Rupture Support	残破（辅）
Rusted Abyss Scarab	锈蚀的深渊圣甲虫
Rusted Ambush Scarab	锈蚀的强袭圣甲虫
Rusted Bestiary Scarab	锈蚀的猎魔圣甲虫
Rusted Blight Scarab	锈蚀的菌潮圣甲虫
Rusted Breach Scarab	锈蚀的裂隙圣甲虫
Rusted Cartography Scarab	锈蚀的制图者圣甲虫
Rusted Coif	锈铁链盔
Rusted Divination Scarab	锈蚀的神恩圣甲虫
Rusted Elder Scarab	锈蚀的裂界者圣甲虫
Rusted Expedition Scarab	锈蚀的先祖秘藏圣甲虫
Rusted Harbinger Scarab	锈蚀的先驱圣甲虫
Rusted Hatchet	锈斧
Rusted Legion Scarab	锈蚀的军团圣甲虫
Rusted Reliquary Scarab	锈蚀的遗物厅圣甲虫
Rusted Shaper Scarab	锈蚀的塑界者圣甲虫
Rusted Spike	锈刺剑
Rusted Stalker Sentinel	锈迹追猎护卫
Rusted Sulphite Scarab	锈蚀的亚硫酸圣甲虫
Rusted Sword	锈剑
Rusted Torment Scarab	锈蚀的苦痛圣甲虫
Rusted Ultimatum Scarab	锈蚀的致命贪婪圣甲虫
Rustic Sash	素布腰带
Ruthless Support	无情（辅）
Sabre	旧军刀
Sacred Blossom	神圣之花
Sacred Chainmail	神圣锁甲
Sacred Crystallised Lifeforce	神圣白晶命能
Sacred Hybrid Flask	圣语复合药剂
Sacred Incubator	神圣孕育石
Sacred Life Flask	圣语生命药剂
Sacred Mana Flask	圣语魔力药剂
Sacred Orb	崇神石
Sacred Wisps Support	圣洁鬼灵（辅）
Sacrifice Set	献祭之礼
Sacrifice Support	牺牲（辅）
Sacrifice at Dawn	黎明的奉献
Sacrifice at Dusk	黄昏的奉献
Sacrifice at Midnight	午夜的奉献
Sacrifice at Noon	正午的奉献
Sacrificial Garb	祭礼束衣
Sadism Support	凌虐（辅）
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
Sambodhi's Vow	萨博辛的誓言
Sambodhi's Wisdom	萨博辛之智
Samite Gloves	绣布手套
Samite Slippers	绣布便鞋
Samnite Helmet	萨姆尼盔
Sanctified Fossil	圣洁化石
Sanctified Life Flask	圣化生命药剂
Sanctified Mana Flask	圣化魔力药剂
Sanctified Relic	圣洁遗物
Sanctuary Map	没落圣所
Sanctum Archives Research	禁域档案室研究
Sanctum Cathedral Research	禁域教堂研究
Sanctum Necropolis Research	禁域墓场研究
Sanctum Vaults Research	禁域宝库研究
Sand Spitter Talisman	喷砂爪蟹魔符
Sand of Eternity	永恒之沙
Sandy Seabed Chart	金沙海床海图
Sanguimancer Demon	血咒恶魔
Sanguine Raiment	血痕之衣
Sapphire Flask	蓝玉药剂
Sapphire Ring	蓝玉戒指
Saqawine Lure	苍空之诱
Saqawine Talisman	苍空魔符
Satin Gloves	缎布手套
Satin Slippers	缎布便鞋
Savage Crab Talisman	野蛮巨蟹魔符
Savant's Robe	智者之袍
Sawblade Horror	锯刃魔
Scale Doublet	合身鳞甲
Scale Vest	细鳞背心
Scarab of Adversaries	强敌之圣甲虫
Scarab of Divinity	神性之圣甲虫
Scarab of Evolution	进化之圣甲虫
Scarab of Hunted Traitors	追猎叛徒之圣甲虫
Scarab of Monstrous Lineage	庞大世系之圣甲虫
Scarab of Radiant Storms	辉煌风暴之圣甲虫
Scarab of Stability	稳定之圣甲虫
Scarab of Wisps	鬼灵之圣甲虫
Scarab of the Commander	统帅之圣甲虫
Scarab of the Dextral	右旋之圣甲虫
Scarab of the Sinistral	左旋之圣甲虫
Scare Mask	幽惧之面
Scarlet Raiment	炽红之衣
Scarlet Round Shield	炽红圆盾
Scholar Boots	学者长靴
Scholar of the Seas	海洋学者
Scholar's Robe	学者之袍
Scorched Fossil	炽炎化石
Scorching Ray	灼热光线
Scornful Herald Support	蔑视使者（辅）
Scorpion Talisman	毒蝎魔符
Scourge Arrow	天灾之箭
Scrabbler Talisman	爬虫魔符
Scrap Metal	废金属
Screaming Essence of Anger	愤怒之咆哮精华
Screaming Essence of Anguish	煎熬之咆哮精华
Screaming Essence of Contempt	轻视之咆哮精华
Screaming Essence of Doubt	疑惑之咆哮精华
Screaming Essence of Dread	忌惮之咆哮精华
Screaming Essence of Envy	忌妒之咆哮精华
Screaming Essence of Fear	恐惧之咆哮精华
Screaming Essence of Greed	贪婪之咆哮精华
Screaming Essence of Hatred	憎恨之咆哮精华
Screaming Essence of Loathing	厌恶之咆哮精华
Screaming Essence of Misery	凄惨之咆哮精华
Screaming Essence of Rage	肆虐之咆哮精华
Screaming Essence of Scorn	傲视之咆哮精华
Screaming Essence of Sorrow	哀惜之咆哮精华
Screaming Essence of Spite	刻毒之咆哮精华
Screaming Essence of Suffering	苦难之咆哮精华
Screaming Essence of Torment	折磨之咆哮精华
Screaming Essence of Woe	悲痛之咆哮精华
Screaming Essence of Wrath	雷霆之咆哮精华
Screaming Essence of Zeal	热情之咆哮精华
Screaming Invitation	咆哮的邀请
Scriptorium Map	破旧书库
Scroll Fragment	卷轴碎片
Scroll of Wisdom	知识卷轴
Scrying Orb	占卜球
Seaglass Amulet	海晶护符
Seal of Lunaris	月影之印
Seal of Solaris	日耀之印
Searching Eye Jewel	锐利之凝珠宝
Searing Bond	灼热连接
Second Wind Support	助力之风（辅）
Secondary Regrading Lens	次要矫正透镜
Secutor Helm	精兵之盔
Seismic Cry	震地战吼
Seismic Trap	震波陷阱
Seize the Flesh	攫取血肉
Sekhem	威能短杖
Sekhema Feather	领袖之羽
Sentinel Controller	近卫控制器
Sentinel Jacket	哨兵之衣
Sepia Oil	墨色圣油
Sepulchre Map	阴暗墓冢
Serpent Extract	巨蛇萃取物
Serpent Warrior	蠕蛇战士
Serpentine Staff	蛇纹长杖
Serpentscale Boots	蛇鳞长靴
Serpentscale Gauntlets	蛇鳞手套
Serrated Arrow Quiver	锯齿箭袋
Serrated Foil	锯齿细剑
Serrated Fossil	狼牙化石
Seven Years Bad Luck	七年厄运
Severed Limb	凋零之肢
Sewer Keys	下水道钥匙
Shabby Jerkin	破旧外套
Shackled Boots	缚足长靴
Shadow Axe	幽影巨斧
Shadow Berserker	暗影狂徒
Shadow Blades	幻影之刃
Shadow Construct	暗影构造体
Shadow Fangs	暗影之牙
Shadow Sceptre	影语短杖
Shadowed Ring	戒指：暗影
Shagreen Boots	粗革短靴
Shagreen Gloves	粗革手套
Shagreen Tower Shield	粗革塔盾
Shaper Guardian Map	塑界守卫地图
Shaper's Exalted Orb	塑界者的崇高石
Shard of Fate	命运之晶
Sharkskin Boots	鲨皮短靴
Sharkskin Gloves	鲨皮手套
Sharkskin Tunic	鲨皮之衣
Sharktooth Arrow Quiver	鲨齿箭袋
Sharktooth Claw	鲨颚爪
Shattering Steel	破碎铁刃
Shield Charge	重盾冲锋
Shield Crab Talisman	附壳巨蟹魔符
Shield Crush	盾牌碾压
Shield of Light	光明之盾
Shining Ward	闪耀结界
Shiny Reliquary Key	圣物厅钥匙：闪亮
Shipyard Map	炽炎船坞
Shock Nova	闪电新星
Shockwave Support	震波（辅）
Shockwave Totem	震波图腾
Shore Map	暮光海滩
Short Bow	短弓
Shrapnel Ballista	散射弩炮
Shrieking Essence of Anger	愤怒之尖啸精华
Shrieking Essence of Anguish	煎熬之尖啸精华
Shrieking Essence of Contempt	轻视之尖啸精华
Shrieking Essence of Doubt	疑惑之尖啸精华
Shrieking Essence of Dread	忌惮之尖啸精华
Shrieking Essence of Envy	忌妒之尖啸精华
Shrieking Essence of Fear	恐惧之尖啸精华
Shrieking Essence of Greed	贪婪之尖啸精华
Shrieking Essence of Hatred	憎恨之尖啸精华
Shrieking Essence of Loathing	厌恶之尖啸精华
Shrieking Essence of Misery	凄惨之尖啸精华
Shrieking Essence of Rage	肆虐之尖啸精华
Shrieking Essence of Scorn	傲视之尖啸精华
Shrieking Essence of Sorrow	哀惜之尖啸精华
Shrieking Essence of Spite	刻毒之尖啸精华
Shrieking Essence of Suffering	苦难之尖啸精华
Shrieking Essence of Torment	折磨之尖啸精华
Shrieking Essence of Woe	悲痛之尖啸精华
Shrieking Essence of Wrath	雷霆之尖啸精华
Shrieking Essence of Zeal	热情之尖啸精华
Shrine Map	奇术秘殿
Shuddering Fossil	震颤化石
Siege Axe	破城斧
Siege Ballista	攻城炮台
Siege Helmet	破城之盔
Siege Map	围城
Sigil of Power	威能法印
Sign of Purity	纯净之印
Silence and Frost	死寂严冬
Silk Gloves	丝绸手套
Silk Robe	丝质之袍
Silk Slippers	丝绸便鞋
Silken Garb	丝绸之衣
Silken Hood	绸缎之兜
Silken Vest	绸缎背心
Silken Wrap	丝绒背心
Silkweave Sole	丝网鞋底
Silo Map	圆形秘窖
Silver Brooch	银色胸针
Silver Coin	银币
Silver Flask	真银药剂
Silver Key	白银钥匙
Silver Locket	银色吊坠
Silver Oil	白银圣油
Simple Iron Net	普通的锻铁猎魔夹
Simple Lockpick	朴素胸针
Simple Robe	简易之袍
Simple Rope Net	普通的粗绳猎魔夹
Simple Sextant	简易六分仪
Simple Steel Net	普通的炼钢猎魔夹
Simplex Amulet	朴实项链
Simulacrum	梦魇拟像
Simulacrum Splinter	梦魇拟像裂片
Singular Delirium Orb	单独的雾魇宝珠
Singular Incubator	单一的的孕育石
Singular Scouting Report	单独侦察报告
Sinistral Catalyst	左旋催化剂
Sinner Tricorne	罪者之帽
Siphoning Trap	虹吸陷阱
Skean	双刃匕
Skeleton Keyring	万能钥匙环
Skinning Knife	剥皮刀
Skittering Delirium Orb	飞掠的雾魇宝珠
Skittering Incubator	迷踪孕育石
Slashing Horror	乱刃魔
Slaughter Knife	猎者之刃
Slaver's Records	奴隶记录
Sledgehammer	冷铁重锤
Sleek Coat	滑布外套
Slink Boots	迷踪短靴
Slink Gloves	迷踪手套
Slower Projectiles Support	投射物减速（辅）
Small Cluster Jewel	小型星团珠宝
Small Hybrid Flask	小型复合药剂
Small Life Flask	小型生命药剂
Small Mana Flask	小型魔力药剂
Smallsword	小剑
Smite	惩击
Smoke Mine	烟雾地雷
Snipe	狙击
Sniper Bow	狙击弓
Sniper's Mark	狙击印记
Society's Remorse	社团之悔
Solar Maul	日光锤
Solarine Bow	日裔弓
Solaris Circlet	日耀之冠
Soldier Boots	战士之靴
Soldier Gloves	战士手套
Soldier Helmet	士兵之盔
Soldier's Brigandine	战士锁甲
Solerai's Spear	索瑞之矛
Somatic Shell	念动壁垒
Somatic Wand	肉体法杖
Something Dark	黑暗之物
Sorcerer Boots	术士长靴
Sorcerer Gloves	术士手套
Sorrow Mask	悲伤面具
Soul Link	灵魂羁绊
Soul Quenched	灵魂淬火
Soulrend	裂魂术
Sovereign Spiked Shield	王权刺盾
Spark	电球
Sparkling Claw	眩目爪刃
Spectral Axe	幽魂之斧
Spectral Helix	灵幻旋斩
Spectral Infuser	幽魂灌注器
Spectral Shield Throw	灵盾投掷
Spectral Spinning Weapon	灵体武器
Spectral Sword	幽魂巨剑
Spectral Throw	灵体投掷
Specularity Scroll	光棱卷轴
Spell Cascade Support	多重范围施法（辅）
Spell Echo Support	施法回响（辅）
Spell Totem Support	法术图腾（辅）
Spellblade Support	碎影魔刃（辅）
Spellslinger	法术节魔
Spider Crab Talisman	蜘蛛蟹魔符
Spider Forest Map	巨蛛之林
Spider Lair Map	巨蛛巢穴
Spider Matriarch	蛛巢主母
Spidersilk Robe	蛛丝之袍
Spike-Point Arrow Quiver	刺锋箭袋
Spiked Bundle	尖木刺盾
Spiked Club	钝钉木棒
Spiked Gloves	扣钉手套
Spiked Limb	尖刺之肢
Spiked Round Shield	尖刺圆盾
Spiking Uulgraft	刺击的乌尔尼多之嫁接
Spine Bow	脊弓
Spinefuse Talisman	潜能魔符
Spiny Maul	凶刺巨锤
Spiny Round Shield	棘刺圆盾
Spiraled Foil	螺纹细剑
Spiraled Wand	螺纹法杖
Spirit Offering	灵魂奉献
Spirit of Fortune	运势之魂
Splendid Round Shield	光辉圆盾
Splintered Tower Shield	朽木塔盾
Split Arrow	分裂箭矢
Split Projectiles Support	投射物分裂（辅）
Splitnewt Talisman	断螈魔符
Splitting Steel	分裂钢刃
Sporebloom Tincture	孢花酊剂
Squalling Tulgraft	狂啸的托沃之嫁接
Squandered Prosperity	挥霍无度
Squid Talisman	乌贼魔符
Stabilising Sceptre	平稳短杖
Stacked Deck	未知命运卡
Staff of the First Sin Eater	罪恶吞噬者之杖
Stag Sceptre	灵鹿短杖
Stagnation Map	停滞区
Standard Lockpick	标准解密工具
Standard Sharpening Stone	标准磨刀石
Static Strike	充能打击
Static Tether	静电锁链
Stealth Boots	匿踪短靴
Stealth Gloves	匿踪手套
Steel Bracers	钢制护腕
Steel Circlet	冷钢之冠
Steel Drill	钢钻头
Steel Gauntlets	冷钢护手
Steel Greaves	冷钢胫甲
Steel Kite Shield	冷钢鸢盾
Steel Ring	合金戒指
Steelhead	沉钢重锤
Steelscale Boots	钢影长靴
Steelscale Gauntlets	钢影护手
Steelskin	钢铁之肤
Steelwood Bow	钢木之弓
Stibnite Flask	迷雾药剂
Stiletto	锐利刺匕
Stoking Xophgraft	司炉的索伏之嫁接
Stone Axe	石斧
Stone Hammer	石锤
Stone of Passage	通路灵石
Storm Blade	风暴之刃
Storm Brand	风暴烙印
Storm Burst	裂风雷球
Storm Call	风暴呼唤
Storm Rain	暴雨箭
Stormbind	缚雷之纹
Stormblast Mine	雷暴地雷
Storming Eshgraft	风暴的艾许之嫁接
Stormrider Boots	御风之靴
Strand Map	致命岩滩
Strange Limb	畸生之肢
Strapped Boots	扣环短靴
Strapped Leather	扣环皮甲
Strapped Mitts	扣环护手
Strong Iron Net	强力的锻铁猎魔夹
Strong Rope Net	强力的粗绳猎魔夹
Strong Steel Net	强力的炼钢猎魔夹
Struck by Lightning	雷劈
Studded Belt	扣钉腰带
Studded Bracers	镶钉护腕
Studded Round Shield	铆钉圆盾
Stun Support	击晕（辅）
Stygian Vise	深渊腰带
Subsuming Spirit Shield	归纳魔盾
Succor of the Sinless	无罪之援
Sulphite Scarab	亚硫酸圣甲虫
Sulphite Scarab of Fumes	烟尘之亚硫酸圣甲虫
Sulphite Scarab of Greed	贪婪之亚硫酸圣甲虫
Sulphur Blowtorch	硫磺喷灯
Sulphur Flask	硫磺药剂
Sulphur Purifier	硫磺滤器
Sulphur Vents Map	硫磺蚀岸
Summit Map	寒顶之巅
Summon Carrion Golem	召唤腐化魔像
Summon Chaos Golem	召唤混沌魔像
Summon Flame Golem	召唤烈焰魔像
Summon Holy Relic	召唤圣物
Summon Ice Golem	召唤寒冰魔像
Summon Lightning Golem	召唤闪电魔像
Summon Phantasm Support	召唤幻影（辅）
Summon Raging Spirit	召唤愤怒狂灵
Summon Reaper	召唤追命死灵
Summon Skeletons	召唤魔侍
Summon Skitterbots	召唤飞掠者
Summon Stone Golem	召唤巨石魔像
Summoning Tulgraft	召唤的托沃之嫁接
Sun Leather	日光皮甲
Sun Orb	日耀法珠
Sun Plate	日光之铠
Sun Rune	太阳符文
Sunder	大地震击
Sundering Axe	裂甲巨斧
Sunfire Circlet	阳炎之冠
Sunken City Map	沉沦之城
Supreme Leather	至尊皮甲
Supreme Spiked Shield	霸者刺盾
Surveyor's Compass	测绘罗盘
Sweep	横扫
Swift Affliction Support	极速腐化（辅）
Swift Assembly Support	迅整（辅）
Swiftbrand Support	迅猛烙印（辅）
Sword of the Inverse Relic	逆世之剑
Swordstorm	落刃风暴
Synaptic Ring	突触戒指
Syndicate Medallion	辛迪加徽章
Syndicate's Garb	辛迪加之装
Synthesised Map	幻境地图
Synthesising Fragment	追忆碎片
Tailoring Orb	裁剪石
Tainted Armourer's Scrap	污秽护甲片
Tainted Blacksmith's Whetstone	污秽磨刀石
Tainted Blessing	污秽祝福
Tainted Catalyst	污秽催化剂
Tainted Chaos Orb	污秽混沌石
Tainted Chromatic Orb	污秽幻色石
Tainted Divine Teardrop	污染神泪
Tainted Exalted Orb	污秽崇高石
Tainted Jeweller's Orb	污秽工匠石
Tainted Mythic Orb	污秽神秘石
Tainted Oil	污秽圣油
Tainted Orb of Fusing	污秽链结石
Talisman Leaguestone	魔符赛季石
Talon Axe	猛禽爪斧
Tangled Fossil	纠缠化石
Tarnished Spirit Shield	环形魔盾
Tattered Cloak	破烂披风
Tattoo of the Arohongui Makanga	亚欧红古玛坎卡的文身
Tattoo of the Arohongui Moonwarden	亚欧红古月之守卫的文身
Tattoo of the Arohongui Scout	亚欧红古斥候的文身
Tattoo of the Arohongui Shaman	亚欧红古萨满的文身
Tattoo of the Arohongui Warmonger	亚欧红古好战者的文身
Tattoo of the Arohongui Warrior	亚欧红古战士的文身
Tattoo of the Hinekora Deathwarden	辛格拉死亡守卫的文身
Tattoo of the Hinekora Makanga	辛格拉玛坎卡的文身
Tattoo of the Hinekora Shaman	辛格拉萨满的文身
Tattoo of the Hinekora Storyteller	辛格拉说书人的文身
Tattoo of the Hinekora Warmonger	辛格拉好战者的文身
Tattoo of the Hinekora Warrior	辛格拉战士的文身
Tattoo of the Kitava Blood Drinker	奇塔弗汲血者的文身
Tattoo of the Kitava Heart Eater	奇塔弗吞心者的文身
Tattoo of the Kitava Makanga	奇塔弗玛坎卡的文身
Tattoo of the Kitava Rebel	奇塔弗义军的文身
Tattoo of the Kitava Shaman	奇塔弗萨满的文身
Tattoo of the Kitava Warrior	奇塔弗战士的文身
Tattoo of the Ngamahu Firewalker	努葛玛呼烈焰行者的文身
Tattoo of the Ngamahu Makanga	努葛玛呼玛坎卡的文身
Tattoo of the Ngamahu Shaman	努葛玛呼萨满的文身
Tattoo of the Ngamahu Warmonger	努葛玛呼好战者的文身
Tattoo of the Ngamahu Warrior	努葛玛呼战士的文身
Tattoo of the Ngamahu Woodcarver	努葛玛呼木匠的文身
Tattoo of the Ramako Archer	雷默科弓手的文身
Tattoo of the Ramako Fleetfoot	雷默科捷足者的文身
Tattoo of the Ramako Makanga	雷默科玛坎卡的文身
Tattoo of the Ramako Scout	雷默科斥候的文身
Tattoo of the Ramako Shaman	雷默科萨满的文身
Tattoo of the Ramako Sniper	雷默科狙击手的文身
Tattoo of the Rongokurai Brute	隆戈库莱野蛮人的文身
Tattoo of the Rongokurai Goliath	隆戈库莱巨人的文身
Tattoo of the Rongokurai Guard	隆戈库莱守卫的文身
Tattoo of the Rongokurai Makanga	隆戈库莱玛坎卡的文身
Tattoo of the Rongokurai Turtle	隆戈库莱巨龟的文身
Tattoo of the Rongokurai Warrior	隆戈库莱战士的文身
Tattoo of the Tasalio Bladedancer	塔萨里奥剑舞者的文身
Tattoo of the Tasalio Makanga	塔萨里奥玛坎卡的文身
Tattoo of the Tasalio Scout	塔萨里奥斥候的文身
Tattoo of the Tasalio Shaman	塔萨里奥萨满的文身
Tattoo of the Tasalio Tideshifter	塔萨里奥潮汐变换者的文身
Tattoo of the Tasalio Warrior	塔萨里奥战士的文身
Tattoo of the Tawhoa Herbalist	塔赫亚草药师的文身
Tattoo of the Tawhoa Makanga	塔赫亚玛坎卡的文身
Tattoo of the Tawhoa Naturalist	塔赫亚自然术士的文身
Tattoo of the Tawhoa Scout	塔赫亚斥候的文身
Tattoo of the Tawhoa Shaman	塔赫亚萨满的文身
Tattoo of the Tawhoa Warrior	塔赫亚战士的文身
Tattoo of the Tukohama Brawler	图克哈玛斗士的文身
Tattoo of the Tukohama Makanga	图克哈玛玛坎卡的文身
Tattoo of the Tukohama Shaman	图克哈玛萨满的文身
Tattoo of the Tukohama Warcaller	图克哈玛战争司号的文身
Tattoo of the Tukohama Warmonger	图克哈玛好战者的文身
Tattoo of the Tukohama Warrior	图克哈玛战士的文身
Tattoo of the Valako Makanga	瓦拉克玛坎卡的文身
Tattoo of the Valako Scout	瓦拉克斥候的文身
Tattoo of the Valako Shaman	瓦拉克萨满的文身
Tattoo of the Valako Shieldbearer	瓦拉克盾卫的文身
Tattoo of the Valako Stormrider	瓦拉克驭雷者的文身
Tattoo of the Valako Warrior	瓦拉克战士的文身
Taurus Talisman	金牛魔符
Teak Round Shield	柚木圆盾
Teal Oil	水蓝圣油
Tectonic Slam	破釜一击
Telesia's Ducat	特莱西亚纪念币
Temperance	千锤百炼
Tempered Foil	强化细剑
Tempering Catalyst	回火催化剂
Tempering Orb	回火石
Tempest Leaguestone	风暴赛季石
Tempest Shield	暴风之盾
Templar Astrolabe	圣堂星盘
Templar Enshrouding Crystal	圣堂雾隐水晶
Templar Uniforms	圣堂制服
Temple Map	夺魂之殿
Temporal Chains	时空锁链
Temporal Rift	时空裂隙
Tender Embrace	温柔之拥
Tenderizer	裂肉之锤
Tenebrous Ring	戒指：暗黑
Terrace Map	海滨台地
Terrible Secret of Space	洪荒秘辛
Terror Claw	恐惧之牙
Terror Maul	惧灵重锤
Thaumaturge's Delirium Orb	奇术师的雾魇宝珠
Thaumaturge's Incubator	奇术师的孕育石
Thaumaturgical Net	奇术猎魔夹
Thaumaturgical Sensing Charm	奇术感知魔符
Thaumaturgical Ward	奇术结界
Thaumetic Blowtorch	奇术喷灯
Thaumetic Emblem	奇术徽章
Thaumetic Flashpowder	托麦迪克闪光粉
Thaumetic Sulphite	托麦迪克亚硫酸
The Academic	学院派
The Admirer	仰慕者
The Adventuring Spirit	冒险精神
The Aesthete	大艺术家
The Apex	巨灵之印
The Apothecary	药剂师
The Archmage's Right Hand	大法师的右手
The Arena Champion	竞技场冠军
The Army of Blood	鲜血大军
The Artist	艺者
The Aspirant	雄心
The Astromancer	星象学家
The Avenger	复仇者
The Awakened	觉醒
The Bargain	交易
The Battle Born	战火锻造
The Bear Woman	熊女
The Beast	狂兽
The Betrayal	背叛
The Bitter Blossom	猛烈绽放
The Black Barya	漆黑巴雅
The Black Flag	黑旗
The Blazing Fire	灼热之火
The Blessing of Moosh	穆希保佑
The Blood Idol	染血塑像
The Body	血肉之躯
The Bones	骸骨
The Book of Jamanra	亚曼拉之书
The Brawny Battle Mage	强壮的战斗法师
The Breach	裂隙
The Brittle Emperor	枯骨皇帝
The Cache	密藏
The Cacophony	不协之音
The Calling	越界的呼唤
The Card Sharp	神恩之赐
The Carrion Crow	食腐掠鸦
The Cartographer	制图师
The Cataclysm	巨变
The Catalyst	灾变
The Catch	隐情
The Celestial Justicar	天堂执法官
The Celestial Stone	天堂之石
The Chains that Bind	束缚之链
The Changeling's Ducat	变化灵纪念币
The Cheater	出老千
The Chosen	天选
The Coming Storm	风暴来袭
The Conduit	雷针
The Craving	渴求
The Cursed King	诅咒之王
The Damned	咒诅之灵
The Dapper Prodigy	极致不凡
The Dark Mage	黑暗术者
The Darkest Dream	深深黑梦
The Deal	买卖
The Deceiver	狡徒
The Deep Ones	深渊之子
The Demon	恶魔
The Demoness	魅魔
The Destination	目的地
The Devastator	蹂躏之王
The Doctor	疯医
The Doppelganger	傀儡
The Dragon	巨龙
The Dragon's Heart	龙之心
The Dreamer	追梦者
The Dreamland	梦境
The Drunken Aristocrat	酒醉贵族
The Dungeon Master	地下城大师
The Easy Stroll	轻松漫步
The Eldritch Decay	裂界之殇
The Emptiness	万事皆空
The Encroaching Darkness	黑暗来犯
The Endless Darkness	无尽黑暗
The Endurance	耐久者
The Enforcer	执行官
The Enlightened	智慧启蒙
The Enthusiasts	古道热肠
The Escape	逃亡
The Eternal War	永恒之战
The Ethereal	空灵
The Everlasting	永世长存
The Explorer	探险家
The Eye of Desire	欲望之眼
The Eye of Fury	愤怒之眼
The Eye of Terror	恐怖之眼
The Eye of the Dragon	龙之眼
The Fathomless Depths	无尽深渊
The Feast	盛宴
The Fiend	劣魔
The Finishing Touch	终结一触
The Fishmonger	鱼贩
The Fletcher	制箭者
The Flora's Gift	芙劳拉的赠礼
The Fool	愚人
The Forbidden Fruit	禁忌果实
The Forgotten Treasure	被遗忘的宝藏
The Formless Sea	无迹之海
The Forsaken	遗弃之物
The Fortunate	垂青之运
The Forward Gaze	放远目光
The Fox	狡狐
The Fox in the Brambles	荆林之狐
The Gambler	赌徒
The Garish Power	炫耀之力
The Gemcutter	珠宝匠
The Genteel's Ducat	贵族纪念币
The Gentleman	绅士之风
The Gladiator	斗士
The Goddess of Water	水之女神
The Golden Era	黄金纪元
The Golden Ibis	金鹮
The Great Avalanche	崩塌盛雪
The Greatest Intentions	至高之愿
The Grey Wind Howls	灰风呼号
The Gulf	天人永隔
The Hale Heart	壮心不已
The Harvester	收割者
The Head of Vruun	弗伦之首
The Hermit	隐士
The Heroic Shot	英勇打击
The Hive of Knowledge	知识之巢
The Hoarder	宝箱
The Hook	钩子
The Hunger	饥饿
The Immortal	永恒不朽
The Incantation	咒语
The Innocent	无辜者
The Inoculated	移花接木
The Insane Cat	失智猫咪
The Insatiable	永不满足
The Inventor	发明家
The Jester	小丑
The Jeweller's Boon	珠宝匠的福祉
The Journalist	狗仔队
The Journey	旅程
The King's Blade	王者之刃
The King's Heart	王者之心
The Lake	卡兰德之湖
The Landing	降临
The Last Laugh	笑到最后
The Last One Standing	屹立不败之人
The Last Supper	最后的晚餐
The Leviathan	海怪
The Lich	巫妖
The Life Thief	生命窃贼
The Lion	雄狮
The Long Con	长线钓鱼
The Long Watch	漫长守望
The Lord in Black	暗黑之王
The Lord of Celebration	欢庆领主
The Lover	情人
The Lunaris Priestess	月影女祭司
The Mad King	狂王
The Magma Crab	熔岩蟹
The Master	主宰
The Master Artisan	工匠大师
The Maven's Beacon	贤主信标
The Maven's Writ	贤主敕令
The Mayor	庄园主
The Mercenary	佣兵
The Messenger	信使
The Metalsmith's Gift	铁匠的赠礼
The Mind's Eyes	心灵之眼
The Miracle	奇迹
The Mortinomicon Exitio Immortalis	湮灭永生死灵之书
The Mountain	山脉
The Nurse	照料者
The Oath	力之誓言
The Obscured	黑暗缭绕
The Offering	奉献
The Offspring	苗裔
The Old Man	老人
The One That Got Away	离开的人是你
The One With All	完人
The Opulent	净白
The Pack Leader	群聚之首
The Pact	协约
The Patient	病患
The Penitent	忏悔者
The Poet	诗人
The Polymath	博学者
The Porcupine	射成筛子
The Price of Devotion	虔诚的代价
The Price of Loyalty	忠诚的代价
The Price of Prescience	预见的代价
The Price of Protection	保护的代价
The Primordial	起源
The Prince of Darkness	黑暗君王
The Professor	教授
The Progeny of Lunaris	月影的子嗣
The Puzzle	谜团
The Queen	女王
The Rabbit's Foot	幸运兔脚
The Rabid Rhoa	疯狂恐喙鸟
The Realm	家的捷径
The Return of the Rat	硕鼠归来
The Risk	危机
The Rite of Elements	元素祭祀
The Road to Power	力量之道
The Rusted Bard	锈铁诗人
The Ruthless Ceinture	残酷之环
The Sacrifice	牺牲
The Saint's Treasure	圣人之礼
The Samurai's Eye	武士之眼
The Scarred Meadow	创痕之原
The Scavenger	拾荒者
The Scholar	学者
The Scout	斥候
The Sea Pearl Heirloom	海珍珠的遗产
The Seeker	寻觅者
The Sephirot	生命之树
The Shaper's Key	塑界者之钥
The Shaper's Realm	创世之境
The Shepherd's Sandals	牧羊人的凉鞋
The Shieldbearer	持盾人
The Shortcut	捷径
The Side Quest	支线任务
The Sigil	魔符
The Silly Boy	傻小子
The Siren	海妖
The Skeleton	魔侍
The Slumbering Beast	沉睡之兽
The Soul	灵魂
The Spark and the Flame	闪光与火焰
The Spoiled Prince	骄纵皇子
The Staff of Purity	纯净之杖
The Standoff	冷淡
The Stormcaller	风暴使者
The Strategist	兵法家
The Summoner	召唤师
The Sun	烈日
The Surgeon	外科医师
The Surveyor	勘查员
The Survivalist	求生专家
The Sustenance	给养
The Sword King's Salute	剑圣的致敬
The Teardrop	海神之泪
The Thaumaturgist	大奇术师
The Thought Extractor	思想萃取器
The Throne	王座
The Tinkerer's Table	修补匠之桌
The Tireless Extractor	恒久榨取
The Tower	塔峰
The Traitor	背叛者
The Transformation	变身
The Trial	远征
The Tumbleweed	风滚草
The Twilight Moon	暮光之月
The Twins	孪生
The Tyrant	 暴虐之灵
The Unbreakable	牢不可破装置
The Undaunted	无畏者
The Undisputed	无可争议者
The Unexpected Prize	意外收获
The Union	联姻
The Valkyrie	女之武神
The Valley of Steel Boxes	金属盒子
The Vast	平壤
The Visionary	梦想家
The Void	虚空
The Vox Twins	沃克斯兄弟
The Warden	典狱长
The Warlord	大军阀
The Watcher	凝视者
The Web	命运之网
The Wedding Gift	新婚赠礼
The White Knight	白衣骑士
The Whiteout	雪盲
The Wilted Rose	枯萎玫瑰
The Wind	风
The Witch	巫婆
The Wolf	群狼之王
The Wolf's Legacy	狼王的遗产
The Wolf's Shadow	狼的影子
The Wolven King's Bite	狼王之弦
The Wolverine	金刚狼
The World Eater	噬界者
The Wrath	怨忿
The Wretched	死灵遗物
Theatre Disguise Kit	剧院易容工具
Theatre of Lies Map	谎言剧院地图
Thermal Vents Chart	热泉裂口海图
Thicket Bow	林野猎弓
Thicket Map	惊惧树丛
Thief's Garb	窃贼之装
Thief's Trinket	赏金猎人饰品
Thirst for Knowledge	求知若渴
Thorium Spirit Shield	暗金魔盾
Thorn Rapier	棘刺细剑
Three Faces in the Dark	黑暗三面
Three Hands Talisman	三手魔符
Three Rat Talisman	三鼠魔符
Three Voices	三魔音
Thresher Claw	撕裂尖爪
Throat Stabber	刺喉刃
Thunderous Skies	怒雷之空
Thunderstorm	雷霆风暴
Thwarting Gauntlets	御敌护手
Tibbs' Wealth	特卜斯的财宝
Tiger Hook	虎钩
Tiger Sword	虎牙巨剑
Tiger Talisman	猛虎魔符
Tiger's Paw	虎爪刃
Timber Axe	裂木巨斧
Time Rune	时光符文
Time-Lost Incubator	失落的孕育石
Time-Lost Relic	失落遗骨
Time-light Scroll	时光卷轴
Timeless Astrolabe	永恒星盘
Timeless Delirium Orb	永恒的雾魇宝珠
Timeless Eternal Emblem	永恒帝国印记
Timeless Eternal Empire Splinter	永恒帝国裂片
Timeless Jewel	永恒珠宝
Timeless Karui Emblem	永恒卡鲁印记
Timeless Karui Splinter	永恒卡鲁裂片
Timeless Maraketh Emblem	永恒马拉克斯印记
Timeless Maraketh Splinter	永恒马拉克斯裂片
Timeless Templar Emblem	永恒圣堂印记
Timeless Templar Splinter	永恒圣堂裂片
Timeless Vaal Emblem	永恒瓦尔印记
Timeless Vaal Splinter	永恒瓦尔裂片
Timeworn Claw	远古战爪
Timeworn Reliquary Key	尘封圣物厅钥匙
Tinker Gloves	工匠手套
Titan Gauntlets	巨人护手
Titan Greaves	巨人胫甲
Titan Plate	泰坦战铠
Titanic Scarab	泰坦圣甲虫
Titanic Scarab of Legend	传奇之泰坦圣甲虫
Titanic Scarab of Treasures	宝藏之泰坦圣甲虫
Titanium Glennach Cairns Watchstone	钛金格伦纳赫石冢守望石
Titanium Haewark Hamlet Watchstone	钛金海沃克村守望石
Titanium Lex Ejoris Watchstone	钛金恩约利斯之律守望石
Titanium Lex Proxima Watchstone	钛金未来之律守望石
Titanium Lira Arthain Watchstone	钛金利拉亚森守望石
Titanium New Vastir Watchstone	钛金新瓦斯蒂尔守望石
Titanium Spirit Shield	巨人魔盾
Titanium Tirn's End Watchstone	钛金提恩止境守望石
Titanium Valdo's Rest Watchstone	钛金瓦尔多之息守望石
Tolman's Bracelet	托尔曼的手镯
Tomahawk	征战之斧
Tome Relic	典籍遗物
Topaz Flask	黄玉药剂
Topaz Ring	黄玉戒指
Torment Leaguestone	苦痛赛季石
Torment Scarab	苦痛圣甲虫
Torment Scarab of Peculiarity	怪奇之苦痛圣甲虫
Torment Scarab of Possession	附身之苦痛圣甲虫
Torment Scarab of Release	解脱之苦痛圣甲虫
Torn Cloak	破旧披风
Tornado	龙卷旋风
Tornado Shot	龙卷射击
Tornado Wand	狂风法杖
Torture Cage	刑罚头笼
Torturer Garb	刑罚者束衣
Torturer's Mask	刑罚者之面
Totemic Idol	图腾雕像
Totemic Maul	图腾巨锤
Touch of God	天谴之拳
Tower Key	神塔之钥
Tower Map	高塔
Toxic Rain	毒雨
Toxic Sewer Map	剧毒水道
Toxic Tidings	剧毒浪潮
Tranquillity	宁静
Transfer-attuned Spirit Shield	适应型魔盾
Transformer Staff	变形长杖
Transforming Power Core	变换力量核心
Transfusion Support	渗透（辅）
Transmutation Shard	蜕变石碎片
Trap Disarmament Contract	解除陷阱合同
Trap Support	陷阱（辅）
Trap and Mine Damage Support	陷阱及地雷伤害（辅）
Trapper Boots	猎人之靴
Trapper Mitts	猎人护手
Trapsetter Gloves	布陷者手套
Trarthan Flashpowder	特拉珊闪光粉
Trarthan Powder	特拉珊粉
Trarthan Scarab	特拉特斯圣甲虫
Trarthan Scarab of Infamy	恶名之特拉特斯圣甲虫
Trarthan Scarab of Renown	威名之特拉特斯圣甲虫
Trarthan Scarab of Surprising Alliances	意外联盟之特拉特斯圣甲虫
Trauma Support	内伤（辅）
Traumatic Fragment	创痛碎片
Traumatic Reliquary Key	圣物厅钥匙：创痛
Treasure Hunter	赏金猎手
Treasure Key	古铜钥匙
Treasures of the Vaal	瓦尔宝藏
Tribal Circlet	祭仪之冠
Tribal Club	祭仪之杵
Tribal Maul	祭仪巨锤
Tribute to the Goddess	女神贡品
Tricorne	三角帽
Trinity Support	三位一体（辅）
Triskaidekaphobia	十三大忌
Trisula	三叉短匕
Triumphant Lamellar	胜利盔甲
Tropical Island Map	晴空幽岛
Tukohama's Tooth	图克哈玛之牙
Tul's Breachstone	托沃裂隙石
Tul's Charged Breachstone	托沃的充能裂隙之石
Tul's Enriched Breachstone	托沃的强化裂隙之石
Tul's Flawless Breachstone	托沃的无暇裂隙石
Tul's Pure Breachstone	托沃的纯净裂隙之石
Tullina's Engagement Ring	图林娜的婚戒
Turbulent Catalyst	猛烈催化剂
Turn the Other Cheek	忍辱
Turquoise Amulet	青玉护身符
Tusked Hominid Skull	长牙人骨
Twig Spirit Shield	残枝魔盾
Twilight Blade	暮光长剑
Twilight Regalia	暮光法衣
Twin Claw	重刃爪
Two-Handed Sword	双手剑
Two-Point Arrow Quiver	双锋箭袋
Two-Stone Ring	双玉戒指
Tyrant's Sekhem	暴君之统
Tzamoto's Ducat	提扎墨脱纪念币
Ukatoa's Ducat	乌卡托亚纪念币
Ultimatum Scarab	致命贪婪圣甲虫
Ultimatum Scarab of Bribing	贿赂之致命贪婪圣甲虫
Ultimatum Scarab of Catalysing	催化之致命贪婪圣甲虫
Ultimatum Scarab of Dueling	决斗之致命贪婪圣甲虫
Ultimatum Scarab of Inscription	战书之致命贪婪圣甲虫
Unbound Ailments Support	异常爆发（辅）
Uncarved Gemstone	待雕琢的宝石
Unchained	破除枷锁
Underground Forest	地下森林
Underground River Map	地底之河
Underground Sea Map	滨海幽穴
Undying Flesh Talisman	不朽魔符
Unearth	亵渎之矛
Unholy Trinity Support	不洁三体（辅）
Unleash Support	释出（辅）
Unrelenting Timeless Eternal Emblem	不屈帝国印记
Unrelenting Timeless Karui Emblem	不屈卡鲁印记
Unrelenting Timeless Maraketh Emblem	不屈马拉克斯印记
Unrelenting Timeless Templar Emblem	不屈圣堂印记
Unrelenting Timeless Vaal Emblem	不屈瓦尔印记
Unrequited Love	一厢情愿
Unset Amulet	潜能项链
Unset Ring	潜能之戒
Unshaping Orb	裂界之玉
Unstable Catalyst	不稳定的催化剂
Unstable Implant	不稳定植入体
Urgent Orders Support	紧急号令（辅）
Urn Relic	壶瓮遗物
Urn of Farud	法鲁德之瓮
Urn of the Original Ashes	创世灰烬之瓮
Ursa Talisman	熊战士魔符
Ursine Charm	蛮熊咒符
Ursine Pelt	熊首皮盔
Uul-Netol's Breachstone	乌尔尼多裂隙石
Uul-Netol's Charged Breachstone	乌尔尼多的充能裂隙之石
Uul-Netol's Enriched Breachstone	乌尔尼多的强化裂隙之石
Uul-Netol's Flawless Breachstone	乌尔尼多的无暇裂隙石
Uul-Netol's Pure Breachstone	乌尔尼多的纯净裂隙之石
Vaal Absolution	瓦尔：赦罪
Vaal Ancestral Warchief	瓦尔：先祖战士长
Vaal Animate Weapon	瓦尔：幻化武器
Vaal Arc	瓦尔：电弧
Vaal Arctic Armour	瓦尔：极地装甲
Vaal Aspect	瓦尔之相
Vaal Axe	瓦尔巨斧
Vaal Blade	瓦尔军刃
Vaal Blade Flurry	瓦尔：刀刃乱舞
Vaal Blade Vortex	瓦尔：飞刃风暴
Vaal Blight	瓦尔：枯萎
Vaal Breach	瓦尔：裂隙
Vaal Buckler	瓦尔轻盾
Vaal Burning Arrow	瓦尔：燃烧箭矢
Vaal Caustic Arrow	瓦尔：腐蚀箭矢
Vaal Clarity	瓦尔：清晰
Vaal Claw	瓦尔战爪
Vaal Cleave	瓦尔：劈砍
Vaal Cold Snap	瓦尔：霜暴
Vaal Cyclone	瓦尔：旋风斩
Vaal Detonate Dead	瓦尔：爆灵术
Vaal Discipline	瓦尔：纪律
Vaal Domination	瓦尔：霸气之击
Vaal Double Strike	瓦尔：双重打击
Vaal Earthquake	瓦尔：震地
Vaal Enshrouding Crystal	瓦尔雾隐水晶
Vaal FireTrap	瓦尔：火焰陷阱
Vaal Fireball	瓦尔：火球
Vaal Firestorm	瓦尔：烈炎风暴
Vaal Flameblast	瓦尔：烈焰爆破
Vaal Flesh Offering	瓦尔：血肉奉献
Vaal Flicker Strike	瓦尔：闪现打击
Vaal Gauntlets	瓦尔护手
Vaal Glacial Hammer	瓦尔：冰霜之锤
Vaal Grace	瓦尔：优雅
Vaal Greatsword	瓦尔巨剑
Vaal Greaves	瓦尔胫甲
Vaal Ground Slam	瓦尔：裂地之击
Vaal Haste	瓦尔：迅捷
Vaal Hatchet	瓦尔战斧
Vaal Heavy Strike	瓦尔：重击
Vaal Ice Nova	瓦尔：冰霜新星
Vaal Ice Shot	瓦尔：冰霜射击
Vaal Immortal Call	瓦尔：不朽怒嚎
Vaal Impurity of Fire	瓦尔：不净之火
Vaal Impurity of Ice	瓦尔：不净之冰
Vaal Impurity of Lightning	瓦尔：不净之雷
Vaal Lightning Arrow	瓦尔：闪电箭矢
Vaal Lightning Strike	瓦尔：闪电打击
Vaal Lightning Trap	瓦尔：闪电陷阱
Vaal Lightning Warp	瓦尔：闪电传送
Vaal Mask	瓦尔之面
Vaal Molten Shell	瓦尔：熔岩护盾
Vaal Molten Strike	瓦尔：熔岩之击
Vaal Orb	瓦尔宝珠
Vaal Power Siphon	瓦尔：力量抽取
Vaal Pyramid Map	瓦尔金字塔
Vaal Rain of Arrows	瓦尔：箭雨
Vaal Rapier	瓦尔细剑
Vaal Reap	瓦尔：绝命之镰
Vaal Reave	瓦尔：冲击波
Vaal Regalia	瓦尔法衣
Vaal Rejuvenation Totem	瓦尔：回春图腾
Vaal Reliquary Key	瓦尔圣物厅钥匙
Vaal Righteous Fire	瓦尔：正义之火
Vaal Sacrifice Support	瓦尔献祭（辅）
Vaal Sceptre	瓦尔短杖
Vaal Scouting Report	瓦尔侦察报告
Vaal Smite	瓦尔：惩击
Vaal Soul Harvesting	瓦尔：灵魂收割
Vaal Spark	瓦尔：电球
Vaal Spectral Throw	瓦尔：灵体投掷
Vaal Spirit Shield	瓦尔魔盾
Vaal Split Arrow	瓦尔：分裂箭矢
Vaal Storm Call	瓦尔：风暴呼唤
Vaal Summon Skeletons	瓦尔：召唤魔侍
Vaal Sweep	瓦尔：横扫
Vaal Temple Map	瓦尔密殿
Vaal Temptation Support	瓦尔诱惑（辅）
Vaal Venom Gyre	瓦尔：剧毒旋风
Vaal Volcanic Fissure	瓦尔：火山裂缝
Valako's Jaw	瓦拉克之颚
Valdo Map	瓦尔多地图
Valdo's Puzzle Box	瓦尔多的谜之匣
Vampiric Link	血灵羁绊
Vanguard Belt	先锋腰带
Vanity	虚荣
Variscite Blade	碧铜短剑
Varnished Coat	映彩外套
Vault Key	宝库钥匙
Vault Map	机关宝库
Veiled Chaos Orb	加密混沌石
Veiled Exalted Orb	加密崇高石
Veiled Scarab	加密圣甲虫
Velka's Allflame	维尔卡的不灭之火
Velour Boots	丝绒之靴
Velour Gloves	丝绒手套
Velvet Gloves	丝绒手套
Velvet Slippers	丝绒便鞋
Vengeful Contract	复仇契约
Vengeful Cry	复仇咆哮
Venom Gyre	剧毒旋风
Verdant Oil	翠绿圣油
Veritania's Citadel Map	维利塔妮娅要塞地图
Veritania's Crest	维利塔妮娅之冠
Vermillion Ring	朱砂之戒
Versatile Keyring	多用钥匙环
Vial Of Power	力量药剂
Vial of Awakening	觉醒魔瓶
Vial of Consequence	结论魔瓶
Vial of Dominance	统御魔瓶
Vial of Fate	命运魔瓶
Vial of Sacrifice	献祭魔瓶
Vial of Summoning	召唤魔瓶
Vial of Transcendence	超越魔瓶
Vial of the Ghost	鬼魂魔瓶
Vial of the Ritual	仪祭魔瓶
Vicious Projectiles Support	邪恶投掷（辅）
Vigilant Strike	戒备打击
Vigilante Contract	义警契约
Vile Arrow Quiver	恶矢箭袋
Vile Power	恶毒的权力
Vile Staff	毒牙长杖
Vile Toxins Support	猛毒（辅）
Villa Map	魅影别墅
Vine Circlet	藤蔓之冠
Vinia's Token	薇妮雅的信物
Violent Desire	暴烈欲望
Violet Oil	紫色圣油
Viper Strike	毒蛇打击
Viridi's Finger	维里迪之指
Viridian Jewel	翠绿珠宝
Viridian Watchstone	翠绿守望石
Viscera Cauldron	脏腑之炉
Visceral Reliquary Key	圣物厅钥匙：内脏
Visored Sallet	清视护盔
Vitality	活力
Vivid Crystallised Lifeforce	活性黄晶命能
Vivid Wisps	活性鬼灵
Void Axe	虚影巨斧
Void Fangs	虚空之牙
Void Manipulation Support	虚空操纵（辅）
Void Sceptre	虚影短杖
Void Shockwave Support	虚空震波（辅）
Void Sphere	虚空法球
Void of the Elements	元素虚空
Voidborn Reliquary Key	圣物厅钥匙：虚空血脉
Voidstorm Support	虚空风暴（辅）
Volatile Dead	灵体火球
Volatile Power	不稳定的力量
Volatile Vaal Orb	无常瓦尔宝珠
Volatility Support	无常（辅）
Volcanic Fissure	火山裂缝
Volcano Map	火山炎域
Volkuur's Key	福库尔之钥
Volley Support	齐射（辅）
Voltaxic Burst	雷电魔爆
Voltaxic Flashpowder	魔暴闪光粉
Vortex	漩涡
Vortex Mine	漩涡地雷
Vulnerability	脆弱
Vulture Talisman	秃鹫魔符
Wailing Essence of Anger	愤怒之哀嚎精华
Wailing Essence of Anguish	煎熬之哀嚎精华
Wailing Essence of Contempt	轻视之哀嚎精华
Wailing Essence of Doubt	疑惑之哀嚎精华
Wailing Essence of Fear	恐惧之哀嚎精华
Wailing Essence of Greed	贪婪之哀嚎精华
Wailing Essence of Hatred	憎恨之哀嚎精华
Wailing Essence of Loathing	厌恶之哀嚎精华
Wailing Essence of Rage	肆虐之哀嚎精华
Wailing Essence of Sorrow	哀惜之哀嚎精华
Wailing Essence of Spite	刻毒之哀嚎精华
Wailing Essence of Suffering	苦难之哀嚎精华
Wailing Essence of Torment	折磨之哀嚎精华
Wailing Essence of Woe	悲痛之哀嚎精华
Wailing Essence of Wrath	雷霆之哀嚎精华
Wailing Essence of Zeal	热情之哀嚎精华
Wall of Force	力场之墙
Walnut Spirit Shield	桃木魔盾
Wand Teleport	法杖传送
War Axe	行军斧
War Banner	战旗
War Buckler	战争轻盾
War Hammer	战锤
War Plate	战争之铠
War Rune	战争符文
War Sword	征战之剑
Warbands Leaguestone	军团赛季石
Ward Support	结界（辅）
Warlock Boots	咒士之靴
Warlock Gloves	咒士手套
Warlord	督军
Warlord's Exalted Orb	督军的崇高石
Warlord's Mark	督军印记
Waste Pool Map	死寂泥沟
Wasteland Map	荒地
Watcher Talisman	守望者魔符
Waterways Map	危机水道
Wave of Conviction	定罪波
Waxed Garb	蜡封束衣
Wealth and Power	钱与权
Weapon Recombinator	武器重组器
Weeping Essence of Anger	愤怒之啼泣精华
Weeping Essence of Contempt	轻视之啼泣精华
Weeping Essence of Doubt	疑惑之啼泣精华
Weeping Essence of Fear	恐惧之啼泣精华
Weeping Essence of Greed	贪婪之啼泣精华
Weeping Essence of Hatred	憎恨之啼泣精华
Weeping Essence of Rage	肆虐之啼泣精华
Weeping Essence of Sorrow	哀惜之啼泣精华
Weeping Essence of Suffering	苦难之啼泣精华
Weeping Essence of Torment	折磨之啼泣精华
Weeping Essence of Woe	悲痛之啼泣精华
Weeping Essence of Wrath	雷霆之啼泣精华
Wereclaw Talisman	亡爪魔符
Whalebone Rapier	鲸骨细刃
Wharf Map	毒牙海港
When Currents Blaze	炽焰疾电
Whirling Blades	回旋之刃
Whisper-woven Cloak	隐匿披风
Whispering Delirium Orb	低语的雾魇宝珠
Whispering Essence of Contempt	轻视之低语精华
Whispering Essence of Greed	贪婪之低语精华
Whispering Essence of Hatred	憎恨之低语精华
Whispering Essence of Woe	悲痛之低语精华
Whispering Incubator	低语的孕育石
Who Asked	求取之人
Widowsilk Robe	毒蛛丝之袍
Wild Crystallised Lifeforce	狂野紫晶命能
Wild Leather	狂野部族皮甲
Wild Strike	野性打击
Wild Wisps	狂野鬼灵
Wildfire	地狱火群
Windbreak Boots	破风之靴
Windburst Support	风爆术（辅）
Winged Abyss Scarab	有翼的深渊圣甲虫
Winged Ambush Scarab	有翼的强袭圣甲虫
Winged Bestiary Scarab	有翼的猎魔圣甲虫
Winged Blight Scarab	有翼的菌潮圣甲虫
Winged Breach Scarab	有翼的裂隙圣甲虫
Winged Cartography Scarab	有翼的制图者圣甲虫
Winged Divination Scarab	有翼的神恩圣甲虫
Winged Elder Scarab	有翼的裂界者圣甲虫
Winged Expedition Scarab	有翼的先祖秘藏圣甲虫
Winged Harbinger Scarab	有翼的先驱者圣甲虫
Winged Legion Scarab	有翼的军团圣甲虫
Winged Reliquary Scarab	有翼的遗物厅圣甲虫
Winged Shaper Scarab	有翼的塑界者圣甲虫
Winged Sole	羽翼鞋底
Winged Sulphite Scarab	有翼的亚硫酸圣甲虫
Winged Torment Scarab	有翼的苦痛圣甲虫
Winged Ultimatum Scarab	有翼的致命贪婪圣甲虫
Wings of Vastiri	瓦斯提里之翼
Winter Crown	寒冬之冠
Winter Orb	寒冬宝珠
Winter's Embrace	凛冬之拥
Wintertide Brand	冬潮烙印
Wither	死亡凋零
Withering Step	凋零步
Withering Touch Support	凋零之触（辅）
Wolf Alpha Talisman	头狼魔符
Wolf Pelt	狼首皮盔
Woodful Staff	坚木长杖
Woodsplitter	柴斧
Wool Gloves	羊毛手套
Wool Shoes	羊毛之鞋
Wraith Axe	凶灵之斧
Wraith Sword	凶灵巨剑
Wrapped Boots	裹趾凉鞋
Wrapped Gift	礼物包裹
Wrapped Mitts	裹趾护手
Wrath	雷霆
Wreathed in Light	辉耀加身
Wrist Chopper	断腕之刃
Writhing Invitation	蠕动的邀请
Writhing Talisman	狂癫魔符
Wyrm Mace	古龙之锤
Wyrmbone Rapier	龙骨细剑
Wyrmscale Boots	地蝮鳞长靴
Wyrmscale Doublet	龙鳞战甲
Wyrmscale Gauntlets	蝮鳞手套
Wyvernscale Boots	腾龙鳞长靴
Wyvernscale Gauntlets	腾龙鳞手套
Xoph's Breachstone	索伏裂隙石
Xoph's Charged Breachstone	索伏的充能裂隙之石
Xoph's Enriched Breachstone	索伏的强化裂隙之石
Xoph's Flawless Breachstone	索伏的无暇裂隙石
Xoph's Pure Breachstone	索伏的纯净裂隙之石
Yew Spirit Shield	紫衫魔盾
Yriel's Key	亚瑞尔之钥
Zealot Boots	狂热者长靴
Zealot Gloves	狂热者手套
Zealot Helmet	热战之盔
Zealotry	奋锐光环
Ziggurat Map	灵祭塔庙
Zodiac Leather	星辰皮甲
Zorath's Eye of Authority	威权之佐拉斯之眼
Zorath's Eye of Malevolence	恶意之佐拉斯之眼
Zorath's Eye of the Endless	无尽之佐拉斯之眼
Zorath's Eye of the Inevitable	必然之佐拉斯之眼
[DNT - UNUSED] Allflame Ember of Rats	鼠患之不灭余烬
[DNT - UNUSED] Arcane Orders Runegraft	奥术敕令符文嵌板
[DNT - UNUSED] Limiting Runegraft	限界符文嵌板
[DNT - UNUSED] Martial Orders Runegraft	武律敕令符文嵌板
[DNT - UNUSED] Test Runegraft	实验符文嵌板
[DNT] Call of the Wild	野性呼唤
[DO NOT USE] Candlestick Relic	[请勿使用]烛台遗物
[DO NOT USE] Censer Relic	[请勿使用]香炉遗物
[DO NOT USE] Coffer Relic	[请勿使用]匣柜遗物
[DO NOT USE] Papyrus Relic	[请勿使用]纸草遗物
[DO NOT USE] Processional Relic	[请勿使用]圣歌遗物
[DO NOT USE] Tome Relic	[请勿使用]典籍遗物
[DO NOT USE] Urn Relic	[请勿使用]壶瓮遗物
";

    const string Monsters = @"
A'alai	艾亚莱
Abaxoth, the End of All That Is	终焉之末阿巴萨斯
Abberath's Elite	艾贝拉斯的精英
Abberath, the Cloven One	艾贝拉斯
Abhorred Elitist	不朽精锐
Aboriginal Chieftain	元灵酋长
Abstract of Judgement	深奥的审判
Abyssal Crystal	深渊水晶
Abyssal Spire	深渊尖塔
Abyssal Strangler	深渊绞杀者
Abyssal Walker	深渊行者
Accursed Deceiver	受诅咒的诈欺者
Accursed Monolith	禁锢石像
Achioc, the Glacier	沉冰之兆阿希奥克
Acid Slitherer	嗜血滑行者
Adherent of Zarokh	扎洛卡
Adiyah, the Wayfinder	寻路者艾蒂娅
Admiral Darnaw	海军上将达诺
Admiral Valerius	瓦勒留斯提督
Adolescent Arachnid	未熟蜘蛛
Adolescent Rhex	青春凶鸟
Adolescent Rhoa	怒啄恐喙鸟
Adolescent Saqawine Rhoa	苍空恐喙鸟幼崽
Adolescent Wolf	幼狼
Afarud Bladedancer	阿法鲁德刃舞者
Afarud Chest	阿法鲁德宝箱
Afarud Shieldbearer	阿法鲁德擎盾者
Afarud Stolen Treasure	阿法鲁德失窃宝藏
Affliction Totem	折磨图腾
Agent of the Void	虚空魅影
Aggravated Wound	恶化伤口
Aggressive Saqawine Rhoa	冲动苍空恐喙鸟
Agnerax	阿格拉斯
Agnerix	阿格莉斯
Agnosia, Arbiter of the Hollow	虚空仲裁者阿格诺西亚
Agony Crawler	苦痛爬行者
Ahuana	阿华纳
Ahuana, Architect of Ceremonies	仪式建筑师阿华娜
Ahuatotli, the Blind	盲目者亚华托提利
Aidan the Frenzied	迅捷之影艾丹
Ailentia Rac	艾伦迪亚
Ailith	艾利丝
Ainsley Varrich	安斯雷·瓦里希
Aisling Laffrey	爱斯林·拉佛瑞
Akaveesh	阿卡比思
Akoya	阿寇亚
Al-Hezmin, The Hunter	猎人阿尔赫兹敏
Alal the Terrifying	恐怖的阿拉尔
Albino Rhoa	白毛恐喙鸟
Alira	阿莉亚
Alira Darktongue	禁忌祭者阿莉亚
Alira's Archer	阿莉拉的弓手
Alira's Bandit	阿莉拉的土匪
Alira's Blood Guard	阿莉亚的赤血守卫
Alira's Blood Hand	阿莉亚的赤血杀手
Alira's Deadeye	阿莉亚的穿心之弓
Alira's Dearest	阿莉亚的宠物
Alira's Martyr	阿莉亚的狂信者
Alira's Souleye	阿莉亚的断魂弓手
Aloris, the First Light	曙光阿罗瑞斯
Alpha Paradisae	圣域元灵
Alpine Devil	尖角羊人
Alpine Shaman	羊人萨满
Also Hailrake	严寒之使
Altered Synthete	变化的融合体
Alva, Master Explorer	阿尔瓦，探索大师
Amalgam of Nightmares	噩梦水银
Amanamu, Liege of the Lightless	暗光领主阿曼娜姆
Amarissa, Daughter of Merveil	莫薇儿之女埃玛莉莎
Ambrius, Legion Slayer	千人斩安布里奥斯
Ambrosia, Daughter of Merveil	莫薇儿之女艾布萝西雅
Amplifier Defender	增幅器守护者
Anacuacotli, Death's Worship	绿齿加洛德
Ancestral Spirit	先祖之灵
Ancient Archer	远古骨弓手
Ancient Architect	古代建筑师
Ancient Bonestalker	远古遗骸
Ancient Combatant	古代斗士
Ancient Construct	远古创造物
Ancient Contender	古代挑战者
Ancient Convict	远古囚徒
Ancient Dead	远古幽灵
Ancient Devourer	远古吞噬者
Ancient Hero	远古英雄
Ancient Phantasm	远古幻灵
Ancient Sculptor	古代雕塑家
Ancient Sentry Apparatus	远古安保装置
Ancient Spearman	上古锋矛
Ancient Suffering	远古冤魂
Ancient Worker	远古工人
Ancient Wraith	远古恶灵
Angered Ancestor	愤怒的祖先
Angered Remains	愤怒骨灵
Angler Maw	垂钓巨口
Animated Axe	幻灵之斧
Animated Glacier	幻化冰川
Animated Guardian	幻灵守卫
Animated Reef	幻化珊瑚
Animated Staff	幻灵之杖
Animated Stone	幻化魔像
Animated Sword	幻灵之剑
Animated Weapon	幻灵武器
AnimatedWeapon	幻化武器
Ankhona, Runner of the Hollow	虚空行者安阔纳
Anomaly	奇异者
Antalie Napora	安塔莉
Antonio Bravadi	安东尼奥
Apex Monstrosity	至尊魔怪
Apex Sentinel	巅峰近卫
Ara, Sister of Light	光明姐妹娥拉
Arachnid Familiar	蛛形御灵
Arachnoxia	黑寡妇
Arakaali's Acolyte	阿拉卡力的侍僧
Arakaali's Creation	阿拉卡力的幼崽
Arakaali's Daughter	阿拉卡力的女儿
Arakaali's Gift	阿拉卡力的礼物
Arakaali's Horror	阿拉卡力的恐怖
Arakaali's Monstrosity	阿拉卡力的畸形
Arakaali, Spinner of Shadows	暗影织网者阿拉卡力
Arc Tower	电弧之塔
Arcane Anchor	奥术之锚
Arch-Druid of the Broken Circle	裂环大祭司
Archaic Construct	远古之遗
Archbishop Geofri the Abashed	造谣者大主教吉尔菲
Archer Statue	弦影岩灵
Arctic Breath Skull	极地吐息之颅
Arctic Golem	极寒魔像
Arctic Wolf	冰霜巨狼
Arduk, Spreader of Rot	腐化传播者亚达克
Arena Champion	竞技场勇士
Arena Master	竞技场大师
Argient	亚吉恩特
Argus	阿格斯
Aria Vindicia	审魂者艾莉亚
Armala, the Widow	寡妇制造者阿玛拉
Armios Bell	阿密欧斯
Armour Cruncher	毁甲巨兽
Arranged Anatomy	裂脏骨刃
Arsonist	纵火狂
Arteth, Selenia's Herald	赛琳娜的信徒阿特斯
Artless Assassin	拙劣刺客
Arwyn, the Houndmaster	兽猎大师阿尔文
Ascended Sentinel of Absolution	飞升赦罪哨卫
Ascended Sentinel of Dominance	飞升统御哨卫
Ash Harvester	镰刀尸骨
Ash Lessard	灰烬莱萨德
Ash Prophet	烈火咒师
Ashblessed Warden	灰祝守卫
Ashen Buccaneer	冥语海盗
Aspect of Annihilation	湮灭之回响
Aspect of Destruction	覆灭之回响
Aspect of Fury	狂乱之回响
Aspect of Glory	荣耀化身
Aspect of Grace	优雅化身
Aspect of Might	力量化身
Aspect of Rage	愤怒之回响
Aspect of Ruination	毁灭之回响
Aspect of Simi	希密的幻象
Aspect of Violence	力量之回响
Asphyxia	海礁之主
Assault Ribbon	突袭者缎带
Astral Instrument	星界器具
Astral Lich	星界巫妖
Astral Warden	星界守卫
Ataxia, Forged in the Fissure	裂隙之铸阿塔西亚
Atlas Militia	异界兵勇
Atmohua, Architect of Iron	阿特莫瓦，钢铁建筑师
Atziri's Chosen	阿兹里的爱将
Atziri's Devoted	阿兹里的信徒
Atziri's Pride	阿兹里之傲
Atziri, Queen of the Vaal	瓦尔女王阿兹里
Augmented Bloodworm	强能血虫
Augmented Dead	强化死者
Augmented Grappler	强化捕捉者
Augmented Hatchling	强核幼蛛
Augmented Synthete	强化的融合体
Augustina Solaria	迎阳者奥古丝汀娜
Aukuna, the Black Sekhema	奥库娜，漆黑丝克玛
Aul, the Crystal King	水晶之王奥尔
Aulen Greychain	巨力奥伦
Aurate Archer	光耀之弦
Aurate Warrior	光耀斗士
Aureate Gargoyle	金光石像鬼
Aureate Guardian	金光守卫
Aurelio Voidsinger	哈根缇奥
Auric Champion	圣洁斗士
Auric Colossus	圣洁巨神兵
Auric Lion	华丽狮像
Aurid Synthete	酸试融合体
Auriot	奥利欧特
Auto-Enforcer	自动执行者
Autonomir, Reaver of Drones	傀儡掠夺者奥托诺米尔
Autumnal Archer	迟暮射手
Avalanche Golem	雪崩魔像
Avalanche Rider	雪崩骑士
Avarius, Reassembled	重塑之阿瓦留斯
Avatar of Apocalypse	启示之象
Avatar of Ash	余烬之象
Avatar of Pain	苦痛之象
Avatar of Rot	腐朽之灵
Avatar of Silence	沉默之象
Avatar of Thunder	雷之化身
Avatar of Undoing	无用之角
Avatar of Winter	寒冬之象
Avatar of the Forge	造物之象
Avatar of the Goat	圣羊化身
Avatar of the Hellion	地狱犬传奇
Avatar of the Huntress	女猎手化身
Avatar of the Skies	天空之象
Avatar of the Snake	巨蛇传奇
Avatar of the Tempest	暴风之征兆
Avian Clot	丛林黏喉鸟
Avian Retch	丛林反刍鸟
Awakened	觉醒腐尸
Awoken Giant	觉醒巨人
Axehorn, Earth Flattener	锤地者亚科斯霍恩
Axiom Frostguard	冰霜狱卫
Axiom Thunderguard	雷电狱卫
Azcapa, Architect of the Guild	阿兹卡帕，公会建筑师
Azmeri Ancestor	阿兹莫里先人
Azure Ape	苍蓝之猿
Azure Assassin	碧蓝刺客
Azure Shrieker	碧蓝尖啸者
Azure Wraith	碧蓝恶灵
Azurite Ant	蓝晶矿蚁
Azurite Tower	蓝晶之塔
Azurite Turret	蓝晶炮塔
Azurite Widow	蓝晶寡妇蛛
Backbreaker	背摔力士
Balah, Duke	公爵巴拉哈
Ball Lightning Trap	天雷之珠陷阱
Balus Stoneskull	石颅贝卢斯
Bameth Cultist	巴曼斯信徒
Bameth, Shifting Darkness	黑暗深渊巴曼斯
Banisher of the Cleansed	净化放逐者
Banner of Action	行动之兆
Banner of Hatred	憎恨旗帜
Banner of Knowledge	知识之兆
Banner of Passion	激情之兆
Baracus Phraxisanct	巴拉库斯·菲拉夏桑特
Baran, The Crusader	圣战者巴兰
Baranite Cleric	追随巴兰的牧师
Baranite Inquisitor	追随巴兰的审判官
Baranite Preacher	追随巴兰的教士
Baranite Purge Knight	追随巴兰的净化骑士
Baranite Sister	追随巴兰的修女
Baranite Templar	追随巴兰的圣堂武僧
Baranite Thaumaturge	追随巴兰的奇术师
Barb Serpent	棘刺巨蛇
Barkhul	巴尔克霍
Barrow Ape	遗冢狂猿
Barthol, the Corruptor	巴索尔, 腐化之光
Barthol, the Pure	巴索尔, 纯净之光
Batoor, of the Afarud	巴图尔，阿法鲁德一族
Battlecharger	狂战者
Bazur	巴萨罗斯
Beacon of Inevitability	必胜的灯塔
Bear Acolyte	熊心盗贼
Bearded Bolter	长须电术士
Bearded Devil	长须羊人
Bearded Shaman	长须术师
Bearded Skycaller	羊人唤空者
Beast of the Pits	地底巨兽
Beheader Ataguchu	刽子手阿塔古楚
Beidat, Archangel of Death	死亡天使贝达特
Belcer, the Pirate Lord	海盗之主贝尔瑟
Berrots, The Breaker	破坏者贝罗特斯
Bestial Maw	狂野裂齿兽
Bestial Spirit	虎之灵
Billowing Totem	巨浪图腾
Bin'aia, Crimson Rain	绯红之雨宾妮雅
Birthed Ursa	分娩之爪
Bitter Deceiver	苦寒诈欺者
Black Death	灾疫之兆
Black Death, Pain Unending	痛苦征服者莫德雷
Black Mórrigan	黑羽之莫丽根
Black Scorpion	黑蝎
Black Scythe Arbalist	黑镰劲弩
Black Scythe Mercenary	黑镰佣兵
Blackbark Demolisher	黑皮破坏者
Blackblooded Blisterboil	黑血脓疱兽
Blackblooded Cretin	黑血蠢物
Blackblooded Proboscite	黑血长吻兽
Blackblooded Tarhulk	黑血焦油巨兽
Blackguard Arcmage	乌旗守卫雷使
Blackguard Avenger	乌旗守卫复仇者
Blackguard Chaplain	乌旗守卫牧师
Blackguard Elite	乌旗守卫精英
Blackguard Enforcer	暴怒乌旗守卫
Blackguard Firemage	乌旗守卫炎使
Blackguard Interrogator	酷刑乌旗守卫
Blackguard Jaeger	乌旗守卫猎手
Blackguard Mage	乌旗守卫法师
Blackguard Scout	乌旗守卫哨兵
Blackguard Scout Commander	乌旗守卫哨兵指挥官
Blackguard Soldier	乌旗守卫士兵
Blackguard Spectre	幽灵乌旗守卫
Blackguard Stalker	秘卫
Blackguard Stormmage	乌旗守卫风暴使
Blackguard Tempest	乌旗守卫之雷
Blackguard of Hatred	憎恨乌旗守卫
Blackguard of Wrath	愤怒乌旗守卫
Blackhowl, Prime Stalker	黑吼，至尊潜踪者
Blackwater	暗水
Blade Blossom	飞刃盛开
Bladeback Guardian	锋背
Bladetooth	刃牙
Blasphemer	亵渎者
Blast Rain Trap	爆裂箭雨陷阱
Bleached Coconut Crab	苍白椰子蟹
Bleached Crawler	白化巨蟹
Bleached Crustacean	苍白巨蟹
Bleached Horror	苍白恐惧
Bleached Kelp Crab	苍白海蟹
Bleached Spider Crab	苍白蜘蛛蟹
Bleached Spray Crab	苍白喷蟹
Bleak Aspirant	苍白斗士
Bleak Vicar	苍白教士
Blessed Sister	神佑之女
Blight Herald	菌潮信使
Blight Lurcher	菌潮潜行者
Blightblade	瘟疫之刃
Blighted Afarud Bladedancer	菌潮阿法鲁德刃舞者
Blighted Afarud Commander	菌潮阿法鲁德指挥官
Blighted Afarud Shieldbearer	菌潮阿法鲁德擎盾者
Blighted Ancient Archer	菌潮远古骨弓手
Blighted Arachnid	菌潮异蛛
Blighted Arcmage	菌潮大法师
Blighted Assemblage	菌潮会众
Blighted Beast	菌潮魔物
Blighted Blood Ape	菌潮血面狂猿
Blighted Bone Rhoa	菌潮枯骨恐喙鸟
Blighted Bonestalker	菌潮猎骨者
Blighted Bramble Cobra	菌潮荆棘眼镜蛇
Blighted Brine	菌潮惊海
Blighted Brute	菌潮巨兽
Blighted Bullock	菌潮惊牛
Blighted Burned Hellion	菌潮燃烧地狱犬
Blighted Cannibal	菌潮食人族
Blighted Carnage Ape	菌潮冷血狂猿
Blighted Cave Arach	菌潮洞穴蛛灵
Blighted Chieftain	菌潮酋长
Blighted Cinder Elemental	菌潮炽炎魔像
Blighted Colossal	菌潮巨像
Blighted Condemned	菌潮定罪者
Blighted Corpse-Knit Beetle	菌潮缝尸甲虫
Blighted Cultist	菌潮信徒
Blighted Dead	菌潮腐尸
Blighted Deadeye	菌潮锐眼
Blighted Devil	菌潮恶魔
Blighted Devotee	菌潮皈依者
Blighted Dreadwheel	菌潮惊惧之轮
Blighted Egg Sac	菌潮卵袋
Blighted Elite	菌潮精英
Blighted Evangelist	菌潮布道者
Blighted Experimenter	菌潮实验者
Blighted Fiend	菌潮邪魔
Blighted Fire	菌潮之火
Blighted Fire-eater	菌潮吞火者
Blighted Fire-raiser	菌潮炎咒师
Blighted Fowl	菌潮飞禽
Blighted Freak	菌潮怪胎
Blighted Frenzyhound	菌潮狂怒犬
Blighted Frostwing	菌潮冰霜之翼
Blighted Frozen Titan	菌潮冰霜泰坦
Blighted Gladiator	菌潮角斗士
Blighted Goatman	菌潮羊人
Blighted Goliath	菌潮巨人
Blighted Great Rhoa	菌潮巨型恐喙鸟
Blighted Guardian	菌潮守卫者
Blighted Hatchling	菌潮幼蛛
Blighted Hellion	菌潮地狱犬
Blighted Highwayman	菌潮壮硕路霸
Blighted Hound	菌潮猎犬
Blighted Icy Manifestation	菌潮冰霜元素
Blighted Impaler	菌潮穿刺者
Blighted Incinerator	菌潮焚化者
Blighted Initiate	菌潮新兵
Blighted Ink Spinner	菌潮喷墨巨蛛
Blighted Justicar	菌潮执法官
Blighted Lanternbearer	菌潮持灯者
Blighted Larva	菌潮孵化者
Blighted Leaping Spider	菌潮跃影巨蛛
Blighted Madman	菌潮狂人
Blighted Maelström	菌潮魔暴
Blighted Mage	菌潮法师
Blighted Martyr	菌潮殉道者
Blighted Miner	菌潮矿工
Blighted Miscreation	菌潮古灵实验者
Blighted Murk Runner	菌潮阴暗恐喙鸟
Blighted Necromancer	菌潮死灵法师
Blighted Outcast	菌潮放逐者
Blighted Pelter	菌潮投掷者
Blighted Pest	菌潮害虫
Blighted Petrel	菌潮海燕
Blighted Pitbull	菌潮斗士
Blighted Punisher	菌潮惩戒者
Blighted Rattler	菌潮骨灵
Blighted Regurgitator	菌潮反刍者
Blighted Relic	菌潮圣物
Blighted Rhoa Scavenger	菌潮食尸恐喙鸟
Blighted Risen	菌潮复生者
Blighted Rumbler	菌潮震裂魔像
Blighted Scout	菌潮斥候
Blighted Serpent	菌潮巨蛇
Blighted Shaman	菌潮萨满
Blighted Shard	菌潮碎片
Blighted Shield Crab	菌潮护盾蟹
Blighted Shrieker	菌潮尖啸者
Blighted Sister	菌潮雪吟者
Blighted Sniper	菌潮狙击手
Blighted Spawn	菌潮幼体
Blighted Spider Crab	菌潮蜘蛛蟹
Blighted Spine Construct	菌潮刺针创造物
Blighted Spore	菌潮孢子
Blighted Spray Crab	菌潮喷水蟹
Blighted Stalker	菌潮潜踪者
Blighted Stone Crab	菌潮石肌蟹
Blighted Swarmer	菌潮集群
Blighted Tangle	菌潮纠缠
Blighted Tarantula	菌潮毛蛛
Blighted Thug	菌潮恶徒
Blighted Thundercaller	菌潮唤雷者
Blighted Tidal Crab	菌潮汐声蟹
Blighted Undying	菌潮不朽者
Blighted Viper	菌潮蝰蛇
Blighted Virulent Spider	菌潮致命巨蛛
Blighted Ward	菌潮典狱长
Blighted Wolf Alpha	菌潮头狼
Blighted Zealot	菌潮狂热者
Blighted Zombie Rhoa	菌潮腐败恐喙
Blightraise	坏灭
Blind Watcher	盲眼守望者
Blinkflame	海滨之炎
Blistered Arach	火囊蜘蛛
Bloated Crewman	浮肿船员
Bloated Meatsack	肿胀肉囊
Bloated Monstrosity	浮肿巨兽
Blood Advocate	鲜血拥护者
Blood Ape	血面狂猿
Blood Apex	鲜血金字塔
Blood Chieftain	血面酋长
Blood Construct	鲜血构造体
Blood Demon	血魔
Blood Elemental	血灵
Blood Morpher	化血之灵
Blood Priest	鲜血骨牧
Blood Progenitor	巨猿血祖
Blood Raven	血乌鸦
Blood Sister	血溅公主
Blood Stasis 	冷血之灵
Blood Swarm	嗜血虫群
Blood Vortex	红之灵旋
Blood Worm	血虫
Blood Zealot	鲜血狂热者
Blood of Bameth	巴曼斯之血
Blood of Haast	哈斯特之血
Bloodback Hatchling	血背幼蛛
Bloodblessed Conqueror	血祝征服者
Bloodbound Warrior	血缚勇士
Blooddrinker	饮血之灵
Bloodsoaked Executioner	沐血处刑者
Bloodsoaked Fallen	红之堕灵
Bloodsoaked Vanguard	红之先锋
Bloodstained Archer	染血弓手
Bloodstained Conjuror	红痕咒师
Bloodstained Fallen	红痕堕灵
Bloodstained Vanguard	红痕先锋
Bloodstained Warrior	染血战士
Bloodstorm	血风暴
Bloodtainter Arachnid	血秽异蛛
Bloodwing's Raven	血翼瑞雯
Bloodworm	血虫
Bloody Burrower	血腥腐虫
Blue Frog	蓝蛙
Bluntslag	熔炎徽记
Boar Acolyte	豪猪盗贼
Boiled Dead	沸者遗骨
Boiling Ambusher	烈火伏击者
Boiling Strider	沸腾之灵
Boka	波卡
Bolt Brownfur	棕背博尔特
Bolt Brownfur, Earth Churner	大地流放者棕胡子
Bone Archer	骨弓手
Bone Bird	骸骨恐喙鸟
Bone Chewer	啄骨者
Bone Cruncher	碎骨兽
Bone Feeder	食骨者
Bone Husk	骨壳
Bone Rhoa	枯骨恐喙鸟
Bone Scavenger	食腐骨喙
Bone Stalker	骨之史杜克
Bone Warden	灵骸守卫
Bonechomp	碎骨者
Bonestilts	崩骨之王
Bonewarped Archer	骨覆射手
Bonewarped Warrior	骨覆战士
Borboss the Bruiser	重拳波波斯
Boring	谋聊
Boss Daemon	恶魔首领
Boulderback	巨石牛魔像
Bound Flame	无界之炎
Bound Ice	无界之冰
Bound Phantasm	束缚幻灵
Bound Reaver	跃夺者
Bound Seeker	跃寻者
Bound Storm	无界之风
Bramble Burrower	荆棘腐虫
Bramble Cobra	丛林眼镜蛇
Bramblemist	迷踪之牙
Braom, the First Experiment	一号实验品布隆
Bravalo	布拉瓦罗
Breaker Toruul	破裂者托雷尔
Brin Barius	布林·拜琉斯
Brine Princess	惊海公主
Brine Vassal	章鱼哥
Brinecrack	海王侍从奇汀克拉克
Brinerot Corsair	布琳洛特海盗
Brinerot Harpooner	布琳洛特鱼叉手
Brinerot Raider	布琳洛特扫荡者
Brinerot Soothsayer	布琳洛特慰言者
Brinerot Stormhand	布琳洛特风暴手
Brinerot Whaler	布琳洛特捕鲸人
Brinesoul Crustacean	海魂巨蟹
Brinespawn	王卫
Bringer of Blood	饮血者
Bringer of Souls	葬魂者
Brittle Archer	脆弱的骨弓
Brittle Arsonist	枯骨之炎
Brittle Bandit	脆弱的土匪
Brittle Bleeder	嗜血枯骨
Brittle Born-again	易碎骨弓
Brittle Chillcaller	碎裂唤霜者
Brittle Cleric	圣徒遗骨
Brittle Cogwork	脆弱神机
Brittle Corsair	海盗遗骨
Brittle Farmer	脆弱的农夫
Brittle Fencer	岩灵斗者
Brittle Flametosser	碎裂喷炎者
Brittle Gladiator	角斗士残骨
Brittle Ice	寒冰残骨
Brittle Longshoreman	搬运工遗骨
Brittle Lookout	魔侍射手
Brittle Mage	脆弱的骨术师
Brittle Maul Statue	重锤岩灵
Brittle Miner	暴躁的矿工
Brittle Poacher	盗猎者残骨
Brittle Shard	冰结残骨
Brittle Stormtouched	碎裂风暴使者
Brittle Thief	盗贼残骨
Brood Child	初生海妖
Brood Larva	邪口之子
Brood Princess	海虫之母
Brood Pup	海虫幼崽
Brooding Tarantula	毛蛛之母
Broodling	邪口幼体
Broodspawn Parasite	体外伏寄虫
Brush Viper	迅影之牙
Brutal Incarcerator	残虐看守者
Brutus Displaced	流离失所的布鲁特斯
Brutus, Lord Incarcerator	典狱长布鲁特斯
Bubbling Gold	冒泡黄金
Bubbling Wave	起泡白浪
Bulbous Growth	茁壮球根
Bundle of Woe	灾祸骨怪
Buried Tarantula	葬魂之母
Burned Miscreation	古灵实验者:烈火
Burning Bowman	烈焰骨弓手
Burning Ember	燃烧余烬
Burning Essence	燃烧精华
Burning Faith	燃烧信仰
Burning Follower	燃烧追随者
Burning Portal	烈炎之门
Burning Totem	图腾:暴炎
Burnt Claimant	烧毁告发者
Burrower	地穴掘者
Burtok, Conjurer of Bones	骨法师伯托克
Cairn Annihilator	灭灵创造物
Calaf, Headstaver	裂颅者卡拉夫
Caldera Ravager	火山肆虐者
Calderus	卡拉德瑞斯
Caliga, Imperatrix	大将卡莉嘉
Callow Sniper	丧心狙击手
Callow Thug	丧心恶徒
Calxipher	卡尔赛佛
Cameria the Coldblooded	冷血的卡美利亚
Camouflaged Tuatara	变色巨蜥
Cannibal	食人族
Cannibal Fire-breather	食人族喷火者
Cannibal Fire-eater	食人族拥护者
Cannibal's Devoted	食人族的信徒
Captain Arteri	阿特力队长
Captain Aurelianus	奥瑞莱恩斯队长
Captain Clayborne, The Accursed	被诅咒的克莱奔船长
Captain Fairgraves	费尔船长
Captain Pollution	腐朽之灵
Captain Tanner Lightfoot	幽足坦纳尔队长
Captain of the Damned	受诅队长
Captainsbane	船长灾星
Captive Agent	俘虏
Captive Devourer	战俘吞噬者
Cardinal Sanctus Vox	圣沃克斯大主教
Carius, the Unnatural	超群的卡瑞斯
Carnage	血祸
Carnage Ape	冷血狂猿
Carnage Chieftain	冷血酋长
Carnage Pillar	杀戮之柱
Carrion Burrower	大食腐虫
Carrion Golem	腐化魔像
Carrion Minion	食腐仔虫
Carrion Queen	食腐虫后
Carrion Raider	迅捷食腐虫
Carrion Swarmer	食腐虫
Carrion Wasp	腐化黄蜂
Catarina, Master of Undeath	亡灵大师卡塔莉娜
Cato, Defiler of Light	卡托, 亵渎之光
Cato, Scholar of Light	卡托, 理性之光
Cauldron	大锅汤
Cauldron Zombie	大块头魔卫
Caustic Demon	腐化魔
Caustic Snake	腐蚀毒蛇
Cava, Artist of Pain	苦痛艺者卡瓦
Cave Arach	洞穴蛛灵
Cave Beast	洞穴兽
Cave Crab	洞穴蟹
Cave Crustacean	洞穴甲蟹
Cave Skitterer	洞穴沙蛛
Cave Weta	洞穴沙螽
Cavern Drifter	洞穴之流
Cavern Strider	洞穴疾行者
Cavestalker	墓穴行者
Ceaseless Flesh	无尽血肉
Cell Crawler	牢房爬行者
Cemetery Creeper	墓地爬行者
Ch'aska, Maker of Rain	雨季之主查斯卡
Champion of Frost	冰霜霸主
Champion of the Feast	盛宴斗士
Champion of the Hollows	空洞勇士
Changeling	变化灵
Chaos Caller	混沌呼唤者
Chaos Disciple	混沌使徒
Chaos Fanatic	混沌虔信者
Chaos Fragment	混沌碎片
Chaos Golem	混沌魔像
Chaos Guardian	混沌战士
Chaos Sentinel	混沌守卫
Chaotic Rollem	混沌之岩
Charged Engineer	充能工程师
Charged Shrieker	充能尖啸者
Charging Bull	斗牛
Charging Corsair	冲锋怨灵
Charging Totem	充能图腾
Charmed Buccaneer	着魔的海盗
Charmed Charger	魅惑恐喙鸟
Charmed Cobra	魅惑眼镜蛇
Charmed Spitter	魅惑沙蟹
Charred Beast	焦痕兽
Charred Skeleton	焦炎骸骨
Charred Totem	焦土图腾
Chatters	寒霜之语
Chayula's Ideal	夏乌拉的理想
Chayula's Perfected	夏乌拉的完美
Chayula, Who Dreamt	逐梦者‧夏乌拉
Chest	箱子
Child of Lunaris	月影之子
Chilling Hellion	寒风地狱犬
Chilling Portal	冰霜之门
Chilling Skitterbot	冰冷的飞掠者
Chilling Totem	图腾:寒霜
Chilling Tower Mk I	冰霜之塔 I 型
Chilling Tower Mk II	冰霜之塔 II 型
Chilling Tower Mk III	冰霜之塔 III 型
Chimeric Croaker	妄想宝石蛙
Cholotl, Architect of the War	查罗特，战争建筑师
Chosen Loyal	亲选死士
Chromatic Gargoyle	幻色石像鬼
Chrome-infused Chimeral	融铬龙蜥
Chrome-infused Croaker	融铬宝石蛙
Chrome-infused Goliath	触铬巨人
Chrome-touched Chimeral	触铬龙蜥
Chrome-touched Croaker	触铬宝石蛙
Chrome-touched Goliath	触铬巨人
Chrometouched Gargoyle	异色石像鬼
Churning Titan	翻滚石像
Ciergan, Shadow Alchemist	暗影炼金师赛尔甘
Cinder Bones	焚烬枯骨
Cinder Claimant	煤渣告发者
Cinder Elemental	炽炎魔像
Cinder Servant	煤渣服侍
Cintiq, the Inescapable	索命者辛提库
Citaqualotl, Architect of the Swarm	奇塔夸雷特，虫群建筑师
Clattering Bones	叮当枯骨
Clattering Experiment	锵锵实验体
Cleansing Guardian	净化守卫
Clearwater Strider	净水元素
Cleric of the Broken Circle	裂环祭司
Clobberclaw	猛爪
Clockwork Crawler	机械爬行者
Clockwork Sentry	机械哨兵
Clone	复制之体
Cloud Retch	毒云
Clutch Queen	龙蜥之后
Coagulated Elemental	凝结血灵
Coconut Crab	椰子蟹
Cogwork Projection	投掷神机
Cold Relic	冰霜遗物
Collector	收集者
Colossal Automaton	巨神兵
Colossal Blood Fallen	巨型鲜血堕灵
Colossal Bonestalker	巨型骸骨斗士
Colossal Lithomancer	巨型石卜师
Colossal Spitter	巨型吐沙蟹
Colossal Vaal Fallen	巨型瓦尔堕灵
Colossus Crusher	巨大羊魔
Commander of Flesh	尸肉指挥官
Common Frog	一般的蛙
Compulsor Octavia Sparkfist	威吓者雷拳奥克塔维亚
Confession Extractor	供认拷问者
Congealed Blood	凝结之血
Congealed Mud	凝结之泥
Coniraya, Shadow of Malice	凶恶之影科尼拉亚
Conjuror of Rot	腐化咒师
Consort of the Depths	深渊配偶
Consuming Arthropod	破灭甲虫
Consuming Bearer	破灭寄养者
Consuming Infester	破灭滋生者
Consuming Kunekune	饕餮硕豕
Consuming Parasite	破灭寄生者
Consuming Phantasm	破灭幽影
Consuming Thrall	破灭奴役
Corpse Stitcher	拼接灵柩
Corpse Thief	盗灵贼
Corpse-Grown Beetle	食尸甲虫
Corpse-Grown Pest	食尸害虫
Corpse-Grown Worm	食尸巨蛆
Corpse-Knit Beetle	缝尸甲虫
Corpsestitch	尸匠
Corrector Draconides	修灵者龙魂
Corrupted Arach	堕魂巨蛛
Corrupted Ashweaver	腐化的烬织者
Corrupted Beast	腐化兽
Corrupted Blackguard	腐化的乌旗守卫
Corrupted Bone Lord	腐化的骸骨领主
Corrupted Bonereaver	腐化的骸骨掠夺者
Corrupted Bonestalker	腐化遗骸
Corrupted Brood Nurse	腐化的育雏者
Corrupted Crawler	腐化的爬虫
Corrupted Daughter	腐化之女
Corrupted Deadeye	腐化的剧毒之矢
Corrupted Elite	腐化精英
Corrupted Experimenter	腐化的实验者
Corrupted Extractor	腐化萃取器
Corrupted Fire Thrower	腐化的火焰投掷者
Corrupted Fireshot	腐化的灼炎之矢
Corrupted Furyfoot Devil	腐化的狂足恶魔
Corrupted Growth	腐化增生
Corrupted Guard	腐化的守卫
Corrupted Guardian of Eternity	腐化的永恒帝国守卫
Corrupted Gull	腐化的反刍鸟
Corrupted Horde	腐化的部族
Corrupted Hound	腐化之牙
Corrupted Iceweaver	腐化的霜织者
Corrupted Incinerator	腐化的永生者
Corrupted Invader	腐化的侵略者
Corrupted Larva	腐化的孵化者
Corrupted Martyr	腐化的狂信者
Corrupted Miscreation	腐化的古灵实验者
Corrupted Python	腐化的毒蛇
Corrupted Rhoa	腐化的恐喙鸟
Corrupted Settler	腐化的居民
Corrupted Skullbearer	腐化虚骸
Corrupted Spawn	腐化的海虫
Corrupted Spider	腐化的巨蛛
Corrupted Spitter	腐化魔蛛
Corrupted Swarmer	腐化的蜂群
Corrupted Tarantula	腐化的毛蛛
Corrupted Thug	腐化的狂徒
Corrupted Undying	腐化的不朽者
Corrupted Undying Worshipper	腐化的不朽信徒
Corrupted Wretch	腐化的卑贱者
Corruptor Eedaiak	腐化者艾达尔克
Crab Champion	螃蟹老大
Crackling Acolyte	荒骨信徒
Crackling Bones	雷霆枯骨
Crackling Essence	电极精华
Crackling Vicar	荒骨教士
Craiceann, First of the Deep	深海初子 克林斯昂
Craicic Bodythief	深海偷尸者
Craicic Cephalis	深海菌群
Craicic Croaker	深海鸣蛙
Craicic Crustacean	深海甲蟹
Craicic Drifter	深海漂流者
Craicic Graveleater	深海食砾兽
Craicic Horror	深海恐惧兽
Craicic Hunter	深海猎手
Craicic Inkskin	深海墨皮者
Craicic Maw	深海裂齿兽
Craicic Predator	深海捕食者
Craicic Reaver	深海收割者
Craicic Rockchewer	深海食盐兽
Craicic Sand Spitter	深海喷砂爪蟹
Craicic Sandspitter	深海喷沙兽
Craicic Sandstrider	深海沙行者
Craicic Savage Crab	深海野蛮巨蟹
Craicic Shelter Crab	深海穴居蟹
Craicic Shield Crab	深海附壳巨蟹
Craicic Spider Crab	深海蜘蛛蟹
Craicic Spiked Crab	深海刺蟹
Craicic Squid	深海墨鱼
Craicic Stilted Crab	深海坚蟹
Craicic Stomper	深海践踏者
Craicic Strangler	深海扼杀者
Craicic Strider Crab	深海潮汐兽
Craicic Swarmer	深海蜂群
Craicic Vassal	深海寄生者
Craicic Watcher	深海守望者
Crashing Brine	溅水之灵
Crashing Wave	溅水白浪
Crawler	地道探路者
Crawling Infestation	匐行者
Crazed Chieftain	疯狂的酋长
Crazed Driver	疯狂驱刑者
Crazed Flamebeast	疯狂的炎兽
Crazed Martyr	狂信者
Crazed Pukeko	癫狂紫水鸡
Creeping Fire	潜伏之炎
Creeping Tangle	恐怖绿影
Cressie, Tamed Behemoth	克雷西，驯服巨兽
Crimson Archbishop	绯红大主教
Crimson Archmage	绯红魔导士
Crimson Ichor	绯红蚀骨者
Crimson Priest	绯红祭司
Crimson Scholar	绯红学者
Crow Keeper	饲鸟人
Cruel Arsonist	残酷纵火狂
Crusher of Gladiators	狂战者
Crushing Mass	巨物
Crustacean Pelter	狙影掷蟹
Crustacean Sniper	狙影沙蟹
Crypt Ambusher	水晶巨蛛
Crypt Arachnid	地穴巨蛛
Crypt Spinner	地雪缠蛛
Crypt Stalker	墓穴之影
Crypt Weaver	深穴巨蛛
Crystal Ice Spires	冰晶之尖
Crystal Phylactery	水晶命匣
Crystal Spire	水晶尖塔
Crystalline Brawler	晶体好斗者
Crystallised Fallen	紫晶堕灵
Crystallised Sentry	紫晶侦察者
Cultist Archer	密教射手
Cultist Brute	密教蛮兵
Cultist Daggerdancer	密教刃舞者
Cultist Warrior	密教战士
Cultist Witch	密教女巫
Curator Miem	馆长密姆
Cursed Captain	诅咒船长
Cursed Fire	诅咒之焰
Cursed Mariner	水手咒灵
Cursed Spawn	诅咒海虫
Daemon	恶魔
Daluatti, Stoneraiser	奥拉乌娜
Damoi Tui	达莫伊
Dancing Dervish	狂舞德尔维希
Dancing Sword	舞动之剑
Dannig	丹宁
Darbel LePage	达贝尔
Daresso, King of Swords	斗剑之王德瑞索
Dario, the Living Void	达瑞尔, 虚空之灵
Dark Marionette	黑暗木偶
Dark Reaper	黑暗死神
Dark Stalker	幽暗潜踪者
Darktongue Risen	禁忌祭者苏醒
Darktongue Servant	禁忌祭者随从
Darktongue Slave	禁忌祭者奴隶
Darktongue Thrall	禁忌祭者跟随者
Daughter of Valako	瓦拉克之女
Dav'nalleous	达夫纳里厄斯
Dawn, Harbinger of Solaris	日耀守卫者-黎明
Deadly Bladedancer	致命剑舞者
Deadly Buccaneer	追魂海盗
Deadly Tarantula	致命毛蛛
Death Bishop	死亡咒师
Death Blossom	死亡绽放
Death Raven	绝望之鸦
Death from Above	致命之蹄
Death's Guide	死亡导师
Deathflutter	覆灭之记
Deathless Buccaneer	丧魂海盗
Deathly Archmage	亡命魔导士
Deathly Vision	亡命之眼
Decayed Skeleton	腐朽魔侍
Decaying Lithomancer	腐烂石卜师
Deep Crustacean	水渊甲蟹
Deep Lunger	幽暗结核怪
Deep Shambler	幽暗蹒跚者
Deep Stalker	深沉之影
Deepcrush Ancient	地心古代种
Defence Construct	防御构造体
Defiled Extractor	污垢抽取者
Defiled Proclamation	巨大的石魔像
Defiler	玷污咒师
Definitely Oak	欧克
Deformed Slave	变形奴隶
Demon Beast	兽魔
Demon Ghast	恐魔
Demon Harpy	鸟魔
Demon Herder	牧魔
Demon Imp	劣魔
Demon of the Drowned	淹溺之魔
Demonic Hellion	魔灵地狱犬
Demonic Martyr	恶魔殉道者
Dena Lorenni	迪娜·洛尼
Depraved Enforcer	堕落执行官
Depraved Justicar	堕落判官
Depraved Monstrosity	堕落巨兽
Depraved Slaver	堕落奴隶
Deranged Slaver	疯狂奴隶
Desecrated Bonestalker	渎灵遗骸
Desecrated Sage	渎灵贤者
Desecrated Saint	漆黑吟唱者
Desecrated Thrall	渎灵奴隶
Desiccated Zombie	干瘪僵尸
Despair Remnant	绝望残骸
Desperate Soul	绝望之魂
Dessicated Maraketh	马拉克斯干尸
Detonation Totem	图腾:爆裂
Devoted Bandit	虔诚盗贼
Devourer	吞噬者
Devout Dead	虔诚逝者
Diabolic Whisperer	恶魔密语者
Diabolist	恶魔咒师
Dialla's Anger	达拉的怒火
Dialla's Hatred	达拉的憎恨
Dialla's Wrath	达拉的怨怼
Diamond Totem	图腾:耀光
Digested Bones	邪秽之骨
Dimachaeri Cassius	双手剑士凯席尔斯
Dire Wolf	恐惧之狼
Dirt Scrabbler	尘垢者
Disabled Spectre	失能幽魂
Disbanded Dead	被遣的逝者
Disciple of Haast	哈斯特狂信者
Disciple of the Sun	烈日门徒
Diseased Arachnid	染病巨蛛
Disgust	恶心
Displaced Loyal	移位之仆
Displaced Scale	移位之鳞
Disruptor	忤逆者
Disturbed Azurite	噬魂蓝晶
Disturbed Fragment	噬魂碎片
Disturbed Geodite	噬魂晶像
Disturbed Magmite	噬魂岩浆体
Disturbed Rock	噬魂岩石
Disturbed Sulphite	噬魂亚硫酸体
Disturbed Vaalite	噬魂瓦尔魔像
Disturbed Voidite	噬魂虚空魔像
Divergent Reflection	分歧反射
Divinia	圣神
Divinitus Oracular	玄妙的命运
Divinitus Profundus	深奥的命运
Docere Incarnatis	唤生之主多瑟雷
Dockhand Wraith	船坞怨灵
Doedre Daemon	恶魔德瑞
Doedre Darktongue	暗语者德瑞
Doedre the Defiler	污浊者德瑞
Doedre the Vile	恶毒者德瑞
Doedre's Animator	德瑞的傀儡
Doedre's Effigy	德瑞的雕像
Doedre's Fanatic	德瑞的盲信者
Doedre's Hatred	德瑞的憎恨
Doedre's Ichor	德瑞的脓水
Doedre's Loyal	德瑞的拥簇者
Doedre's Monolith	德瑞的作品
Doedre's Sight	德瑞之视
Doedre's Suffering	德瑞之苦
Doedre's Torment	德瑞之罪
Doedre's Vitriol	德瑞的刻薄
Doedre, Darksoul	德瑞, 暗灵者
Dominus, Apparition	飞升者多米纳斯
Dominus, Ascendant	奇术之灵神主
Dominus, High Templar	圣宗神主
Doomed Hibernator	灭世眠兽
Double	复生体
Doven Falsetongue	谎言之舌多文
DrTestopus	测试之灵
Draconarius Wilhelm Flamebrand	赤龙之炎威尔翰
Drakhaina, Sentinel of the Sands	沙漠哨卫德拉凯娜
Dread Primate	恐惧狂猿
Dreadmore	惧魔
Dreadwheel	惊惧之轮
Drek, Apex Hunter	权利猎人德里克
Drenched Miscreation	古灵实验者:冰霜
Drifting Eye	不祥之眼
Dripping Dead	浸水腐尸
Droolmaw	垂涎裂齿兽
Droolscar	无穷之痕
Drought-Maddened Rhoa	旱地恐喙鸟
Drowned	浮灵
Drowned Champion	浮灵拥护者
Drowned Crawler	溺亡爬行者
Drowned Crew	肿胀船员
Drowned Crewman	溺亡船员
Drox, The Warlord	督军狄洛克斯
Druid of the Broken Circle	裂环祭司
Druidic Alchemist	德鲁伊炼金师
Druidic Dire Familiar	掘出的老鼠
Druidic Familiar	掘出的幼鼠
Dune Hellion	沙丘地狱犬
Dune Titan	沙丘泰坦
Dune Warrior	沙丘战士
Dusk Horror	暮色尤惧
Dusk, Harbinger of Lunaris	月影守卫者-暮色
Dust Scrabbler	拨尘者
Eater of Souls	食魂者
Eber's Colossus	余烬巨像
Eber, the Plaguemaw	疫病大嘴兽希伯
Echo of Daresso	德瑞索之回音
Echo of Doedre	德瑞之回音
Echo of Maligaro	马雷格罗之回音
Echo of Shavronne	薛朗之回音
Echo of the Vaal	瓦尔之回音
Echo of the Verdant	自然之回音
Eden, Blightspeaker	菌潮之音伊登
Edryd, the Second Seer	第二先知埃德睿德
Effigy of Artifice	巧匠塑像
Effigy of Barbarism	野蛮塑像
Effigy of Bitter Cold	苦寒塑像
Effigy of Constriction	压迫塑像
Effigy of Death	死亡塑像
Effigy of Effluent	毒液塑像
Effigy of Ensnarement	诱捕塑像
Effigy of Fear	恐惧塑像
Effigy of Fiery Undeath	浴火不死塑像
Effigy of Grit	砂砾塑像
Effigy of Ire	愤怒塑像
Effigy of Iridescence	炫彩塑像
Effigy of Menace	威胁塑像
Effigy of Peril	危险塑像
Effigy of Revulsion	憎恶塑像
Effigy of Venom	烈毒塑像
Effigy of Virulent Undeath	剧毒不死塑像
Effigy of Vulcanism	火山塑像
Effigy of Whirling Undeath	回旋不死塑像
Effigy of Wintry Undeath	凛冽不死塑像
Effigy of the Buccaneer	海盗塑像
Effigy of the Chieftain	酋长塑像
Effigy of the Depths	黑渊塑像
Effigy of the Devourer	吞噬者塑像
Effigy of the Imperium	主宰塑像
Effigy of the Lunar Warrior	月之战士塑像
Effigy of the Slavemaster	奴隶主塑像
Effigy of the Storm	风暴塑像
Effigy of the Wilderness	荒野塑像
Effigy of the Wretched	悲运塑像
Egg Sac	卵袋
Einhar, Beastmaster	伊恩哈尔，魔兽大师
Einhar, Exilehunter	伊恩哈尔，流放者猎手
El'Abin, Bloodeater	嗜血者伊兰雅本
Elder Devourer	巨灵吞噬者
Elder-Blessed Abberation	裂界之仆 畸变者
Elder-Blessed Acolyte	裂界之仆  侍僧
Elder-Blessed Arcmage	裂界之仆 雷使
Elder-Blessed Brute	裂界之仆 布鲁特
Elder-Blessed Cobra	裂界之仆 眼镜蛇
Elder-Blessed Goatman	裂界之仆 羊人
Elder-Blessed Hellion	裂界之仆 地狱犬
Elder-Blessed Highwayman	裂界之仆 守路者
Elder-Blessed Miscreation	裂界之仆 古灵实验者
Elder-Blessed Retch	裂界之仆 反刍鸟
Elder-Blessed Rhoa	裂界之仆 恐喙鸟
Elder-Blessed Scout	裂界之仆 哨兵
Elder-Blessed Torturer	裂界之仆 刑罚者
Eldritch Eye	古灵之目
Eldritch Spawn	裂界之口
EleReflectopus	元素反弹之灵
Electric Executor	电刑刽子手
Elida Blisterclaw	利爪艾利达
Elite Bodyguard	精锐保镖
Elite Mercenary	雇佣精英
Elreon	艾尔雷恩
Elusive Twin	双生伊露斯弗
Ember Auto-Scout	灰烬斥候
Ember Claimant	余烬告发者
Embers of the Past	岁月余烬
Embezzler's Offer	盗者之赐
Embezzler's Own	盗者之拥
Emperor Radiant	帝王之兆
Empowering Tower Mk I	赋能之塔 I 型
Empowering Tower Mk II	赋能之塔 II 型
Empowering Tower Mk III	赋能之塔 III 型
Endless Drought	无尽之旱
Endless Hazard	无尽之危
Endless Pain	无尽之伤
Endless Sting	无尽之刺
Endurance Totem	图腾:聚力
Energised Phantasm	源能幽魂
Energy Aberration	能量腐尸
Energy Locus	精华核心
Engorged Plague Rat	狼吞虎咽的瘟疫鼠
Enhanced Vaal Automaton	强化的瓦尔神兵
Enhanced Vaal Fallen	强大的瓦尔堕灵
Enlightened Vicar	灵迹教士
Enraged Kunekune	暴怒硕豕
Enraptured Arachnid	激进巨蛛
Enraptured Beast	狂野巨兽
Enraptured Crab	狂暴巨蟹
Enraptured Hellion	狂野地狱犬
Enslaved Geist	囚灵
Enslaved Hellion	被奴役的地狱犬
Enslaved Spirit	囚魂
Enterprising Bandit	激进的盗贼
Enthralled Dire Wolf	被奴役的恐惧之狼
Enthralled Enforcer	严酷执行官
Enticer of Rot	冥缶之女
Entity of the Void	虚空具象
Entombing Warden	埋葬守卫
Eoin Greyfur	灰发艾欧恩
Ephij, Crackling Sky	破碎虚空艾菲吉
Ephrexis, Blight Strider	菌潮行者艾菲克西斯
Erebix, Light's Bane	光明克星阿尔碧斯
Erosive Rubble	碎砾之岩
Ersi, Mother of Thorns	荆棘之母厄稀
Erythrophagia	嗜血猩红
Escaped Prototype	逃逸的原型
Escaped Revenant	苟活遗民
Escaped Rhex	苟活凶鸟
Esh, Forked Thought	异念‧艾许
Essence Spirit	精华之灵
Essence Tarantula	精华蛛母
Estazunti, Architect of the Vault	埃斯塔祖提，宝库建筑师
Eternal Chest	永恒宝箱
Eternal Empire Banner	永恒帝国旗帜
Eternal Reanimator	永恒再生师
Eternal Regret	永恒悔恨
Eternal Servant	永恒服侍
Eternal War Hoard	永恒战争秘术箱
Eternal Woe	永恒魔侍
Ethereal Captain	虚空队长
Ethereal Knives Trap	虚空匕首陷阱
Ethereal Legionnaire	虚空军团士兵
Ethereal Officer	虚空长官
Ethereal Soldier	虚空士兵
Evocata Apocalyptica	启示之雷依芙坎妲
Exartze, the Woven Stone	交织巨岩艾克萨兹
Excellis Aurafix	雷霆之使
Executioner Bloodwing	血翼处刑者
Exodos, the Lich Hunter	巫妖猎人艾克索多斯
Exotic Chimeral	异域奇美拉
Expanding Explodable Death Zone	正在膨胀的易爆死亡区
Experimented Dead	实验之体
Explosive Abberath's Elite	易爆的艾贝拉斯的精英
Explosive Crawler	爆破食腐虫
Explosive Goatman	易爆的羊人
Explosive Horror	爆破恐腐虫
Explosive Toad	邪爆蟾蜍
Eye Hatchery	生眼者
Eye of Bameth	恶眼巴麦思
Eye of Tzteosh	提耶须之眼
Eyeless Watcher	无目守望者
Eyepecker	扎眼者
Fairgraves' Corsair	费尔的手下
Fairgraves' Crewman	费尔的船员
Fairgraves' Purser	费尔的掠夺者
Fairgraves, Never Dying	超越死亡的费尔
Fallen Azmeri	阿兹莫里堕灵
Fallen Horror	堕落之灵
Fanatic of Ephij	艾菲吉崇信者
Fanatic of the Broken Circle	裂环狂徒
Farric Ape	大地巨猿
Farric Attack Hound	大地侵略猎犬
Farric Beast	大地野生兽
Farric Bleeter	大地之须
Farric Brute	大地残灵
Farric Bull	大地之牛
Farric Cerberon	大地赛博猎犬
Farric Charger	大地冲击者
Farric Chieftain	大地酋长
Farric Devil	大地恶魔
Farric Dismemberer	大地肢解者
Farric Ember Hellion	大地珀光地狱犬
Farric Ember Hound	大地余烬猎犬
Farric Flame Hellion	大地烈炎地狱犬
Farric Flame Hellion Alpha	大地烈炎地狱巨犬
Farric Flamespitting Hellion	大地喷炎地狱犬
Farric Fleshrender	大地食肉兽
Farric Follower	大地追随者
Farric Frost Hellion	大地冰霜地狱犬
Farric Frost Hellion Alpha	大地冰霜地狱巨犬
Farric Frostspewing Hellion	大地吐霜地狱犬
Farric Fury	大地狂怒兽
Farric Gargantuan	大地野兽
Farric Goatman	大地羊人
Farric Goliath	大地针背兽
Farric Hound Alpha	大地巨型猎犬
Farric Howler	大地哮灵
Farric Lumberer	大地栖木兽
Farric Lynx	大地猞猁
Farric Lynx Alpha	大地巨型猞猁
Farric Magma Hound	大地熔岩猎犬
Farric Monkey	大地之猴
Farric Packhound	大地群居猎犬
Farric Pit Hound	大地深邃猎犬
Farric Pouncer	大地强袭虎
Farric Reaver	大地掠夺者
Farric Satyr	大地萨特
Farric Shredder	大地破坏者
Farric Simian	大地猿猴
Farric Spikeback	大地刺背兽
Farric Taurus	大地石肌牛
Farric Thornback	大地强刺兽
Farric Tiger	大地之虎
Farric Tiger Alpha	大地巨虎
Farric Tracker	大地追迹猎犬
Farric Ursa	大地巨熊
Farric Wolf	大地之狼
Farric Wolf Alpha	大地巨狼
Farrul's Devoted	大地信徒
Farrul's Pack	大地兽群
Farrul, First of the Plains	大地初子 法瑞尔
Fated Archer	宿命弓手
Fated Coagulate	宿凝血灵
Fated Miscreation	宿命扫荡者
Fated Necromancer	宿命死灵法师
Fated Siren	宿命海妖
Fathom Screamer	绝域尖啸者
Faustus	浮士德
Feast Attendant	奇塔弗的祭品
Fencer Statue	石灵斗者
Fenumal Abomination	暗夜憎恨魔蛛
Fenumal Ambusher	暗夜伏击者
Fenumal Burrower	暗夜腐虫
Fenumal Devourer	暗夜吞噬者
Fenumal Drone	暗夜雄峰
Fenumal Eartheater	暗夜食地者
Fenumal Hybrid Arachnid	暗夜混毒魔蛛
Fenumal Leaper	暗夜之灵
Fenumal Monstrosity	暗夜巨兽
Fenumal Mother	暗夜之母
Fenumal Plaguecrawler	暗夜瘟疫行者
Fenumal Plagued Arachnid	暗夜异蛛
Fenumal Pouncer	暗夜强袭者
Fenumal Pus Arachnid	暗夜脓创魔蛛
Fenumal Queen	暗夜女王
Fenumal Sandwhipper	暗夜沙蝎
Fenumal Scorpion	暗夜毒蝎
Fenumal Scrabbler	暗夜收割者
Fenumal Spinner	暗夜盘旋者
Fenumal Stinger	暗夜灵蝎
Fenumal Strider	暗夜元素
Fenumal Striker	暗夜针蝎
Fenumal Virulent Arachnid	暗夜致命魔蛛
Fenumal Webweaver	暗夜编织者
Fenumal Widow	暗夜黑寡妇
Fenumus' Devoted	暗夜信徒
Fenumus, First of the Night	暗夜初子 费努姆斯
Feral Chimeral	凶猛龙蜥
Feral Fowl	战斗公鸡
Feral Memory	野性回忆
Ferocious Otter	凶暴水獭
Fetid Maw	恶臭裂齿兽
Fetid Shambler	沥青跛尸
Fevered Clot	恶感之灵
Fickle Totem	图腾:充能
Fidelitas, Loyalty Undying	忠诚不死者费德利塔斯
Fidelitas, the Mourning	悼灵者费德利塔斯
Fieldmaster	战地主宰
Fiend Archon	邪灵执者
Fiery Attendant	炽炎侍从
Fiery Cannibal	炽焰食人族
Fiery Crystal	火焰之晶
Fiery Locustcaller	烈焰蝗虫
Fiery Rollem	炽炎之岩
Fiery Rubble	易燃之岩
Fighting Bull	战斗公牛
Figment of Destruction	创造物:毁灭
Figment of Swords	创造物:剑
Figment of Winds	创造物:风
Filimite	晶球飞螨
Filth Maw	净水掠食者
Filthscrabble	秽物攀行者
Fire Frenzy	怒炎狂使
Fire Fury	怒炎之使
Fire Golem	烈焰魔像
Fire Relic	火焰遗物
Fire Trap	火焰陷阱
Fire and Fury	炽怒之灵
Fireball Tower Mk I	火球之塔 I 型
Fireball Tower Mk II	火球之塔 II 型
Fireball Tower Mk III	火球之塔 III 型
Firebreather	喷火者
Firebuzz	火蜂
Firespout	火焰喷射者
First Mate Crastus	大盗头目
Flame Archmage	火炎骨法
Flame Beast	火炎兽
Flame Bishop	火炎教士
Flame Champion	火炎斗者
Flame Creator	燃焰者
Flame Golem	烈焰魔像
Flame Guardian	火炎祭骨
Flame Harbinger	火炎先锋
Flame Hellion	烈炎地狱犬
Flame Idol	烈焰魔偶
Flame Mother	火焰之女
Flame Preacher	火焰吟唱者
Flame Priest	火炎骨牧
Flame Rattler	火炎响尾蛇
Flame Relicguard	火炎卫者
Flame Salvager	火焰拾荒者
Flame Scuttler	火焰献祭者
Flame Sentinel	火炎哨带
Flame Walker	烈焰行者
Flame of Truth	真火之魂
Flamethrower Tower	掷火之塔
Flameweeper	炎泣
Flaric Synthete	纤威融合体
Flarus	佛烈斯
Flayed Archer	悲语之弦
Flayed Lookout	无皮哨探
Flayed Vanguard	无皮先锋
Flayed Warrior	悲语骸骨
Fleetfreak	转轮僵尸
Flesh Bell	血肉丧钟
Flesh Eater	尸骸清除者
Flesh Larva	血肉幼虫
Flesh Louse	血肉虫虱
Flesh Manipulator	血肉操纵者
Flesh Puppet	新鲜傀儡
Flesh Sculptor	躯体雕塑者
Flesh of Bameth	巴曼斯之体
Fleshmelter	熔肉者
Fleshmonster	闪烁怪
Fleshrend, Grand Inquisitor	崇高审判者塑灵之主
Flickershade	摇拽之影
Flood Orb	洪水之灵
Flood Strider	海啸之灵
Font of Elements	元素要害水晶
Font of Fragility	脆弱水晶
Font of Lethargy	时空锁炼水晶
Foreman	工头
Foreseen Spawn	先知虫卵
Forest Beast	森林野兽
Forest Critter	林间生物
Forest Tiger	森林猛虎
Forest Warrior	森林战士
Forest of Flames	烈焰之森
Forge Crawler	锻炉爬行者
Forged Ape	铸炼之猿
Forged Axebearer	铸炼斧手
Forged Bat	铸炼之蝠
Forged Beast	铸炼之兽
Forged Berserker Beast	铸炼狂战兽
Forged Cage Mauler	铸炼笼锤
Forged Crab	铸炼之蟹
Forged Crowned Demon	铸炼冠魔
Forged Deepspawn	铸炼渊兽
Forged Demon Herder	铸炼牧魔
Forged Devourer	铸炼吞噬者
Forged Drifting Eye	铸炼不祥之眼
Forged Elemental	铸炼元素
Forged Eye	铸炼之眼
Forged Frostbearer	铸炼冰霜使徒
Forged Grappler	铸炼格斗者
Forged Hatchling	铸炼幼崽
Forged Herald	铸炼先驱
Forged Lumbering Crab	铸炼缓行蟹
Forged Maw Beast	铸炼裂齿兽
Forged Monkey	铸炼之猴
Forged Necromancer	铸炼死灵法师
Forged Orb Elemental	铸炼元素之球
Forged Piercer Demon	铸炼刺魔
Forged Rage Demon	铸炼怒焰魔
Forged Razorleg	铸炼刃肢
Forged Shard Elemental	铸炼碎片元素
Forged Skeletal Bear	铸炼枯骨熊
Forged Skeleton	铸炼魔侍
Forged Slithering Snake	铸炼滑蛇
Forged Snake	铸炼之蛇
Forged Spider	铸炼蜘蛛
Forged Spitting Snake	铸炼毒蛇
Forged Stalker	铸炼猎手
Forged Static Witch	铸炼静电妖
Forged Tentacle Demon	铸炼触手魔
Forged Titan Snake	铸炼巨蛇
Forged Vendigo	铸炼温迪戈
Forged Void Crawler	铸炼虚空爬行者
Forged Warrior	铸炼战士
Forged Whip Demon	铸炼鞭魔
Forged Whipleg	铸炼鞭肢
Forgotten Afarud Commander	忘却阿法鲁德指挥官
Forgotten Buccaneer	遗忘海盗
Forgotten Emperor	遗世帝王
Forgotten Marksman	遗世神射手
Forgotten Phantasm	忘却的幻灵
Forgotten Rattler	忘却的骨灵
Forgotten Sinner	忘却的罪灵
Forgotten Warrior	被人忘却的战士
Forgotten Wraith	忘却的恶灵
Formless Witness	无形见证者
Fortress Totem	要塞图腾
Fortress Wall	要塞围墙
Fossil Eater	食骸蟹
Foul Thug	恶臭暴徒
Fractal Gargantuan	碎形巨像
Fractal Giant	碎形巨人
Fractal Golem	碎形魔像
Fractal Pelter	碎形投掷者
Fractal Perforator	碎形穿刺者
Fractal Suppressor	碎形压迫者
Fractal Titan	碎形泰坦
Fractal Watcher	碎形守望者
Fragment Boss	裂空之主
Fragment of Winter	冬之碎片
Freezebolt Tower	冰箭之塔
Freezing Essence	冰冻精华
Freezing Wolf	冰雪巨狼
Frenzy Totem	图腾:聚魂
Frenzymonger	狂乱散播者
Friedrich Tarollo, Slave Merchant	奴隶商人弗雷德里希·塔罗洛
Friendly Jellyfish	友善水母
Frightened Citizen	惊恐平民
Frigid Attendant	霜冻侍从
Frog	青蛙
Frosal Synthete	冰双融合体
Frosis	佛冷斯
Frost Archmage	冰霜骨法
Frost Auto-Scout	冰霜斥候
Frost Bishop	冰霜教士
Frost Champion	冰霜斗者
Frost Claimant	寒冰告发者
Frost Guardian	冰霜祭骨
Frost Harbinger	冰霜先锋
Frost Idol	冰霜魔偶
Frost Keeper	冰霜守护者
Frost Preacher	冰霜吟唱者
Frost Priest	冰霜骨牧
Frost Rattler	冰霜响尾蛇
Frost Relicguard	冰霜卫者
Frost Salvager	冰霜拾荒者
Frost Scuttler	冰霜献祭者
Frost Sentinel	寒霜哨带
Frosted Cogwork	冰霜神机
Frostspout	冰霜喷射者
Frozen Builder	冰冻建筑师
Frozen Cannibal	冰封食人族
Frozen Locustcaller	寒冰蝗虫
Frozen Supplicant	冰雪祭者
Frozen Titan	冰霜泰坦
Fulminating Deceiver	放电诈欺者
Fuming Totem	愤怒图腾
Fungal Bloom	真菌绽放
Fungal Reaver	真菌收割者
Fungal Shaman	真菌萨满
Fungoid of the Pit	深坑真菌
Fury	愤恨
Fury Hound	熔岩猎犬
Fused Crawler	融合食腐虫
GDB0-Y	Y 型保镖
Galvanic Ribbon	雷电之带
Gangrel, the Mangled	碾压者冈格瑞尔
Gangrenous Mass	坏疽巨块
Garukhan, Queen of the Winds	风暴女神格鲁坎
Gavuum Goldhoof	金蹄葛姆
Gazuul, Droughtspawn	旱魃格扎尔
Gehennix	葛海尼克斯
Gemling Artillery	古灵轰炮手
Gemling Berserker	古灵狂战士
Gemling Brawler	古灵搏击者
Gemling Captain	古灵斗士长
Gemling Corpsemage	古灵驱灵者
Gemling Frostmage	古灵霜法师
Gemling Legionnaire	古灵使徒斗士
General Adus	阿杜斯将军
General Gravicius	格拉维奇将军
General Marceus Lioneye	穆希尔斯·狮眼将军
Genesis Paradisae	创世圣灵
Ghastly Phantasm	幽暗幻灵
Ghorr, the Grasping Maw	贪婪巨喉咕尔
Ghostly Steel	幻魅钢铁
Ghostram	冥府雷霆
Ghoul	食尸徒
Ghroth, Sporebreath Corruptor	孢囊之吸格拉什
Gianna	吉安娜
Gianna's Illusion	吉安娜的幻象
Giant Gladiator Statue	巨型斗者之像
Giant Statue	巨型石灵
Giant Tentacle	巨型触手
Giant Ugly Toad	憎面巨蟾
Gilded Arach	金色蜘蛛
Gilded Smith	镀金匠师
Gilded Soldier	镀金士兵
Gisale, Thought Thief	思想窃贼吉塞尔
Glace	冻灵
Glacial Cage Tower	冰笼之塔
Glade Mamba	原野毒吻
Glassmaul	亡灵之锤
Gleaming Saint	金色吟唱者
Glistening Totem	闪光图腾
Gloomglut	怒脊裂齿兽
Gluttonous Gull	狂食反刍鸟
Gnar, Eater of Carrion	食腐者葛纳
Gneiss	白岩
Goatman	羊人
Goatman Fire-raiser	羊人炎咒师
Goatman Magus	羊人魔导师
Goatman Shaman	羊人术师
Goatman Stomper	羊人践踏者
God's Chosen	神宗之体
Goddess of Justice	正义女神
Goliath of Night	夜幕巨人
Gorgol	穷奇
Gorgol Alpha	穷奇首领
Gorgol Terror	穷奇恐兽
Gorulis' Nest	罗格斯的老巢
Gorulis, Will-Thief	传奇神盗罗格斯
Graceful Kelp Crab	优雅海蟹
Grand Necromancer	大操灵者
Grandmaster	元帅
Granite Eater	食岩爪蟹
Granite-Imbued Gargoyle	冈岩石像
Granitecrush	崩岩
Grath	葛拉斯
Grave Corsair	墓地海盗
Grave Spirit	悲墓之灵
Graveblood	丧神者
Gravel Eater	食砾爪蟹
Gravicius	格拉维奇
Gravicius Elite Guard	格拉维奇精锐守卫
Grazing Taurus	石肌公牛
Great Maw	巨大裂齿兽
Great Rhoa	巨型恐喙鸟
Great Webmother	蛛网之母
Greater Wraith	高阶恶灵
Greatly Disturbed Sulphite	巨型噬魂亚硫酸体
Green Frog	青蛙
Greust's Archer	古斯特的弓手
Greust's Bandit	古斯特的土匪
Greust's Tusk	古斯特的弯牙
Greust, Lord of the Forest	受拉克斯操纵的古斯特
Grinning Totem	邪面图腾
Grizzled Bear	灰色巨熊
Grizzly Beast	灰鬃兽
Grotesque Cavedweller	怪异穴居者
Grotesque Mangler	怪异撕裂者
Grotesque Mauler	怪异重锤
Grotesque Maw	怪异巨喉
Groveguard Vine	护林蔓藤
Gruthkul, Mother of Despair	格鲁丝克
Guard	军卫
Guard Archer	弓箭守卫
Guard Captain	军卫队长
Guard Fowl	护卫巨禽
Guard Stalwart	高大守卫
Guardian Golem	守卫魔像
Guardian Turtle	守卫巨龟
Guardian of Eternity	永恒帝国守卫
Guardian of the Chimera	奇美拉守卫
Guardian of the East	东方守卫
Guardian of the Feast	盛宴卫士
Guardian of the Goddess	女神守护者
Guardian of the Hydra	九头蛇守卫
Guardian of the Minotaur	牛头人守卫
Guardian of the Mound	圣丘之灵
Guardian of the North	北方守卫
Guardian of the Phoenix	凤凰守卫
Guardian of the South	南方守卫
Guardian of the Vault	宝藏守护者
Guardian of the West	西方守卫
Guardian's Goatman	羊人守卫
Guardian's Hellion	狱犬化身
Guardian's Reflection	精华守卫
Guardian's Snake	巨蛇守卫
Guatelitzi, Architect of Flesh	古铁雷兹，血肉建筑师
Guff ""Tiny"" Grenn	古夫·“小个子”·格伦
Guraq, Daylight's Blade	光剑奥瑞利欧
Gururu the Growler	咆哮咕噜
Gut Flayer	裂脏剥皮刃
Gut Spiker	裂脏锋刃
Gwennen	桂温妮
Haast, Unrelenting Frost	刺寒冰霜哈斯特
Hailrake	严寒之使
Hairy Bonecruncher	长毛碎骨兽
Haki Karukaru	哈奇·卡卢卡鲁
Haku	哈库
Half-remembered Goliath	遗世巨像
Hammerstorm	锤烈
Hand of Na'em	奈恩之手
Handmaiden	侍女
Harbinger	先驱者
Harbinger Fanatic	狂热先驱者
Harbinger Puppet	先驱者傀儡
Harbinger Worshipper	先驱者信徒
Harbinger of Disorder	尤希里斯莫凡特
Harbinger of Elements	元素智者
Harbinger's Panthera	先驱者之豹
Harmonised Locus	和谐之轨
Harrowed Soulbinder	破土缚魂者
Harrowed Wraith	破土恶灵
Hatchling	幼蛛
Hatebeat	憎恨之炎
Hateful Fire	愤恨火灵
Hatespitter	憎恨之念
Hatestorm	憎恶风暴
Haviri, Vaal Metalsmith	瓦尔金属匠哈维里
Hayoxi, Architect of Destruction	海幽夏，毁灭建筑师
Hazarat, the Propagator	播种者骇兹拉特
He of Many Pieces	碎片君主
Head Enforcer	执法头领
Headmistress Braeta	女强人卜丽拉
Healing Totem	治疗图腾
Heart Eater	吞心者
Heart of Corruption	腐化之心
Heart of the Beast	野兽之心
Heart of the Insatiable	黑暗之灵核心
Heartless Deserter	懦弱逃兵
Heavy Guard	重甲卫士
Hector Titucius, Eternal Servant	永恒仆从赫克特·提图瑟
Heir of Flame	怒焰之传承
Heir of Storm	迅雷之传承
Helial, the Day Unending	恒日之女贺莉娅
Hellion	地狱犬
Hephaeus, The Hammer	赫菲斯·圣锤
Herald of Ash	地炎之兆
Herald of Ashes	地炎之兆
Herald of Bameth	巴曼斯神使
Herald of Thunder	天雷之兆
Heretech	异端技师
Heretical Adjudicator	异端裁决者
Heretical Guardian	异教卫士
Heretical Ward	异教守卫
Hex Pole	魔蛊柱
High Lithomancer	高阶石卜师
High Templar Avarius	神主阿瓦留斯
Highland Hellion	高原地狱犬
Highwayman	壮硕路霸
Hill Devil	山岭恶魔
Hill Fragment	山丘破裂魔像
Hill Remnant	山丘裂痕魔像
Hill Shard	山丘破碎魔像
Hillock	西拉克
Hillock, the Blacksmith	铁匠西拉克
Hinekora's Horn	辛格拉之角
Hired Ruffian	雇佣恶棍
Hired Thug	雇佣狂徒
Hollowskull, the Willing Host	自愿宿主空颅
Holy Armament	神圣武装
Holy Relic	圣物
Holy Water	圣水之灵
Honoured Sage	尊贵贤者
Honoured Warrior	尊贵勇士
Hooked Tuatara	钩住的巨蜥
Horror Archon	惊惧执者
Host Adder	宿主辐射
Host Chieftain	宿主酋长
Host Cobra	宿主眼镜蛇
Hound of Tzteosh	提耶须猎犬
Hound of the Pit	深坑猎犬
Howler	咆哮之灵
Huck	哈克
Huitepa the Blind	艾伦迪亚
Hulking Miscreation	笨重畸怪
Hulking Titan	沉重石像
Humming Totem	哼鸣图腾
Hungry Corpse	饥饿腐尸
Hungry Maw	饥渴巨口
Hungry Saqawine Rhex	饥饿的苍空凶鸟
Hungry Saqawine Vulture	饥饿的苍空秃鹰
Hunter Asp	猎人幼蛇
Hunter Scorpion	猎人沙蝎
Hunting Party	狩猎队
Hybrid Arachnid	混血异蛛
Hybrid Widow	黑寡妇
Hydra	九头蛇
Hyrri's Ambusher	卡鲁族女箭手
Hyrri's Sister	西里的姐妹
Hyrri's Watch	西里的守望
Ice Elemental	冰霜元素
Ice Golem	寒冰魔像
Ice Storm Trap	冰风暴陷阱
Ice Totem	图腾:冻结
Icey Rollem	寒冰之岩
Ichorous Pest	脓血害虫
Icy Bones	冰霜枯骨
Icy Crystal	冰晶
Icy Manifestation	冰霜元素
Idolised Saint	偶像化圣人
Igna Phoenix	火凤伊格娜
Igneous Gargoyle	火山岩石像鬼
Ikhnos, Crusher of Abysses	深渊碾压者伊克诺斯
Ikiaho	伊基阿霍
Imbuing Tower	灌注之塔
Immolator	屠宰者
Impaling Abomination	贯穿畸变兽
Imperator Stantinus Bitterblade 	荣耀之刃史丹提努斯
Imperfect Adherent of Zarokh	残次扎洛卡信徒
Imperfect Astral Lich	残次星界巫妖
Imperfect Blasphemer	残次亵渎者
Imperfect Blood Demon	残次血魔
Imperfect Conjuror of Rot	残次腐化咒师
Imperfect Dancing Sword	残次舞动之剑
Imperfect Dark Marionette	残次黑暗木偶
Imperfect Dark Reaper	残次黑暗死神
Imperfect Druidic Alchemist	残次德鲁伊炼金师
Imperfect Eldritch Eye	残次古灵之目
Imperfect Escaped Prototype	残次逃逸的原型
Imperfect Fiery Cannibal	残次炽焰食人族
Imperfect Forest Tiger	残次森林猛虎
Imperfect Forest Warrior	残次森林战士
Imperfect Frozen Cannibal	残次冰封食人族
Imperfect Guardian Turtle	残次守卫巨龟
Imperfect Half-remembered Goliath	残次遗世巨像
Imperfect Hulking Miscreation	残次笨重畸怪
Imperfect Hydra	残次九头蛇
Imperfect Judgemental Spirit	残次审判之魂
Imperfect Meatsack	残次血肉皮囊
Imperfect Naval Officer	残次海军军官
Imperfect Needle Horror	残次飞棘魔
Imperfect Pain Artist	残次苦痛尊师
Imperfect Primal Demiurge	残次原始匠神
Imperfect Primal Thunderbird	残次原始雷鸟
Imperfect Restless Knight	残次无宁骑士
Imperfect Riftcaster	残次裂隙术士
Imperfect Runic Skeleton	残次符文魔侍
Imperfect Sanguimancer Demon	残次血咒恶魔
Imperfect Sawblade Horror	残次锯刃魔
Imperfect Serpent Warrior	残次蠕蛇战士
Imperfect Shadow Berserker	残次暗影狂徒
Imperfect Shadow Construct	残次暗影构造体
Imperfect Slashing Horror	残次乱刃魔
Imperfect Spider Matriarch	残次蛛巢主母
Imperfect Spirit of Fortune	残次运势之魂
Imperfect Warlord	残次督军
Imperial Archer	纯净射手
Imperial Bannerman	帝国旗手
Imperial Legionaire	纯净剑卫
Imperial Legionnaire	帝国军团士兵
Imperial Vanguard	纯净守卫
Imperial Watchman	帝国守望者
Impure Archer	不洁射手
Impure Soldier	不洁士兵
Incarnation of Dread	惊怖化形
Incarnation of Fear	畏惧化形
Incarnation of Neglect	漠视化形
Incinerated Mage	狂炎术者
Indoctrinated Slave	教化奴隶
Infected Adder	受感染的毒蛇
Infected Ambusher	受感染的伏击者
Infected Beast	受感染的野兽
Infected Nest	感染的巢穴
Infected Rhoa	受感染的恐喙鸟
Infected Spiker	受感染刺针兽
Infected Watcher	染疫之眼
Infector of Dreams	玷梦者
Infernal Harpy	狱火鹰身女妖
Infernal Sentinel	地狱火炎
Infested Ape	感染狂猿
Infested Beast	受感染的野兽
Infested Corpse	感染亡魂
Infested Crab	受感染的蟹
Infested Crawler	感染食腐虫
Infested Crustacean	受疫甲蟹
Infested Horror	感染恐兽
Infested Maw	受疫裂齿兽
Infested Rhoa	被感染的恐喙鸟
Infested Serpent	受疫巨蛇
Infested Skitterer	感染掠蛛
Infested Sniper	受疫蜘蛛
Infested Tunnelfiend	受疫地下邪兽
Infested Ursa	受疫之爪
Infested Vulture	被腐化的秃鹰
Ink Spinner	喷墨巨蛛
Innocence	纯净
Innocence, God-Emperor of Eternity	纯净之神
Insatiable Gut Worm	贪食肠蛆
Inti of the Blood Moon	血月之灵印提
Inua Totem	伊努亚图腾
Invading Crustacean	入侵甲蟹
Invari, The Bloodshaper	朔血者伊伐利
Invisible	隐形
Invisible Fire	隐形之火
Inya, the Unbearable Whispers	尖刺耳语茵雅
Ion Darkshroud	暗雾者伊恩
Ion Darkshroud, the Hungering Blade	游弋之刃艾昂
Iorphia, Dream Eater	食梦者伊 尔菲亚
Ironclad Arsonist	武装焚烧者
Ironclad Decimator	武装吸取者
Ironclad Demolisher	武装毁灭者
Ironpoint the Forsaken	遗世铁锋
Isla	伊斯拉
It That Claws	爪袭之彼
It That Controls	掌控之彼
It That Crawls	爬行之彼
It That Creeps	潜行之彼
It That Fell	堕沉巨爪
It That Fled	逃逸怪
It That Grasps	攫取之彼
It That Guards	守卫之彼
It That Hates	憎恨之彼
It That Hunts	猎杀之彼
It That Is Displaced	移位怪
It That Lashes	鞭笞之彼
It That Reaches	远触之彼
It That Shreds	撕裂之彼
It That Stalks	追踪之彼
It That Suspects	猜忌之彼
It That Waits	等待之彼
It That Was Esh	秽生艾许
It That Was Tul	秽生托沃
It That Watches	注视之彼
It That Whispers	轻语之彼
It of Tul	托沃之彼
Ixtolatl, Artisan of Sacrifice	伊克多拉丢，献祭大师
Izaro	伊泽洛
Izaro Charges	伊泽洛电极
Izioc, the Abyss	深渊之兆伊吉欧克
Jade	小玉
Jade Hulk	青玉巨灵
Jade Shaman	青玉萨满
Jade Spirit	青玉之灵
Jadecrafter	青玉匠人
Jaesyn	加塞
Jamanra, The Great	伟人亚曼拉
Janaar, the Omen	凶兆贾纳尔
Janus Perandus	杨纳斯·普兰德斯
Jarek Irontrap	铁刃贾雷克
Jawchaw	猛颚
Jeinei Yuushu	珍涅优苏
Jik'shah	吉克萨
Jikeji	基克基
Jiquani's Creation	佳华尼的造物
Jiquani, Architect of Industry	佳华尼，工业建筑师
Jodin Dusk, Infected Advocate	感染拥护者约顿达斯克
Jonah Unchained	奔放者强纳
Jorus, Sky's Edge	空之边际乔瑞斯
Juatalotli, Architect of the Hoard	华塔洛蒂，窖藏建筑师
Judgement Apparatus	审灵之具
Judgemental Spirit	审判之魂
Jun, Veiled Master	影匿大师，琼
Junglemare	丛林梦魇
Justicar Casticus	审判长卡斯提克斯
K'Tash, the Hate Shepherd	憎恨牧者科塔席
K'aj A'alai	偏见之心
K'aj Q'ura	傲慢之心
K'aj Y'ara'az	嫉妒之心
Kadaka, the Goddess of Luck	幸运女神卡塔尔卡
Kadaris, Crimson Mayor	猩红镇长卡德利斯
Kadavrus the Defiler	腐化者·凯达弗斯
Kahuturoa	卡胡图罗阿
Kalandra	卡兰德
Kali the Crazed	疯狂的卡莉
Kall Foxfly	飞狐克尔
Kalria, The Fallen	堕落者卡利亚
Kalria, The Risen	崛起者卡里亚
Kamaq, Soilmaker	大地之神卡马克
Kaom	冈姆
Kaom's Chosen	卡鲁族勇士
Kaom's Heart	冈姆的壮志
Kaom's Primacy	冈姆的霸业
Kaom's Roots	冈姆的稳重之靴
Kaom's Sign	冈姆的远见
Karst	卡斯特
Kartarus	卡耳塔洛斯
Karui Backburner	卡鲁下人
Karui Chest	卡鲁宝箱
Karui Firespeaker	卡鲁火语者
Karui Rebel	卡鲁义军
Karui Sentry	卡鲁哨兵
Karui Spirit	卡鲁之灵
Karui War Hoard	卡鲁战争秘术箱
Kelp Crab	海草蟹
Khor, Sister of Shadows	暗影姐妹科尔
Khroma, Warden of the Vents	泉口守卫克罗玛
Killam Creary	吉拉姆·科里瑞
Kiln Crawler	烧窑爬行者
Kiln Mother	不死火焰
Kiloava	基洛瓦
King Kaom	卡鲁之王冈姆
King Rollem	君主之岩
Kinslayer's Axe	放逐者之斧
Kinslayer's Claw	放逐者之爪
Kinslayer's Dagger	放逐者匕首
Kinslayer's Rapier	放逐者之镰刀
Kinslayer's Sword	放逐者之剑
Kira, Servant of Garukhan	奇拉, 格鲁坎之仆
Kirmes Olli	吉尔米斯·奥利
Kitava Zealot	奇塔弗的信徒
Kitava's Heart	奇塔弗之源
Kitava's Herald	奇塔弗的信使
Kitava, The Destroyer	毁灭者奇塔弗
Kitava, the Insatiable	奇塔弗
Knepha, Crawler of the Caverns	洞穴爬行者科涅法
Knight of the Sun	烈日骑士
Knitted Horror	恐惧创造物
Knucklegnaw	烂指头
Kodaka	科达卡
Kodoka	科多卡
Kole	寇尔
Konley, the Unrepentant	不悔之人克罗伊
Konu, Maker of Wind	劲风之神寇努
Korell Goya	克雷尔·戈亚
Kosis, The Revelation	天启勇士卡西斯
Kraityn	克雷顿
Kraityn's Archer	克雷顿的弓手
Kraityn's Aspirant	克雷顿的志士
Kraityn's Bandit	克雷顿的土匪
Kraityn's High Guard	克雷顿的高阶护卫
Kraityn's Scout	克雷顿的哨兵
Kraityn's Sentry	克雷顿的侦查兵
Kraityn's Stalwart	克雷顿的暗影
Kraityn's Thrall	克雷顿的跟随者
Kraityn, Scarbearer	断魂之刃克雷顿
Kraityn, the Caged Rat	断魂之刃克雷顿
Kruug, the Frayed	战殇库鲁格
Kuduku, the False God	伪神库度古
Kul'gul Mortalbane	凡夫之灾柯谷尔
Kurai, the Administrator	大总管科莱
Kurgal's Obelisk	古加尔的黑曜石
Kurgal, the Blackblooded	墨血库高
Kutec, Vaal Fleshsmith	瓦尔塑灵师库特克
Lab Rat	实验室老鼠
Labora-dor	拉布拉多
Labourer Wraith	苦工凶灵
Labra-tomaton	拉布拉茄
Lady Stormflay	风暴之使
Lady of the Brood	海妖之母
Lael Furia	乐亚·索拉莉亚
Lakhos, Champion of the Fissure	裂隙勇士拉阔斯
Large Miner	巨矿工
Lasar, the Ambitious	野心者拉萨尔
Lathaniel, the Mindless	无脑者雷瑟尼尔
Lavianga's Acolyte	拉维安加的侍祭
LeapLeapLeap	跳跃者
Leaping Spider	跃影巨蛛
Left Weapon	左手武器
Legion of Lost Souls	失魄军团
Legius Garhall	雷吉加候
Leif, the Swift-Handed	快手宗师力弗
Leli Goya, Daughter of Ash	余烬之女勒丽莉果雅
Leo, Wolf of the Pits	深渊之狼，里奥
Lesser Flame Golem	小型烈焰魔像
Lesser Ice Golem	小型寒冰魔像
Levioc, the Volcano	地炎之兆勒维欧克
Liantra	雷萨丽
Lieutenant of Rage	怒火将军
Lieutenant of the Bow	狂弓将军
Lieutenant of the Mace	狂锤将军
Lightborne Apostle	圣堂裁决者
Lightborne Elite	圣堂裁决者
Lightborne Faithful	乌旗审判者
Lightless Abomination	暗光憎恶
Lightless Grub	暗光蠕虫
Lightless Nightmare	暗光梦魇
Lightless Serpent	暗光巨蛇
Lightless Terror	暗光之惧
Lightning Golem	闪电魔像
Lightning Orb	闪电之球
Lightning Protector	闪电守护者
Lightning Relic	闪电遗物
Lightning Storm Tower	雷暴之塔
Lightning Tamer	驯雷者
Lingering Aberration	唤灵尸王
Lion Guard	雄狮卫士
Lion of the Tunnels	坑道之狮
Litanius, the Black Prayer	漆黑祈者丽塔纽斯
Lithomancer	石卜师
Living Azurite	活体蓝晶
Living Coral	活体珊瑚
Living Crystal	活体水晶
Living Fury	愤怒之影
Living Lightning	活体闪电
Living Memorial	活纪念碑
Living Relic	活圣物
Llyr, Loyal Familiar	忠犬莱尔
Loathe	憎恶之兆
Locust Swarm	蝗虫群
Lokan, The Deceiver	狡徒洛肯
Lola, the Fierce	暴徒罗拉
Lora, the Contender	竞争者劳拉
Lord of the Ashen Arrow	灵箭之弦
Lord of the Bow	魂灵之弦
Lord of the Grey	苍灰君王
Lord of the Hollows	空洞之主
Lost Boatswain	迷失水手长
Lost Buccaneer	迷失的海贼
Lost Corsair	迷失的海盗
Lost Crewman	迷失的船员
Lost Mariner	迷失的水手
Lost Unknowable	失落迷惘之灵
Lost Unspeakable	失落秘语之灵
Lost Unthinkable	失落禁思之灵
Lowlands Hopper	低地跳虫
Loyal Militant	忠诚武士
Lunar Devotee	月亮信徒
Lunar Miscreation	月影实验者
Lunar Scout	月亮斥侯
Lunar Turtle	皎月巨龟
Lunaris Champion	月影斗士
Lunaris Concubine	月影妻妾
Lunaris Elite	月影精英
Lunaris Zealot	月影狂徒
Lunaris, Eternal Moon	月影女神
Lunarsworn Archmage	月卫魔导士
Lunarsworn Wintermage	月卫魔导士
Lurid Angel	阴森神侍
Lurking Venom	伏击毒蛛
Lussi ""Rotmother"" Roth	【腐母】露西萝丝
Lycia, Herald of the Scourge	天灾先驱利西亚
Lycia, Unholy Heretic	不洁异端利西亚
Lycius, Midnight's Howl	利希斯啸夜
Lynn Grey	林恩·格瑞
M'gaska, the Living Pyre	熔火之印姆加斯卡
M'uneh	莫娜
Maata	玛塔
Mad Gladiator	疯狂角斗士
Maddened Fanatic	疯癫的狂信徒
Madness Propagator	疯狂传播者
Maelström	魔暴
Mage Mercenary	雇佣法师
Magma Elemental	岩浆元素
Magma Golem	岩浆魔像
Magmatic Golem	实验魔像
Magnus Stonethorn	巨石之棘
Mahuatzi, Artisan of Desire	马胡兹，欲望大师
Maiden of the Black Crest	黑冠号的仆从
Majestic Statue	宏伟狮像
Maker of Mires	泥潭之主
Malachai's Enlightened	玛拉凯的启蒙
Malachai's Laureate	玛拉凯之冠
Malachai, The Nightmare	梦魇玛拉凯
Malice	怨毒
Malicious Bruiser	恶毒暴徒
Maligaro the Mutilator	切断者马雷格罗
Maligaro's Acolyte	马雷格罗的侍祭
Maligaro's Cruelty	马雷格罗的残暴
Maligaro's Inspiration	马雷格罗的灵感
Maligaro's Muse	马雷格罗的沉思
Maligaro's Passion	马雷格罗的热情
Maligaro, The Broken	马雷格罗, 破败者
Maligaro, The Inquisitor	审判者马雷格罗
Maligaro, the Artist	奇才马雷格罗
Mammothcage	枯骨巨兽
Man-Tracker	追迹猎犬
Mana Demiurge	魔力匠神
Mangled Sculpture	残破雕塑
Manifested Demon	具象恶魔
Maraketh Chest	马拉克斯宝箱
Maraketh War Hoard	马拉克斯战争秘术箱
Marceus the Defaced	沉沦者·穆希尔斯
Marceus the Hidden	隐秘者·穆希尔斯
Marchak's Annihilator	马尔札克的毁灭者
Marchak's Eviscerator	马尔札克的剔骨者
Marchak's Impaler	马尔札克的穿刺者
Marchak, The Betrayer	叛徒马尔札克
Marionette	木偶
Marrowcrush	噬髓巨兽
Martial Statue	石灵格斗家
Martyr's Devoted	烈士的信徒
Masked Combatant	蒙面斗士
Massier	麦西尔
Master of the Blade	白刃宗师
Matatl, Architect of Fortifications	马塔特尔，防御建筑师
Maternal Rhex	雌性凶鸟
Mature Arachnid	成熟蜘蛛
Maul Statue	重锤石灵
Maven's Orb	贤主宝珠
Maze Crusher	迷宫碾压者
Maze Hatchling	迷宫孵卵者
Maze Needleback	迷宫刺猬
Maze Slitherer	迷宫滑行者
Maze Webspinner	迷宫织网者
Meatsack	血肉皮囊
Mecharach	莫沙拉克
Medved, Feller of Heroes	英雄伙伴梅德维德
Megaera	炎灵密卡拉
Melted Goliath	熔融巨人
Melur Thornmaul	荆锤梅卢尔
Menacing Vision	暴虐之眼
Mephitic Maiden	恶臭女侍
Mephod's Elite	米福德的精英护卫
Mephod, the Earth Scorcher	撼地者米福德
Merciless Killer	冷血杀手
Meritarus	莫礼塔鲁斯
Merveil's Attendant	莫薇儿的侍女
Merveil's Blade	莫薇儿之剑
Merveil's Blessed	莫薇儿的宠儿
Merveil's Chosen	海妖爱女
Merveil's Daughter	海妖之女
Merveil's Favoured	莫薇儿的幼女
Merveil's Retainer	海妖家臣
Merveil, the Reflection	镜界之语莫薇儿
Merveil, the Returned	复生者莫薇儿
Merveil, the Siren	海妖莫薇儿
Merveil, the Twisted	魔语之灵莫薇儿
Messenger of the Hollows	空洞使者
Metallon, Banisher of Darkness	黑暗放逐者梅塔隆
Meteor Golem	陨石魔像
Meteor Tower	陨星之塔
Mevia	莫菲亚
Mevion	梅夫雅
Minara Anemina	米娜拉
Mindless Scavenger	傀儡骨喙
Mindless Thrall	傀儡奴隶
Mindweave Guardian	织心守卫
Mindweave Razor	织心剃刃
Mindweave Sentinel	织心哨兵
Mine Construct	矿坑构造体
Mirage	幻影
Mirage Chieftain	蜃影酋长
Mirage Saviour	蜃影救世者
Mirage Warrior	蜃影武士
Mirage of Bones	枯骨呼唤者
Mirageblast	冥河之语
Miscreation	古灵实验者
Miserly Poacher	吝啬偷猎者
Mishne, Stipecrawler	根茎爬行者弥希涅
Mistress Hyseria	海塞莉亚女士
Mistress of Flame	狱炎之使
Molten Chimeral	熔融龙蜥
Molten Golem	熔火魔像
Molten Imp	熔火小鬼
Molten Lion	熔岩狮像
Molten Minotaur	熔火牛头魔
Molten Phantasm	熔火幽影
Molten Shaker	熔岩摇荡者
Molten Skeleton	燃烬之骨
Molten Soul	熔融之魂
Molten Wretch	熔火卑贱者
Moon Dancer	皓月舞者
Moontouched Miscreation	触月实验者
Moontouched Zealot	触月狂徒
Morgrants, The Deafening	狮吼摩尔葛兰特斯
Mortality Experimenter	生灵实验者
Mortumus the Other One	温姆三世
Mortumus the Second	温姆二世
Mortumus the Third	温姆三世
Mother Phyia	海礁之母
Mother of Rot	溃烂主母
Mother of the Hive	蟹巢之母
Mother of the Swarm	腐败之源
Mountain Fragment	巨石碎片
Mountain Hellion	山王地狱犬
Mountain Hellion Alpha	山王地狱犬领袖 阿尔法
Mountain Lynx	林尼克斯
Mouth of Ephij	艾菲吉之口
Muck Elemental	泥沼元素
Muck Vortex	淤泥灵旋
Mummified Maraketh	马拉克斯木乃伊
Murgeth Bogsong	泽歌蒙戈斯
Murk Fiend	阴暗之兽
Murk Runner	阴暗恐喙鸟
Muruk the Awakened	觉醒者穆鲁克
Musky ""Two-Eyes"" Grenn	【双眼】异味格林
Mutant Arach	异变魔蛛
Mutated Adder	突变的毒蛇
Mutated Arachnid	突变的异蛛
Mutated Broodqueen	突变的育雏女王
Mutated Chieftain	突变的酋长
Mutated Croaker	突变的宝石蛙
Mutated Flamebeast	突变的炎兽
Mutated Maw	突变的裂齿兽
Mutated Rhoa	突变的恐喙鸟
Mutated Ursa	堕落幼爪
Mutated Watcher	突变的凝视者
Mutated Winterclaw	突变的霜爪
Mutewind Hexbinder	哑风魔缚者
Mutewind Lynx	哑风山猫
Mutewind Snow-singer	哑风雪歌者
Mutewind Wildrunner	哑风野奔者
Mutilator's Blade	肢解者之刃
Mutilator's Claw	肢解者之爪
Mutilator's Hatchet	肢解者之斧
Mutilator's Knife	肢解者短刀
Mutilator's Needle	肢解者之针
Mystic Devourer	秘术吞噬者
Mystic Fetish	神秘偶像
Mystic Prophet	神秘先知
Na'em, Bending Stone	扭曲之岩奈恩
Nadia the Soothing	寂静之梦娜迪雅
Nameless Ape	无名灵猿
Nameless Beast	无名猛兽
Nameless Burrower	无名腐虫
Nameless Horror	无名恐魔
Nameless Hound	无名猎犬
Nameless Puca	无名幽兽
Nameless Stalker	无名伏击者
Nameless Thing	无名之物
Namharim, Born of Night	夜生之子囊赫利姆
Nashta, The Usurper	谋逆者纳希塔
Nassar, Lion of the Seas	海之雄狮娜萨
Naval Officer	海军军官
Nebria, the Last Light	暮光尼比亚
Necribrae	尼卡布雷
Necromancer	死灵法师
Necromantic Totem	图腾:操灵
Necroscientist	死灵学者
Needle Arach	针腿魔蛛
Needle Horror	飞棘魔
Nemesis Daemon	仇恨之魔
Nenet	奈尼特
Nest Widow	结网寡妇蛛
Nestback Hatchling	巢背幼崽
Nesting Spider	狂炎之蛛
Nesting Venom	烈毒之蛛
Night Adder	夜色毒蛇
Night Horror	寂夜幽惧
Nightbearer	燃夜者
Nightbringer Lucius	暗夜先驱卢修斯
Nighteater	噬夜之灵
Nightmare Manifest	憎恨梦魇
Nightmare Steel	梦魇钢铁
Nightmare of Amanamu	阿曼娜姆的梦魇
Nightmare of Beidat	贝达特的梦魇
Nightmare of Catarina	卡塔莉娜的梦魇
Nightmare of Doedre	德瑞的梦魇
Nightmare of Kurgal	库高的梦魇
Nightmare of Lycia	莉西娅的梦魇
Nightmare of Maligaro	马雷格罗的梦魇
Nightmare of Medved	梅德维德的梦魇
Nightmare of Shavronne	薛朗的梦魇
Nightmare of Uhtred	乌崔德的梦魇
Nightmare of Ulaman	乌拉曼的梦魇
Nightmare of Vorana	沃拉娜的梦魇
Nightmare of the Depraved Trinity	不洁三巨头的梦魇
Nightmare of the Unbreakable	牢不可破装置的梦魇
Nightmare's Omen	梦魇之兆
Nightmarish Carrion	梦魇腐食者
Nightmarish Crawler	梦魇食腐虫
Nightmarish Farmer	梦魇之民
Nightmarish Twin	双生夜魅
Nightsight	静夜杀手
Nightwane	沉夜
Niles	奈尔斯
Nimble Spray Crab	灵活喷蟹
Noble Dead	贵族魔卫
Noisome Ophidian	审阅者
Noxious Crawler	剧毒爬行者
Noxious Maiden	恶毒女仆
Noxious Scavenger	剧毒骨喙
Noxious Tarantula	剧毒毛蛛
Nucleus of the Maven	贤主之核
Null Portal	恶魔时空之门
Oak	欧克
Oak the Mighty	巨力欧克
Oak's Archer	欧克的弓手
Oak's Bandit	欧克的土匪
Oak's Brute	欧克的拥护者
Oak's Burning Ballista	欧克的燃烧投石器
Oak's Crossbow	欧克的十字弓
Oak's Devoted	欧克的信徒
Oak's Fist	欧克之拳
Oak's Guardian	欧克的守护者
Oak's Sniper	奥克的狙击手
Oak, Skullbreaker	裂颅巨杵欧克
Oak, the Broken	裂颅巨杵欧克
Obelisk of Binding	附灵黑曜石
Observer Totem	观察图腾
Obsidian Eater	黑曜沙蟹
Obsidian Golem	黑耀魔像
Obsidian Sentinel	黑曜石哨兵
Officer Kirac	长官奇拉克
Ohne Trix	欧尼崔克斯
Olmec, the All Stone	亘古之灵
Olof, Son of the Headsman	猎头者欧拉夫
Olroth, Origin of the Fall	堕落之源欧罗什
Omniphobia, Fear Manifest	具象恐惧昂尼弗比亚
Omnitect's Guard	妖塔的守卫
Ondar, the Betrayer	叛徒恩德
Oozeback Bloom	腐生恐喙鸟
Oozing Dead	脓血腐尸
Opid, Helial's Herald	贺莉娅的信徒欧德
Opiloti, Architect of Strife	欧佩罗蒂，纷争缔造者
Opulent Volatile	富丽无常
Orcus the Reaver	残暴的欧库斯
Order Ostiary	教团侍者
Oriath Enforcer	奥瑞亚巨汉
Oriath's Vengeance	奥瑞亚的复仇
Oriath's Vigil	奥瑞亚的堡垒
Oriath's Virtue	奥瑞亚的美德
Ormud, Fiend of the Flood	洪水之魔厄玛德
Orolath, Slug Crusher	蛞蝓摧残者奥拉什
Orphaned Adjudicator	孤遗裁决者
Orphaned Guardian	幻灵守护者
Orphaned Ward	孤遗看护者
Orphaned Zealot	孤遗狂热者
Orra Greengate	青门欧拉
Orvi Acidbeak	酸吻奥尔万
Oscillotron	电子射线器
Oshabi	欧莱娜
Oshabi, Avatar of the Grove	庄园化身欧莱娜
Ossecati, Boneshaper	塑骨者欧西卡提
Ossified Gargoyle	枯骨石像鬼
Otesha, the Giantslayer	巨人克星欧提莎
Overgrown Colossus	超成长巨神兵
Overgrown Rat	硕鼠
Overseer Krow	监工头克劳
Oyra Ona	奥拉乌娜
Pagan Bishop of Agony	苦痛主教
Pain Artist	苦痛尊师
Pain Remnant	苦痛残骸
Pain Totem	痛苦图腾
Pain Witness	痛苦见证
Pale Angel	苍白神侍
Pale Blackguard	苍白的乌旗守卫
Pale Cherubim	苍白圣侍
Pale Commander	苍白的指挥官
Pale Husk	苍白腐尸
Pale Seraphim	苍白神使
Pale Servitor	苍白圣使
Pale Virtue	苍白圣徒
Pallias	帕里亚斯
Pallid Vision	苍白之眼
Pandemonium Sentinel	魔域近卫
Panicked Rubble	恐慌之岩
Paquate, Architect of Corruption	帕夸特，腐化建筑师
Paradisae Venenum	乐园珍蜥
Parasite	寄生虫
Peacekeeper	和平守护者
Penitentiary Incarcerator	监狱看守者
Penitentiary Incarcerator 	监狱看守者
Perfect Adherent of Zarokh	完美扎洛卡信徒
Perfect Astral Lich	完美星界巫妖
Perfect Blasphemer	完美亵渎者
Perfect Blood Demon	完美血魔
Perfect Conjuror of Rot	完美腐化咒师
Perfect Dancing Sword	完美舞动之剑
Perfect Dark Marionette	完美黑暗木偶
Perfect Dark Reaper	完美黑暗死神
Perfect Druidic Alchemist	完美德鲁伊炼金师
Perfect Eldritch Eye	完美古灵之目
Perfect Escaped Prototype	完美逃逸的原型
Perfect Fiery Cannibal	完美炽焰食人族
Perfect Forest Tiger	完美森林猛虎
Perfect Forest Warrior	完美森林战士
Perfect Frozen Cannibal	完美冰封食人族
Perfect Guardian Turtle	完美守卫巨龟
Perfect Half-remembered Goliath	完美遗世巨像
Perfect Hulking Miscreation	完美笨重畸怪
Perfect Hydra	完美九头蛇
Perfect Judgemental Spirit	完美审判之魂
Perfect Meatsack	完美血肉皮囊
Perfect Naval Officer	完美海军军官
Perfect Needle Horror	完美飞棘魔
Perfect Pain Artist	完美苦痛尊师
Perfect Primal Demiurge	完美原始匠神
Perfect Primal Thunderbird	完美原始雷鸟
Perfect Restless Knight	完美无宁骑士
Perfect Riftcaster	完美裂隙术士
Perfect Runic Skeleton	完美符文魔侍
Perfect Sanguimancer Demon	完美血咒恶魔
Perfect Sawblade Horror	完美锯刃魔
Perfect Serpent Warrior	完美蠕蛇战士
Perfect Shadow Berserker	完美暗影狂徒
Perfect Shadow Construct	完美暗影构造体
Perfect Slashing Horror	完美乱刃魔
Perfect Spider Matriarch	完美蛛巢主母
Perfect Spirit of Fortune	完美运势之魂
Perfect Warlord	完美督军
Perpetus	派柏图斯
Perquil the Lucky	幸运的珀奎尔
Pesquin, the Mad Baron	疯狂男爵帕斯科
Pestilent Vision	致命之眼
Petrification Statue	石化雕像
Pewterfang	迷雾刃牙
Phantasmal Beast	空灵野兽
Phantasmal Twin	双生幽灵
Phantom Occultist	秘影咒师
Phoenix	凤凰
PhysReflectopus	物理反弹之灵
Piety	派蒂
Piety the Empyrean	天雷之使派蒂
Piety's Miscreation	派蒂的古灵实验者
Piety, the Abomination	派蒂, 憎恨梦魇
Pikerivet	钉工
Pileah, Burning Corpse	焚灵者皮里亚
Pileah, Corpse Burner	焚灵者皮里亚
Pirate Lord's Crewman	海盗领主的船员
Pirate Treasure	海盗宝藏守护者
Pit Butcher	深穴屠夫
Pit Maw	地穴裂齿兽
Pitbull Demon	斗牛犬魔
Pitworm	地穴蠕虫
Plague Retch	播疫者
Plague Totem	鼠疫图腾
Plague Wasp	瘟疫黄蜂
Plaguebringer	疫病之源
Plagued Arachnid	瘟疫异蛛
Plagued Bowman	瘟疫弓手
Plagued Rat	灾疫鼠
Plaguewing	瘟疫之源
Planus, Hollow Soul	空腹之灵普纳斯
Plated Arachnid	装甲巨蛛
Plated Parasite	镀金寄生虫
Platinia	普拉提尼亚
Plumed Chimeral	彩羽龙蜥
Plummeting Ursa	堕落之爪
Pocked Behemoth	疮痕巴哈姆特
Pocked Flamebringer	疮痕持火者
Pocked Giant	疮痕巨兵
Pocked Goliath	疮痕巨人
Pocked Illuminator	疮痕照明者
Pocked Lanternbearer	疮痕持灯者
Pocked Mason	疮痕大矿工
Pocked Miner	疮痕矿工
Pocked Plunderer	疮痕掠夺者
Poisonous Parasite	幽毒寄生虫
Poisonous Rat	巨毒之鼠
Poporo, the Highest Spire	高塔波波弱
Porcupine Goliath	针背巨兽
Portentia, the Foul	纠缠之波坦迪亚
Power Totem	图腾:聚能
Powered Cogwork	充能神机
Praetorian Guard	禁卫军
Prayer Guard	祷告护卫
Predatory Scorpion	掠食天蝎
Preethi, Eye-Pecker	灼眼者普利斯
Priest of the Blood Covenant	血月之盟牧师
Priest of the Chalice	圣杯教士
Primal Beast	远古野兽
Primal Blisterlord	原始疱王
Primal Chimeral	原始奇美拉
Primal Cleaveling	原始劈兽
Primal Crab	原始螃蟹
Primal Crushclaw	原始利爪
Primal Cystcaller	原始囊行
Primal Demiurge	原始匠神
Primal Dustcrab	原始飞尘
Primal Dustspitter	原始扬尘
Primal Feasting Horror	原始惊怖
Primal Groveguard Vine	原始护林蔓藤
Primal Maw	原始深喉
Primal Reborn	原始重生
Primal Rhex	原始凶鸟
Primal Rhex Matriarch	原始鸟母
Primal Rhoa	原始恐喙
Primal Scrabbler	原始爬虫
Primal Thunderbird	原始雷鸟
Primal Viper	原始蝰蛇
Prime Ape	魔猿之首
Primeval Breaker	原始坏甲者
Primeval Hunter	史前猎者
Primeval Phantasm	原始幻灵
Primeval Watcher	史前守卫
Primitive Ape	灵猿之首
Primordial Beast	起源野兽
Primordial Creation	始祖创物
Primordial Rhoa	始祖恐喙鸟
Primordium of the Pit	深坑原核体
Primordius	普莫迪斯
Prized Croaker	赏金宝石蛙
Prodigy of Darkness	黑暗奇才
Prodigy of Hexes	诅咒奇才
Prodigy of Pain	苦痛奇才
Profane Acolyte	渎神侍僧
Profane Thrall	奇塔弗士兵
Prophecy Daemon	预言之魔
Protective Golem	防护魔像
Proto-Synthete	融合原型
Protoguard	源卫
Puhuarte, Architect of the Forge	普华特，熔炉建筑师
Pure Water	纯净之水
Purge Hound	恶颜巨犬
Purged Fluids	净化之水
Purity Restored	纯净回复
Puruna, the Challenger	挑战者普鲁纳
Pusbag	脓包
Putrefied Shaman	腐败的萨满
Putrescent Contender	腐败挑战者
Putrid Chimeral	腐烂的龙蜥
Putrid Corpse	腐臭亡魂
Putrid Serpent	腐烂的巨蛇
Putrid Weaver	腐烂的巨蛛
Q'ura	奇乌菈
Q'uru	库鲁
Queen Hyrri Ngamaku	西里·伽玛库女王
Queen of the Great Tangle	丛林皇蛛
Quetzerxi	奎特西
Quetzling	奎翼兽
Quicksilver-Imbued Gargoyle	快银石像
Quillshell	棘刺龟
Quipolatl, Architect of the Nexus	奎波拉特尔，枢纽建筑师
RENAME ME	未知名
ROCK OUT	墨菲特
Rabid Broodqueen	疯狂的育雏女王
Rabid Maw	疯狂的裂齿兽
Rabid Minion	疯狂的仆从
Rabid Rhoa	疯狂的恐喙鸟
Rage	狂怒
Raging Spirit	怒炎之灵
Raihara, Tukohama's Loyal	图克哈玛的鹰犬莱哈拉
Raised Zombie	再生腐尸
Rakango	拉康苟
Rakiata	拉其塔
Ralakesh's Claw	古斯特的爪影
Ralakesh's Horn	古斯特的战角
Ralakesh's Tusk	古斯特的弯牙
Rama, The Kinslayer	灭亲者拉玛
Rancor	冤仇者
Rania Skyborne	空生者拉尼亚
Rat Tornado	鼠群旋风
Rattleback, Hollow Matriarch	空囊女族长锐德芭珂
Rattling Bones	逝者枯骨
Rattling Condemned	罪孽蜘蛛
Rattling Experiment	咯吱实验体
Rattling Recruit	脆骨新兵
Rattling Slave	不安的奴隶
Ravager Maw	劫掠之喉
Raven	乌鸦
Ravenous Bloodshaper	饕餮塑血者
Ravenous Brute	饕餮暴徒
Ravenous Digester	饕餮凶徒
Ravenous Homunculus	饕餮劣灵
Ravenous Macerator	饕餮剥离者
Ravenous Misshapen	饕餮畸变者
Ravenous Parasite	饥饿寄生虫
Razor Halo	刀轮
Razorleaf	刃牙之鳞
Reanimated Skeleton	复苏密骸
Reanimator	复生师
Reaper	死神
Reassembled Brutus	重塑之布鲁特斯
Reassembled Dead	重组腐尸
Redblade Flamelord	红刃火之霸者
Redblade Skullbreaker	红刃裂颅
Redblade Warmonger	红刃狂战之魔
Redemption Knight	救赎骑士
Redemption Sentry	救赎哨兵
Reefclaimed Skeleton	珊瑚骷髅
Reefrend	碎礁者
Refinery Construct	精巧的钟表魔像
Refinery Shocker	精巧的震荡魔像
Reflection of Varhesh	法赫西之影
Reflection of Yugul	恐惧之源 尤格尔
Regenerative Golem	再生魔像
Regulus, Sun's Herald	太阳先知雷古勒斯
Reinforced Lithomancer	强固石卜师
Rek'tar, the Breaker	破壁者雷克塔
Relentless Rhoa	冷酷恐喙鸟
Relic	印记
Reliquarian	守藏者
Remembered Construct	回忆创造物
Renkarr, The Kiln Keeper	烧窑守卫伦卡尔
Repulsive Ophidian	冷漠审阅者
Resolute Guard	决意护卫
Resplendent Beetle	炫灿甲虫
Resplendent Construct	华丽塑像
Resplendent Tusked Beetle	炫灿獠牙甲虫
Restless Archer	不灭之弦
Restless Bone Rhoa	不息枯骨恐喙鸟
Restless Knight	无宁骑士
Restless Labourer	复生苦工
Restless Pauper	复生贫民
Restless Skeletal Archer	不息魔侍射手
Restless Skeletal Burning Bowman	不息魔侍烈焰骨弓手
Restless Skeletal Colossal	不息巨型魔侍
Restless Skeletal Fire Mage	不息魔侍火焰法师
Restless Skeletal Frost Mage	不息魔侍冰霜法师
Restless Skeletal Lightning Mage	不息魔侍闪电法师
Restless Skeletal Split Shooter	不息魔侍分裂射手
Restless Skeleton	不息魔侍
Restless Small Bone Rhoa	不息枯骨小恐喙鸟
Returned Voidwalker	复生的虚空行者
Revenant	亡魂
Revenant Purser 	幽冥掠夺者
Revived Guardian	复活的守卫
Rewritten Synthete	重著的融合体
Rheniot	瑞尼欧特
Rhexback Raider	马拉克斯掠夺者
Rhexback Spearman	马拉克斯枪兵
Rhoa Mare	恐喙鸟母
Rhoa Scavenger	食尸恐喙鸟
Rhodion	罗迪欧恩
Rhys of Abram	艾布拉姆的里斯
Ribrattle	响肋者
Ridan, Afarud Commander	里丹，阿法鲁德指挥官
Riftcaster	裂隙术士
Riftwalker	裂隙行者
Right Weapon	右手武器
Rigwald, the Wolven King	狼王瑞佛
Riker Maloney	莱克·马洛尼
Rima, Deep Temptress	深渊魅影莉玛
Rime Claimant	霜寒告发者
Rime Sentinel	冰霜之带
Rime Servant	霜寒服侍
Rin Yuushu	麟玉树
Riptide	魔卫女王
Risen Archer	崛起射手
Risen Battlemage	崛起战斗法师
Risen Gladiator	还魂角斗士
Risen Hunter	重塑猎者
Risen Infested Beast	复苏的受感染野兽
Risen Jaeger	还魂猎手
Risen Lackey	复生的弄臣
Risen Legionnaire	崛起军团
Risen Maw	重塑裂齿兽
Risen Saint	还魂圣人
Risen Stalker	重塑之影
Risen Thief	重塑灵贼
Risen Thresher	重塑撕裂人
Risen Vaal Advocate	复活的瓦尔拥护者
Risen Vaal Fanatic	复活的瓦尔虔信者
Risen Vaal Zealot	复活的瓦尔狂热者
Risen Watcher	重塑守卫
Ritemaster Decapitator	首席祭仪斩首者
Ritual Wisp	灵坛鬼灵
Roaming Embers	余烬巡兵
Roaming Gloom	昏暗巡兵
Roc Sentinel	洛克哨兵
Rocco, the Bloodthirsty	嗜斗者瑞克
Rock Spitter	岩石沙蟹
Rog	罗格
Rooster Demon	公鸡恶魔
Rooster Fiend	公鸡小恶魔
Root Wall	要塞围墙
Rosaria, Spore Siren	孢囊海妖罗瑟莉亚
Rose	玫瑰之影
Rotheld Warden	罗斯尔德守卫
Rotted Appendage	腐烂肢体
Rotten Gladiator	腐化角斗士
Rotten Veteran Gladiator	腐化老练角斗士
Rotting Claimant	腐烂告发者
Rotting Contender	腐烂挑战者
Rotting Corrupted	腐化阴尸
Rotting Damned	咒怨腐尸
Rotting Hulk	朽烂巨怪
Rotting Meatsack	腐臭肉囊
Rotting Mummy	坏灭木乃伊
Rotting Outcast	坏灭放逐者
Rotting Stalwart	腐朽的盗贼
Rotting Vulture	腐朽秃鹰
Rotting Weaver	坏灭巨蛛
Rotting Zombie	坏灭腐尸
Rua	鲁哈
Rubble Golem	碎石魔像
Rudiarius Felix	自由斗士费利克斯
Rugged Totem	坚韧图腾
Ruined Titan	废墟石像
Ruins Hellion	废墟地狱犬
Rukh, of the Afarud	鲁克，阿法鲁德一族
Rukuku, the Pagan God	邪神卢库库
Rumbling Mass	雷鸣石像
Runed Knight	璀璨骑士
Runic Skeleton	符文魔侍
Rusty Crusher	生锈的碾压者
Ryslatha's Brood Egg	瑞斯拉萨的卵
Ryslatha's Brute	瑞斯拉萨的拥护者
Ryslatha's Devoted	瑞斯拉萨的信徒
Ryslatha's Nest	瑞斯拉萨的巢穴
Ryslatha, the Puppet Mistress	食腐虫后
Sacred Wisp	圣洁鬼灵
Sacrificial Demon	祭仪之魔
Saintly Evangelist	圣徒传道者
Sallazzang	魔蜥
Salt Lurcher	浓盐潜行者
Sanctum Enforcer	圣所执法者
Sanctum Guardian	圣所守护者
Sand Goliath	沙之巨人
Sand Leaper	沙地跳虫
Sand Scorpion	沙蝎
Sand Serpent	沙蟒
Sand Skitterer	沙地沙蛛
Sand Spitter	喷砂爪蟹
Sand Strider	元素烽火
Sand Warrior	沙之战士
Sandstorm	沙风暴
Sandworn Chattel	恶魔奴隶
Sandworn Poacher	恶魔盗猎者
Sandworn Slaves	恶魔奴隶
Sandworn Watchman	恶魔守望者
Sandy Guardian	沙之守卫
Sandy Lookout	沙化骨弓手
Sanguimancer Demon	血咒恶魔
Sanguine Serpent	血色巨蟒
Sanguine Sister	血红修女
Sapling	树苗
Saqawal, First of the Sky	苍空初子 萨奇沃
Saqawine Adder	苍空毒蛇
Saqawine Asp	苍空灵蛇
Saqawine Blood Viper	苍空毒血蛇
Saqawine Chimeral	苍空奇美拉
Saqawine Chimeral Spirit	苍空奇美拉之灵
Saqawine Cobra	苍空眼镜蛇
Saqawine Cobra Spirit	苍空蛇灵
Saqawine Flamescale	苍空火鳞
Saqawine Plumespitter	苍空彩蜥
Saqawine Retch	苍空反刍鸟
Saqawine Retch Flockmate	苍空鸟群
Saqawine Retch Scavenger	苍空恐喙鸟
Saqawine Retch Spirit	苍空反刍鸟之灵
Saqawine Rhex	苍空凶鸟
Saqawine Rhoa	苍空恐喙鸟
Saqawine Rhoa Spirit	苍空恐喙鸟之魂
Saqawine Slitherer	苍空滑行者
Saqawine Stonescale	苍空石蜥
Saqawine Vulture	苍空秃鹰
Saresh, of the Weeping Black	萨瑞斯，漆黑鸣泣
Sarina Titucius	萨琳娜·泰图修斯
Sasan, the Bandit Lord	萨珊，匪首
Savage Crab	野蛮巨蟹
Savvy Mariner	海上智者
Sawblade Horror	锯刃魔
Sawbones	断骨师
Scalding Arachnid	灼热火蛛
Scalding Scorpion	灼热毒蝎
Scale of Esh	艾许之鳞
Scarecrow	稻草人
Scavenging Vulture	净食秃鹰
Scinteel Synthete	菲刃融合体
Scion of Corruption	腐化之初始
Scorched Guard	炽炎枯骨
Scorched Mage	炽炎术者
Scorching Skitterbot	烧灼飞掠者
Scorpion Sentinel	灵蝎哨兵
Scourge of the Wilds	荒野之灾
Scout Tower	斥候之塔
Scrabbling Menace	利爪沙蟹
Scrabbling Spitter	疾行吐沙蟹
Screaming Loneliness	咆哮孤寂
Scree, the Infected	感染者斯克瑞
Screecher	惊悚之灵
Scum Crawler	污泥食腐虫
Scuttler	掠行蟹
Sea Hag	海巫
Seaclaimed Skeleton	溺海骷髅
Seaclaimed Sniper	溺海狙击者
Seafloor Maiden	深海少女
Sebbert, Crescent's Point	新月之纪瑟伯特
Security Conjuror	执法护军
Security Enforcer	执法守卫
Security Ranger	执法护军
Security Specialist	安保专家
Seedling	种籽
Seething Blood	沸腾之血
Seething Brine	活水之灵
Seething Deceiver	沸腾诈欺者
Seismic Tower Mk I	震地之塔 I 型
Seismic Tower Mk II	震地之塔 II 型
Seismic Tower Mk III	震地之塔 III 型
Selenia, the Endless Night	永夜之女赛琳娜
Seleslatha	响尾
Senior Heretech	高级异端技师
Senior Necroscientist	高级死灵学者
Senior Scientist	高级科学家
Sentinel Tower	哨兵之塔
Sentinel of Absolution	赦罪哨卫
Sentinel of Dominance	统御哨兵
Sentinel of Purity	纯净哨兵
Sentinel of Radiance	光辉哨兵
Sentry Shard	哨兵碎片
Serpent Warrior	蠕蛇战士
Serpentine Construct	蛇影创造物
Servant of Haast	哈斯特使徒
Servant of Rukuku	卢库库的仆从
Sevet Tetherein	塞维特·特瑟伦
Sewage Cadaver	污秽死尸
Sewage Crawler	污秽食腐虫
Sewer Drifter	下水道漂流者
Sewer Goliath	下水道巨人
Shackled Hellion	受制地狱犬
Shackled Phantasm	披枷幽影
Shade of a Duelist	决斗者残影
Shade of a Marauder	野蛮人残影
Shade of a Ranger	游侠残影
Shade of a Scion	贵族残影
Shade of a Shadow	暗影残影
Shade of a Templar	圣堂武僧残影
Shade of a Witch	女巫残影
Shadestalker	影踪者
Shadow Ape	邪影魔猿
Shadow Archer	夜影弓箭手
Shadow Berserker	暗影狂徒
Shadow Construct	暗影构造体
Shadow Councillor	幽影议员
Shadow Lurker	阴影潜伏者
Shadow Minion	阴影卑灵
Shadow Priest	暗影祭司
Shadow Scholar	暗影学者
Shadow Stalker	夜影突击者
Shadow of Vengeance	复仇之影
Shadow of the Vaal	瓦尔之影
Shaggy Monstrosity	毒息巨兽
Shakari, Queen of the Sands	沙之女神 沙卡丽
Shaman of the Feast	盛宴萨满
Shamanic Vine	萨满藤蔓
Shambling Cadaver	噬灵腐尸
Shambling Goliath	噬灵巨人
Shaped Callow Thug	丧心恶徒（塑）
Shaped Deadly Tarantula	致命毛蛛（塑）
Shaped Highwayman	高昂剑士（塑）
Shaped Hyrri's Sister	西里的姐妹（塑）
Shaped Kaom's Chosen	卡鲁族勇士（塑）
Shaped Noxious Tarantula	剧毒毛蛛（塑）
Shaped Pitbull Demon	斗牛犬魔（塑）
Shaped Rooster Demon	公鸡恶魔（塑）
Shaped Shadow Stalker	夜影突击者（塑）
Shaped Undying Archivist	不朽管理者（塑）
Shaped Undying Grappler	不朽格斗者（塑）
Shaped Undying Worker	不朽工人（塑）
Shaped Vaal Recluse	瓦尔遗灵（塑）
Sharnath	夏纳什
Shavronne of Umbra	黑影薛朗
Shavronne the Returned	复生者薛朗
Shavronne the Sickening	沉重者薛朗
Shavronne's Admirer	薛朗的崇拜者
Shavronne's Envy	薛朗的嫉妒
Shavronne's Gemling	薛朗石像
Shavronne's Greed	薛朗的贪婪
Shavronne's Legacy	薛朗的遗留
Shavronne's Student	薛朗之徒
Shavronne's Vision	薛朗的远见
Shavronne, Unbound	薛朗, 无束者
Sheaq, Maker of Floods	巨潮之神谢克
Shield Crab	附壳巨蟹
Shivershell	颤壳兽
Shivrul Goatqueen	羊后诗茹
Shock Nova Tower Mk I	闪电之塔 I 型
Shock Nova Tower Mk II	闪电之塔 II 型
Shock Nova Tower Mk III	闪电之塔 III 型
Shock Spitter	疾电吐沙蟹
Shock and Horror	恐惧之雷
Shocked Miscreation	古灵实验者:雷电
Shocking Mistress	雷电夫人
Shocking Skitterbot	电震的飞掠者
Shocking Totem	图腾:震波
Shockwave Totem	图腾:震波
Shore Crab	海滩蟹
Shrapnel Totem	溅射图腾
Shrapnelbearer	利刃之灵
Shredder of Gladiators	魄罗斗剑士
Shrieker	尖啸者
Shrieker Eihal	虚空之吼
Shrieking Witch	尖啸女巫
Shrine Daemon	迷殿恶魔
Sickly Spinner	疫病腐蛛
Silva Fearsting	恐惧之锋席尔瓦
Silver Orb	银芒宝珠
Silver Pool	银芒炮台
Simi, the Nature Touched	自然之声希密
Sin	罪
Sin Archer	罪恶之弓
Sin Lord	恶咒之主
Sin Master	天罪咒师
Sin Purger	罪恶清除者
Singing Siren	冥曲海妖
Sire of the Falling Skies	空降之父
Siren's Spawn	海妖幼体
Sirus Storm	希鲁斯风暴
Sirus, Awakener of Worlds	诸界觉者希鲁斯
Sister Cassia	卡西娅修女
Skeletal Beast	枯骨野兽
Skeleton Engineer	魔侍工程师
Skeleton Spriggan	魔侍守卫
Sketh, Spore Amalgamation	孢囊融合者思格什
Skictis, Frostkeeper	霜卫斯克提斯
Skitterling	跳虫幼蛛
Skulking Dweller	狡猾巨蟹
Skulking Wretch	狡猾卑贱者
Skullbeak	冥喙
Skullslinger	掷颅者
Sky Sentry	天空哨兵
Slashed Miscreation	派蒂的古灵实验者
Slashing Horror	乱刃魔
Slave Catcher	奴仆捕手
Slave Driver	驱刑者
Sleepy Dead	沉睡腐尸
Slimy Bloodsucker	洞窟吸血怪
Slimy Nemesis	洞窟海虫
Slithering Servant	魔鳞
Slitherskin	谜影之兆
Slumbering Titan	昏睡泰坦
Smothering Tower	窒息之塔
Smouldering Embermage	灰烬炎魔
Smouldering Farmer	焚烬之民
Smouldering Infernomage	炼狱魔导士
Snow Cub	雪狼幼崽
Snow Hawk	雪游隼
Snow Rhex	雪凶鸟
Snow Wolf	风雪巨狼
Snowcaller	唤雪者
Soaring Death	翱翔死神
Solar Elemental	太阳元素
Solar Guard	太阳军卫
Solar Scout	太阳斥侯
Solarborn Golem	阳诞魔像
Solaris Champion	日耀斗士
Solaris Elite	日耀精英
Solaris, Eternal Sun	日耀女神
Solarsworn Archmage	阳卫魔导士
Solarsworn Infernomage	阳卫魔导士
Solus, Pack Alpha	独狼首领
Soul of Ambush	突击之魂
Soul of Anarchy	混乱之魂
Soul of Beyond	超越之魂
Soul of Bloodlines	血族之魂
Soul of Breach	裂痕之魂
Soul of Domination	支配之魂
Soul of Essence	精髓之魂
Soul of Invasion	侵略之魂
Soul of Nemesis	复仇之魂
Soul of Onslaught	猛袭之魂
Soul of Perandus	普兰德斯之魂
Soul of Prophecy	预言之魂
Soul of Rampage	暴怒之魂
Soul of Summer	夏季之灵
Soul of Talisman	魔符之魂
Soul of Tempest	风暴之魂
Soul of Torment	苦痛之魂
Soul of Warbands	军团之魂
Soul of Winter	东季之灵
Soulless Mariner	无灵海盗
Soulless Watcher	无灵之眼
Soulmourn	魂悼
Soulseeker	觅魂者
Sparking Bones	雷能枯骨
Sparking Mage	雷能枯灵
Spawn	邪口
Spawn Boss	邪口首领
Spear Dancer	战矛舞者
Spearfisher	鱼叉能手
Spectral Artisan	工匠幽魂
Spectral Bowman	怨灵弓手
Spectral Buccaneer	幽灵海盗
Spectral Captain	幽灵船长
Spectral Corsair	海盗怨灵
Spectral Leader	怨灵兵长
Spectral Legionnaire	战场英雄
Spectral Mage	幽灵法师
Spectral Officer	战场英雄
Spectral Ordnance	幽灵火炮
Spectral Scoundrel	恶棍怨灵
Spectral Soldier	战场英雄
Spectral Swashbuckler	怨灵剑客
Spectral Tactician	怨灵军师
Spectral Tiger Companion	幽虎同伴
Spectral Ursa	幽魂之爪
Spectral Viper	灵体蝰蛇
Spectral Warrior	怨灵战士
Spectral Wolf Companion	幽狼
Spider Crab	蜘蛛蟹
Spider Matriarch	蛛巢主母
Spider Minion	蜘蛛爪牙
Spiderling	幼蛛
Spindle Spider	长足巨蛛
Spine Construct	刺针创造物
Spine Serpent	脊刺巨蛇
Spinecrack	脊裂之影
Spined Goliath	针脊巨兽
Spinesnap	猎脊者
Spinesnatcher	攫脊者
Spinner of False Hope	幻象恐蛛
Spirit Weaver	灵魂编织者
Spirit of Ahuana	阿华纳之魂
Spirit of Aidan	艾丹之灵
Spirit of Akoya	阿寇亚之魂
Spirit of Fortune	运势之魂
Spirit of Ikiaho	伊基阿霍之魂
Spirit of Kahuturoa	卡胡图罗阿之魂
Spirit of Kaom	冈姆之魂
Spirit of Kiloava	基洛瓦之魂
Spirit of Maata	玛塔之魂
Spirit of Nadia	娜迪雅之灵
Spirit of Rakiata	拉其塔之魂
Spirit of Tawhanuku	陶哈努库之魂
Spirit of Utula	尤图拉之魂
Spiritflicker	跃灵者
Spite	怨恨
Spiteful Smuggler	恶毒走私犯
Spitting Parasite	分裂寄生虫
Spitting Serpent	毒涎巨蛇
Splinter Liege	碎骨君主
Sporeplume	孢子之翎
Stag Acolyte	鹿裘盗贼
Stalag Nightmare	梦魇石像
Stalker Sentinel	追猎近卫
Stalker of the Endless Dunes	无边沙丘潜行者
Stalking Geist	尾随之灵
Stalking Pustule	尾随之疮
Starved Plague Rat	饥饿的瘟疫鼠
Starving Rat	饥饿之鼠
Static Eye	静电之眼
Steel-Imbued Gargoyle	钢铁石像
Steelchaw	钢嚼
Steelpoint the Avenger	复仇者钢锋
Stenly, the Rot-Headed	腐烂之颅斯登利
Stinking Undying	恶臭不朽者
Stitched Brute	缝合巨兽
Stitched Reliquarian	缝合守藏者
Stone Gaze Tower	石化之塔
Stone Golem	年迈巨石
Stone of the Currents	泥石流
Stonebeak, Battle Fowl	石喙战禽
Stonefist	石拳
Stoneskin Dancer	石肤舞者
Stoneskin Elite	石肤精英
Stoneskin Flayer	石肤剥皮者
Stoneskin Warrior	石肤战士
Storm Call Trap	风暴呼唤陷阱
Storm Claimant	风暴告发者
Storm Conduit	风暴导体
Storm Elemental	风暴元素
Storm Eye	暴风之眼
Storm Guard	风暴守卫
Storm Idol	暴风魔偶
Storm Salvager	风暴拾荒者
Storm Scuttler	风暴献祭者
Stormcell	风暴图腾
Stormcharged Cogwork	风暴神机
Storming Supplicant	风暴祭者
Stormstruck Golem	暴风魔像
Strabismal Sentry	乱眼守卫
Strange Frog	畸异之蛙
Strange Rabbit	奇异野兔
Strangely Familiar Entity	似曾相识的存在
Stranglecharm	噬魂之音
Stranglecrawl	无尽之魂
Stranglecreep	邪语
Strangledrift	扼灵之眼
Strider of the Pit	深坑漫步者
Student of Brutality	野蛮都徒
Student of Pain	痛苦都徒
Student of Torture	酷刑都徒
Stygian Ape	冥渡狂猿
Stygian Heart	深渊之心
Stygian Revenant	幽灵亡魂
Stygian Silverback	冥界银背兽
Stygian Spire	深渊之尖
Sulphuric Scorpion	硫磺蝎
Sulphuric Strider	硫磺疾行者
Sulphurspawn	王卫精英
Summoned Arbalist	召唤的劲弩
Summoned Cobra	被召唤的眼镜蛇
Summoned Phantasm	异界凶灵
Summoned Rhoa	被召唤的恐喙鸟
Summoned Scout	召唤的斥候
Summoned Sentinel	召唤的哨兵
Summoned Skeleton	异灵魔侍
Summoned Skeleton Archer	异灵魔侍弓箭手
Summoned Skeleton Caster	异灵魔侍术者
Summoned Skeleton Colossus	巨型异灵魔侍
Summoned Skeleton Deathmage	异灵魔侍亡灵术者
Summoned Skeleton General	异灵魔侍将军
Summoned Skeleton Sniper	异灵魔侍狙击者
Summoned Skeleton Soldier	异灵魔侍兵
Summoned Soldier	召唤的士兵
Summoned Ursa	召唤之爪
Summoning Tower Mk I	召唤之塔 I 型
Summoning Tower Mk II	召唤之塔 II 型
Summoning Tower Mk III	召唤之塔 III 型
Sumter the Twisted	桑特
Sun Bleached Fallen	阳洁堕灵
Sun Bleached Vanguard	阳洁先锋
Suncaller Asha	唤阳者阿莎
Sunset Sage	日落贤者
Surgefiend	浪涌邪魔
Surgefiend Alpha	浪涌邪魔首领
Surging Adder	汹涌狂蛇
Susara, Siren of Pondium	海妖墩座苏萨拉
Sutured Aberration	缠丝腐尸
Swarming Rat	蜂拥之鼠
Swarthy Mollusc	黑溜溜的章鱼哥
Syndicate Agent	辛迪加干员
Syndicate Assassin	辛迪加刺客
Syndicate Banner	辛迪加旗帜
Syndicate Beheader	辛迪加刽子手
Syndicate Conduit	辛迪加科研人员
Syndicate Enforcer	辛迪加执法者
Syndicate Evidence	辛迪加的证据
Syndicate Fabricator	辛迪加装配员
Syndicate Marksman	辛迪加射手
Syndicate Muscle	辛迪加打手
Syndicate Operative	辛迪加侦探
Syndicate Silencer	辛迪加沉默者
Syndicate Vessel	辛迪加盾卫
Synthete Masterpiece	融合体大师
Synthete Nightmare	融合体梦魇
TEST	测试
TESTORATOR	特斯托雷特
THIS IS A BUG	测试虫
Tacati, Architect of Toxins	塔卡提，剧毒建筑师
Tahi	塔依
Tahsin's Suffering	塔辛的磨难
Tahsin, Warmaker	起乱者塔辛
Tailsinger	死刃之曲
Tainted Water	腐化恶水
Takatax Brittlethorn	脆荆塔克塔克斯
Talin, Faithbreaker	弃信者塔林
Talisman Daemon	魔符恶魔
Talon Archer	利爪射手
Talon Demon	利爪恶魔
Tamipin	沙卡丽之爪
Tamulus	沙卡丽之尾
Tangled Remains	混乱巨骷
Targa, Beast Poacher	狩猎者塔戈
Target Dummy	假人
Tasing Miscreation	古灵实验者：激电
Tattooed Tuatara	文身巨蜥
Taunting Contraption	嘲讽装置
Tawhanuku	陶哈努库
Tawhoa Shaman	塔赫亚萨满
Telvar, the Inebriated	酒醉者特尔瓦
Tempest Daemon	风暴恶魔
Templar Chest	圣堂宝箱
Templar Conscript	圣堂征召兵
Templar Marksman	圣堂射手
Templar Recruit	圣堂新兵
Templar Suppressor	圣堂压迫者
Templar Tactician	圣堂战术家
Templar War Hoard	圣堂武僧战争秘术箱
Templar War Maiden	圣堂战斗贞女
Temple Adjudicator	圣堂裁决者
Temple Guard	神寺守卫
Temple Guardian	神寺卫士
Temple Justicar	乌旗审判者
Temple Scholar	人间兵器
Temple Ward	神寺守护
Temporal Bladesoul	时空刃魂
Temporal Tower	时间之塔
Temporal Warlock	时空术士
Tentacle	触手
Tentacle Fiend	恶魔触手
Tentacle Miscreation	古灵实验者:扫荡者
Tercel Rhoa	雄健恐喙
Terese Napora	特莉丝·那波拉
Terror of the Infinite Drifts	漂泊畏灵
Test Subject	测试目标
Test Trap	测试陷阱
Testling	测试虫
Thane Jorgin	萨恩·尤尔金
Thaumaturgy Officer	奇术长官
The All-seeing Eye	全知之眼
The Alpha Beast	巨灵野兽
The Animal Pack	兽群
The Apex Assembly	巅峰魔机
The Arbiter of Knowledge	知识之力
The Basilisk	蛇怪
The Biting Bíle	刺痛之怒
The Bitter Bíle	苦涩之怒
The Black Knight	黑骑士
The Black Mórrigan	黑羽之莫丽根
The Black Star	漆黑之星
The Blacksmith	恶灵铁匠
The Bleak Bíle	荒芜之怒
The Bolt Juggler	不朽之雷鸣
The Bone Queen	骸骨皇后
The Bone Sculptor	雕骨师
The Book Burner	焚书者
The Brittle Emperor	枯骨皇帝
The Broken Prince	破道王子
The Brute	残酷之灵
The Burning Man	燃烧者
The Burning Menace	暴炎兽
The Cadaver Bull	狩心之喙
The Callous Mask	冷酷之面
The Capricious Mask	无信之面
The Cardinal of Fear	恐惧枢机
The Cleansing Light	洁净之光
The Conqueror Wurm	烈战之灵
The Constrictor	裂界守卫：绞杀
The Cursed King	诅咒之王
The Deceitful God	欺诈之神
The Depraved Trinity	不洁三巨头
The Destroyer's Heart	毁灭者之心
The Dishonoured Queen	卡鲁长者
The Dreadstone	恐惧之石
The Drunken Corsair	醉酒的海贼
The Duchess	海潮之音
The Dweller of the Deep	深渊巨蟹
The Eater of Worlds	灭界者
The Elder	裂界者
The Encephalophage	噬脑虫
The Enslaver	裂界守卫：奴役
The Eradicator	裂界守卫：寂灭
The Eroding One	腐化之体
The Fallen Queen	堕影女王
The Faun	农牧之神
The Firestarter	无尽之炎
The First Rhoa	原型恐喙鸟
The Forgotten Daughter	被遗忘的女儿
The Forgotten Soldier	被遗忘的士兵
The Furious Mask	愤怒之面
The Goddess	女神
The Goddess of Purity	净域之女
The Gorgon	葛尔贡
The Grand Antiquarian	大学者
The Greasy Duck	油腻鸭
The Great White Beast	白色巨兽
The Great White Bones	白色巨兽的骸骨
The Grey Plague	灰色瘟疫
The Hallowed Husk	超灵之体
The High Templar	神主之灵
The Hollow Lady	弃魂之女
The Hundred Foot Shadow	影百足
The Idol Beyond	绝域之偶
The Incarnation of Agony	苦痛化身
The Infernal King	狱炎之王
The Infernal Seal	狱火灵记
The Infinite Hunger	无限饥渴
The King in the Mists	迷雾之王
The Lord's Heart	君王之心
The Matriarch	火神母祖
The Maven	贤主
The Mother of Pus	脓液之母
The Neglected Flame	寂灭之焰
The Primal One	巨猿原祖
The Purifier	裂界守卫：净世
The Raging Mask	怒炎魔徽
The Reaver	戮灵
The Restless Shade	不息之影
The Revenant	暴炎火灵
The Revered Advisor	受人崇敬的顾问
The Risen Matriarch	升起的母祖
The Rotten Matriarch	腐朽的母祖
The Sanguine Siren	玫红女妖
The Sanguine Wave	腐血之息
The Searing Exarch	焚界者
The Shaper	塑界者
The Shipyard Terror	虚影亡魂
The Spiritless	夺灵之主
The Steel Soul	钢铁之魂
The Stockkeeper	不朽仓管
The Sunburst Queen	日炎虫后
The Teetering Mask	猜疑之面
The Trialmaster	试炼使者
The Triskelion Flame	三耀之火
The Unbreakable	牢不可破装置
The Uncreated	未完成体
The Unshaped	非完美体
The Vaal Omnitect	瓦尔妖塔
The Vindicated Queen	辩罪女王
The Voltaic Seal	雷霆灵记
The Vulture Queen	秃鹰女王
The Walking Waste	残灵
The Weaver	巨蛛之母
The White Death	白色死兆
The Wicked One	恶雷
The Winged Death	带翼死神
The Winter Orb	寒冬宝珠
Thena Moga	缇耶娜
Thena Moga, the Crimson Storm	玫红风暴缇耶娜
Therion, Beast of the Caverns	洞穴之兽塞里昂
They of Tul	托沃的它
Thicket Hulk	丛林巨兽
Thistleback Goliath	厚背巨兽
Thistlesage	蒺藜兽
Thom Imperial	雷霆卫士
Thorn	棘刺之影
Thornrunner	针鳞
Thrall of Lunaris	月影奴隶
Thraxia	瑟拉西亚
Thresher	撕裂人
Threshold of Anger	绝望时空之门
Threshold of Hatred	诈欺时空之门
Threshold of Wrath	毁灭时空之门
Thunder Archmage	雷电骨法
Thunder Bishop	雷电教士
Thunder Champion	雷电战骸
Thunder Guardian	雷鸣守护者
Thunder Harbinger	雷电先锋
Thunder Keeper	雷电守护者
Thunder Preacher	雷电吟唱者
Thunder Priest	雷电骨牧
Thunder Rattler	雷电响尾蛇
Thunder Relicguard	雷电卫者
Thunder Thrall	魔侍射手
Thunder Whisperer	雷霆灵法
Thunderbird	雷鸟
Thundering Locustcaller	暴风蝗虫
Thunderskull	雷鸣之骸
Thundrous Claimant	雷霆告发者
Tibbs	特卜斯
Ticaba, Architect of the Arena	提卡巴，角斗场建筑师
Tidal Wave	潮汐之力
Tide Strider	潮汐之灵
Tidecaller	唤潮者
Timeless Horror	永恒恐惧物
Timeless Hunter	永恒骨弓
Timeless Wanderer	永恒典狱长
Tinevin Highdove	缇娜雯
Tireless Sentry	不倦哨兵
Titan Totem	泰坦图腾
Titan of the Grove	丛林巨石
Titanic Shell	泰坦神龟
Toad	巨蟾
Tolman	托尔曼
Tolman, the Exhumer	觉醒者托尔曼
Tome of Thunder	雷霆之碑
Topotante, Architect of Storms	托钵塔特，风暴建筑师
Tora	托拉
Torchoak Grove	火柳
Tore, Towering Ancient	巨古托尔
Torment Daemon	苦痛恶魔
Tormented Alchemist	苦痛炼金术士
Tormented Arsonist	苦痛焚烧者
Tormented Aurora Cultist	苦痛暮光信徒
Tormented Betrayer	苦痛叛徒
Tormented Blasphemer	苦痛亵渎者
Tormented Bootlegger	苦痛山寨者
Tormented Buccaneer	苦痛海盗
Tormented Cannibal	苦痛食人魔
Tormented Charlatan	苦痛诈欺者
Tormented Cutthroat	苦痛割战者
Tormented Deserter	苦痛逃兵
Tormented Embezzler	苦痛盗用者
Tormented Forger	苦痛伪造者
Tormented Graverobber	苦痛盗墓者
Tormented Heretic	苦痛异教徒
Tormented Illegal Fisherman	苦痛不法渔者
Tormented Martyr	苦痛烈士
Tormented Miner	苦痛矿工
Tormented Mutilator	苦痛肢解者
Tormented Necromancer	苦痛亡灵
Tormented Rogue	苦痛盗贼
Tormented Seditionist	苦痛煽动者
Tormented Smuggler	苦痛走私犯
Tormented Spy	苦痛间谍
Tormented Storm Cultist	苦痛风暴信徒
Tormented Temptress	黑暗女巫
Tormented Thief	苦痛窃贼
Tormented Thug	苦痛狂徒
Tormented Vaal Cultist	苦痛瓦尔信徒
Tormented Warlord	苦痛督军
Tormentor	酷吏
Tornado	龙卷旋风
Torr Olgosso	托尔
Torrent of Fear	恐惧奔流
Toru	托鲁
Toryal, of the Afarud	托里尔，阿法鲁德一族
Totem	图腾
Tower Foundation	防御塔地基
Towering Aberration	巨塔尸王
Towering Figment	巨型创造物
Toxic Crawler	剧毒食腐虫
Traitor of the Order	教团叛徒
Traitorous Incinerator	背信焚化者
Traitorous Totem	背信图腾
Trap Daemon	陷阱之魔
Trawler	拖网渔夫
Treacherous Deserter	背叛逃兵
Treant	树精
Treant Dryad	树精妖灵
Treant Hookhorror	树精钩刃魔
Treant Splitbeast	树精分裂兽
Treant Spriggan	树精林鬼
Treant Tendrilmaster	树精缠藤大师
Tremorbones	颤骨者
Trial Ape	试炼之猿
Trial Champion	试炼勇士
Trial Chieftain	试炼酋长
Trial Embercaller	试炼余烬卫
Trial Flamechaser	试炼逐火卫
Trial Galecaller	试炼飓风卫
Trial Grunt	试炼喽啰
Trial Guard	试炼守卫
Trial Horror	试炼惊惧
Trial Invoker	试炼祈并卫
Trial Lurker	试炼猎头卫
Trial Machinist	试炼机关使
Trial Scalper	试炼猎头卫
Trial Sparkcaller	试炼唤雷卫
Trial Stormchaser	试炼风暴卫
Trial Titan	试炼巨灵卫
Trial Windchaser	试炼逐风卫
Tribal Queen	部族女王
Triggerbot	触发机器人
Trinian, Intellectus Prime	图书馆长特里尼安
Trio Daemon	恶魔三重奏
Triskeriaki	特里斯克里雅奇
Troll Shaman	食人魔萨满
Truth Extractor	真相抽取者
Tsoagoth, The Brine King	惊海之王索亚格斯
Tuatara	巨蜥
Tujen	图金
Tukohama's Frenzy	图克哈玛之暴
Tukohama's Loyal	图克哈玛的鹰犬
Tukohama's Protection	图克哈玛之守
Tukohama's Rage	图克哈玛之怒
Tukohama's Scout	西里的姐妹
Tukohama's Servant	图克哈玛之侍
Tukohama's Suffering	图克哈玛之苦
Tukohama's Vanguard	拉维安加的侍祭（图腾）
Tukohama's Warrior	卡鲁族勇士
Tukohama, Karui God of War	战争之父图克哈玛
Tul, Creeping Avalanche	崩雪‧托沃
Tullina	图林娜
Tumbling Corruption	翻滚腐化
Tumbling Opulence	翻滚丰裕
Tumbling Wealth	翻滚财富
Tunnel Asp	坑道蟒
Tunneler	隧道工人
Tunnelfiend	地下邪兽
Tunnelling Asp	地洞幼蛇
Tunnelling Cobra	地洞眼镜蛇
Tunnelling Viper	地洞蝰蛇
Tunneltrap	炽魂
Tunnelworm	钩虫
Turmoil	焦虑
Turong	梼杌
Turret	炮台
Twisted Chimeral	扭曲的龙蜥
Twisted Effigy	雕像法师
Twisted Firestarter	古怪焚烧者
Twisted Justicar	灾变审判者
Twisted Recollection	扭曲回忆
Twisted Synthete	扭曲的融合体
Typhoon	灵岚
Tyrannursus Maximus	巨兽霸主
Tyranny Archon	执法者
Tyrant	暴君
Tzamoto, Architect of Torments	提扎墨脱，恐惧建筑师
Tzteosh, Hungering Flame	饥渴狂焰提耶须
Uhtred's Disciple	乌崔德使徒
Uhtred, Covetous Traitor	贪婪叛徒乌崔德
Ulaman, Sovereign of the Well	弱言领主乌拉曼
Ultima Thule	奥提玛
Ululat, Maggot-Bearer	狂想者乌鲁拉特
Ulysses Morvant	莫文特
Unbound Arachnid	自由蜘蛛
Unbound Beast	自由之兽
Unbound Chimeral	自由奇美菈
Unbound Cobra	自由眼镜蛇
Unbound Gazer	自由凝视者
Unbound Hellion	自由氦核
Unbound Maelström	无尽涡灵
Unbound Primate	自由狂猿
Unbound Primate Chieftain	自由狂猿酋长
Unbound Razormaw	自由瑞泽摩
Unbound Retch	自由之呕
Unbound Rhoa	自由恐喙鸟
Unbound Ursa	自由之爪
Undead Engineer	不死工程师
Undead Guardian	不死守卫
Undead Vaal Archer	亡灵瓦尔弓手
Undead Vaal Bladedancer	亡灵瓦尔剑舞者
Undead Vaal Commander	亡灵瓦尔指挥官
Undead Vaal Guard	亡灵瓦尔军卫
Undying Acolyte	不朽侍僧
Undying Alchemist	不朽之毒
Undying Archivist	不朽管理者
Undying Archmage	不朽魔导士
Undying Aristocrat	不朽贵族
Undying Champion	不朽斗士
Undying Cultist	不朽侍者
Undying Degenerate	不朽堕落者
Undying Dreg	不朽贱民
Undying Engineer	不朽斗士
Undying Evangelist	不朽福音
Undying Grappler	不朽格斗者
Undying Impaler	不朽暗影
Undying Incinerator	不朽之炎
Undying Inductor	不朽授职者
Undying Initiate	不朽学徒
Undying Labourer	不朽劳工
Undying Operator	不朽操作者
Undying Outcast	不朽放逐者
Undying Patrician	不朽贵族
Undying Ravager	不朽破坏者
Undying Shade	不朽之影
Undying Shredder	不朽撕裂者
Undying Socialite	不死贵族
Undying Student	不朽学徒
Undying Subject	回复石像
Undying Untouchable	不朽戒士
Undying Worker	不朽工人
Undying Wretch	不朽卑贱者
Unearthed Berserker	掘出的狂战士
Unearthed Crawler	掘出的爬行者
Unearthed Icebearer	掘出的冰巫
Unearthed Rampager	掘出的莽夫
Unearthed Runecaster	掘出的宝石匠
Unearthed Skeletal Archer	掘出的骨弓手
Unearthed Skeletal Swordsman	掘出的骨剑士
Unearthed Skeletal Warrior	掘出的骨武士
Unearthed Soldier	掘出的士兵
Unearthed Urchin	掘出的顽童
Unearthed Zombie	掘出的灵柩
Unearthly Horror	异界幽惧
Unearthly Skeleton	异界之骨
Unending Fire	不灭烈焰
Unending Frost	不灭寒冰
Unending Lethargy	裂口魔像
Unending Storm	不灭风暴
Ungulath	羊人王恩格拉斯
Unholy Aberration	不洁毒尸
Unholy Relic	不洁圣物
Unholy Sentinel	邪恶哨兵
Unravelling Horror	崩骨
Unresting Bleeder	嗜血无宁枯骨
Unresting Bones	无宁枯骨
Unstable Aberration	爆裂腐尸
Unstable Clot	不稳定的血块
Unstable Devourer	不稳定吞噬者
Unstable Drowned	爆裂浮灵
Unstable Larva	邪口之炎
Unstable Risen	不稳定的复生者
Unstable Tentacle Fiend	不稳定的恶魔触手
Unstable Weta	不稳定的沙螽
Unthinking	无思者
Unwilling Thrall	强迫的奴仆
Uromoti, Architect of Expansion	武罗摩提，扩充建筑师
Uruk Baleh	厄罗克巴拉
Utula	尤图拉
Utula, Stone and Steel	坚若磐石尤图拉
Uul-Netol's Pet	乌尔尼多之宠
Uul-Netol's Trophy	乌尔尼多之珍藏
Uul-Netol, Unburdened Flesh	截载者‧乌尔尼多
Uzar, the Second Experiment	二号实验品乌扎尔
Vaal Advocate	瓦尔拥护者
Vaal Arsonist	瓦尔之炎
Vaal Automaton	瓦尔神兵
Vaal Bloodletter	瓦尔放血者
Vaal Bone Warden	瓦尔灵骸守卫
Vaal Chest	瓦尔宝箱
Vaal Construct	瓦尔创造物
Vaal Fallen	瓦尔堕灵
Vaal Fanatic	瓦尔虔信者
Vaal Flame Guardian	瓦尔火炎守护者
Vaal Flesh Merchant	瓦尔血肉商人
Vaal Frost Guardian	瓦尔冰霜守护者
Vaal Frostguard	瓦尔冰霜之卫
Vaal Gargantuan	瓦尔巨人
Vaal Manifestation	瓦尔复生体
Vaal Memory	瓦尔记忆
Vaal Oversoul	瓦尔超灵
Vaal Recluse	瓦尔遗灵
Vaal Saucer Turret	瓦尔碟型炮塔
Vaal Serpent	瓦尔巨蛇
Vaal Skinner	瓦尔剥皮者
Vaal Slayer	瓦尔穿魂之弦
Vaal Soul	瓦尔之灵
Vaal Thunderguard	瓦尔雷电之卫
Vaal Totem	瓦尔图腾
Vaal Unknowable	瓦尔迷惘之灵
Vaal Unspeakable	瓦尔秘语之灵
Vaal Unthinkable	瓦尔禁思之灵
Vaal War Hoard	瓦尔战争秘术箱
Vaal Wardog	瓦尔战犬
Vaal Zealot	瓦尔狂热者
Vaal-Infused Totem	瓦尔灌注图腾
Vagan	瓦甘
Vagan's Companion	瓦甘的盟友
Vakali Totem	瓦卡里图腾
Vanguard Archer	先锋弓箭手
Vanguard Footsoldier	先锋步兵
Vanth Agiel	逢斯·阿吉尔
Varakath, the Waxen	蜡像瓦拉卡斯
Varhesh, Shimmering Aberration	微光巨侍法赫西
Vassal of Inti	印提之奴
Vault Custodian	宝库看护者
Vault Guardian	宝库守护者
Vault Hunter	宝库猎者
Vault Protector	宝库守护者
Vaulting Croaker	跃影宝石蛙
Velka, the Tide Witch	维尔卡，潮汐女巫
Venarius	维纳留斯
Vendigo	温迪戈
Vengeful Blood	复仇之血
Vengeful Soul	复仇之魂
Venmur the Bloodgrin	血齿温姆
Venomous Spawn	剧毒海虫
Ventarus	泛塔鲁斯
Veritania, The Redeemer	救赎者维利塔妮娅
Vessel of the Vaal	瓦尔圣器
Vessider, The Unrivaled	蛮人凡瑟德
Vexillum Immortalis	不朽战旗
Vexing Archer	咒灵射手
Vibrant Chimeral	巨震龙蜥
Vibrant Gargoyle	醒目石像鬼
Vic Vox	维克·沃克斯
Vicious Hound	狠毒猎犬
Vicious Memory	狠毒回忆
Vicious Parasite	黏滞寄生虫
Vicious Serpent	恶毒巨蛇
Vicious Vine	恶毒蔓藤
Vickas Giantbone	巨骨维卡司
Vilenta	薇伦塔
Vilislatha	威利斯拉萨
Vinderi	温德利
Vine Hammer	蔓藤之锤
Vinny Vox	文森·沃克斯
Violator	违法者
Viper Napuatzi	蝰蛇娜帕齐
Virulent Spider	致命巨蛛
Visceris	瓦瑟瑞斯
Vision of Justice	正义之视
Vivid Abberarach	活性纺纱
Vivid Arachnid	活性利蛛
Vivid Devourer	活性吞噬
Vivid Leech	活性水蛭
Vivid Nestback	活性巢背
Vivid Parasite	活性寄生
Vivid Razorleg	活性刃肢
Vivid Sapsucker	活性浆虫
Vivid Scorpion	活性蝎子
Vivid Striketail	活性利尾
Vivid Thornweaver	活性荆蛛
Vivid Vulture	活性秃鹰
Vivid Watcher	活性哨兵
Vivid Weta	活性巨虫
Vivid Whipleg	活性鞭肢
Void Anomaly	虚空之异
Void Construct	虚空造物
Void Flayer	虚空剥皮者
Void Jaguar	虚空迅捷豹
Void Remnant	虚空余罪
Void Skulker	虚空潜伏者
Void Spawn	虚空造物
Void Sphere	虚空灵球
Voidbearer	虚影炎兽
Voidscream	虚空之吼
Volatile	无常
Volatile Anomaly	异动奇点
Volatile Awakened	觉醒之物
Volatile Core	熔岩核心
Volatile Fire	动荡之火
Volatile Ice	冰息
Volatile Orchard	无常果实
Volatile Phantasm	动荡幽魂
Volatile Poison	动荡之毒
Volatile Skeleton	爆炸白骨
Volatile Tome	不稳定之书
Volcanic Golem	火山魔像
Volcanus	无尽之炎
Volkuur's Flameguard	福克烈焰卫士
Volkuur's Frostguard	福克的冰霜卫士
Volkuur's Stormguard	福克风暴卫士
Volkuur, the Unbreathing Queen	无息女皇福库尔
Voll's Fallen	福尔堕灵
Voll's Vanguard	福尔的先锋
Voll, Emperor of Purity	帝王福尔
Voltaic Attendant	电涌侍从
Voodoo Pole	巫毒柱
Vorana Volatile	无常沃拉娜
Vorana, Last to Fall	坚持到底的沃拉娜
Vorici	瓦里西
Vortex	灵旋
Vruun, Marshal of Xesht	弗伦，薛斯的元帅
Wailing Widow	报丧女妖
Walking Forge	移动熔炉
Wall	墙壁
Wandering Eye	乱眼
War Fowl	战斗巨禽
War Hound	战争猎犬
War Rakango	战争拉康苟
Warcaller	战争司号
Warlord	督军
Warmonger	好战之灵
Warped Reflection	曲空反射
Warped Regurgitator	奥瑞亚的魔卫
Warping Totem	图腾:空间
Wart Arach	多瘤魔蛛
Wasp	黄蜂
Waste Lurcher	废水混种
Wasteland Guardian	废土守卫者
Wasteland Outrider	废土骑手
Wasteland Scout	废土斥候
Weathered Watchman	风化的守望者
Webbed Spider	织网巨蛛
Well Creeper	健硕爬行兽
Wellwing	魔翼
Wellwing Matriarch	魔翼女酋
Weta Hatchling	巨虫幼崽
Wha	画
Whipleg Arachnid	鞭足异蛛
Whipping Miscreation	古灵实验者:长鞭
Whisperer's Attendant	暗影女王侍从
Whispering Spiral	低语魔暴
Whispering Tome	轻语之卷
Whispering Totem	细语图腾
Wicker Man	诡异行者
Wide-eyed Assemblage	乱眼聚合物
Widow's Hatchling	带翅寡妇
Widow's Skitterer	迷你寡妇
Wild Ape	荒野猿猴
Wild Brambleback	荒野荆背
Wild Bristle Matron	荒野母兽
Wild Bristlebeast	荒野鬃兽
Wild Chieftain	荒野头领
Wild Chimeral	野生龙蜥
Wild Hatchling	荒野雏鸟
Wild Hellion	荒野幼狼
Wild Hellion Alpha	荒野头狼
Wild Homunculus	荒野幼猴
Wild Infestation Queen	荒野疫后
Wild Rhex	野性凶鸟
Wild Snap Hound	荒野灵犬
Wild Spikeback	荒野钉背
Wild Thornmaw	荒野荆喉
Wild Thornwolf	荒野荆狼
Wild Ursaling	荒野幼熊
Wildwood Abomination	荒林憎恶
Wildwood Wasp	荒林狂蜂
Wildwood Werewolf	荒林狼人
Wildwood Wolf	荒林凶狼
Wilorin Demontamer	恶魔驯服者维洛零
Window Shard	疾风残骨
Winged Synthete	展翼的融合体
Winged Viper	羽翼蝰蛇
Winterfang	霜牙
Wiraq, the Impaler	暗影维拉库
Wiraqucha, Ancient Guardian	远古守卫者维拉库查
Witch of the Cauldron	冥缶之巫
Wither Daemon	凋谢恶魔
Withered Husk	旱皮腐尸
Woad, Mockery of Man	模仿之人沃德
Wolf	狼
Wolf of the First Ones	先祖狼神
Wolfpack Guard	狼群守卫
Wolfpack Ranger	狼群游侠
Wonderwalker	奇迹修士
Woods Ursa	丛林之爪
World Shatterer	世界击碎者
Worshipper of Bameth	巴曼斯信徒
Wraith	凶灵
Wrapped Nobleman	贵族遗体
Wretched Defiler	扭曲渎神者
Wrigglechaw	残酷尖牙
Wriggling Horror	蠕行恐兽
Wriggling Toad	蠕动蟾蜍
Writhing Worm	蠕虫
Wrought Crawler	精良爬行者
Wrought Decapitator	锻造斩首者
Wrought Flamecore	锻生烈焰之核
Wrought Reaver	锻造锐锋者
Wrought Stormcore	锻生风暴之核
Wrought Strider	锻生缓行使者
Wrought Voidcore	锻生虚空之核
Wrought Wintercore	锻生寒冬之核
Xandro Blooddrinker	饮血者山卓
Xenathar, Templar Reaper	圣堂死神泽纳塔尔
Xesht-Ula, the Open Hand	开放之手薛乌勒
Xian Song	宋仙
Xipocado, Royal Architect	皇家建筑师夏波卡多
Xixic, High Necromancer	首席操灵者希西克
Xopec, Architect of Power	肖佩克，能量建筑师
Xoph's Favoured	索伏的青睐
Xoph's Loyal	索伏的忠诚
Xoph, Dark Embers	黑暗余烬‧索伏
Xuatl, Cutting Wind	棕背博尔特
Y'ara'az	伊亚拉兹
Yeena, Aspect of the Fox	狐面伊娜
Yorishi, Aurora-sage	暮光信徒悠利希
Young Needle Arach	幼年针腿魔蛛
Young Saqawine Rhex	稚嫩的苍空凶鸟
Young Saqawine Vulture	稚嫩的苍空秃鹰
Yriel, the Feral Lord	野兽之王伊瑞
Ystral, Winter Stalker	冬日潜行者伊斯特瑞
Yugul, Reflection of Terror	恐惧之源 尤格尔
Zacharie Desmarais	迪斯马雷斯
Zalatl, Architect of Thaumaturgy	扎拉迪，奇术建筑师
Zana, Master Cartographer	制图大师札娜
Zantipi, Architect of Concealment	赞提佩，洪流建筑师
Zealot of Tzteosh	提耶须狂徒
Zilquapa, Architect of the Breach	齐尔夸帕，裂隙建筑师
Zombie Rhoa	腐败恐喙
Zorath, Vile Assembled	佐拉斯，恶孽合体
Zorioc, the Storm	暴风之兆佐里欧克
placeholder boss	路霸
";

    static Dictionary<string, string>? items, monsters;

    /// <summary>The name to print: the official Chinese one in Chinese mode, the original otherwise.</summary>
    internal static string Name(string name)
    {
        if (!DeathRecapLang.Zh) return name;
        items ??= Split(Items);
        if (items.TryGetValue(name, out string? zh)) return zh;
        monsters ??= Split(Monsters);
        return monsters.TryGetValue(name, out string? monster) ? monster : name;
    }

    static Dictionary<string, string> Split(string raw)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in raw.Split('\n'))
        {
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            map[line[..tab]] = line[(tab + 1)..];
        }
        return map;
    }
}
