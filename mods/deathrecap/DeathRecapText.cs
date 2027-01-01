using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalExile.Mods.DeathRecap;

/// <summary>Formats canonical death-recap data for server chat or the client panel.</summary>
public static class DeathRecapText
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["Ignited"] = "点燃", ["Frozen"] = "冰冻", ["Bleeding"] = "流血", ["Decay"] = "衰败",
        ["Intimidated (10%)"] = "威吓（10%）", ["Unnerved (10%)"] = "畏惧（10%）",
        ["Covered in Ash (20%)"] = "灰烬缠身（20%）", ["Covered in Frost (20%)"] = "冰霜缠身（20%）",
        ["Blinded (20%)"] = "致盲（20%）", ["Debilitated"] = "虚弱",
        ["Fire Exposure"] = "火焰曝露", ["Cold Exposure"] = "冰霜曝露", ["Lightning Exposure"] = "闪电曝露",
        ["Vulnerability"] = "脆弱", ["Temporal Chains"] = "时空锁链", ["Enfeeble"] = "衰弱",
        ["Elemental Weakness"] = "元素要害", ["Flammability"] = "易燃", ["Frostbite"] = "冻伤",
        ["Conductivity"] = "导电", ["Despair"] = "绝望", ["Punishment"] = "惩罚", ["Silence"] = "沉默",
        ["Marked for Death (50%)"] = "死亡标记（50%）", ["Burning Ground"] = "燃烧地面",
        ["Caustic Ground"] = "腐蚀地面", ["Desecrated Ground"] = "亵渎地面",
        ["Chilled Ground"] = "冰缓地面", ["Shocked Ground"] = "感电地面",
        ["Corrupted Blood"] = "腐化之血", ["Poisoned"] = "中毒",
    };

    static readonly Dictionary<string, string> LineText = new(StringComparer.Ordinal)
    {
        ["Fire damage over time"] = "火焰持续伤害", ["Chaos damage over time"] = "混沌持续伤害",
        ["Cannot act"] = "无法行动", ["30% reduced Movement Speed"] = "移动速度降低 30%",
        ["10% increased Attack Damage taken"] = "承受攻击伤害提高 10%",
        ["10% increased Spell Damage taken"] = "承受法术伤害提高 10%",
        ["20% increased Fire Damage taken"] = "承受火焰伤害提高 20%",
        ["20% less Movement Speed"] = "移动速度更少 20%",
        ["20% increased Cold Damage taken"] = "承受冰霜伤害提高 20%",
        ["20% less Accuracy & Evasion"] = "命中与闪避更少 20%",
        ["10% less Damage dealt"] = "造成的伤害更少 10%",
        ["Reduced Fire Resistance"] = "火焰抗性降低", ["Reduced Cold Resistance"] = "冰霜抗性降低",
        ["Reduced Lightning Resistance"] = "闪电抗性降低", ["Reduced Chaos Resistance"] = "混沌抗性降低",
        ["Increased Physical Damage taken"] = "承受物理伤害提高", ["Reduced Action Speed"] = "行动速度降低",
        ["Reduced Accuracy, Crit & Damage"] = "命中、暴击与伤害降低",
        ["Reduced Elemental Resistances"] = "元素抗性降低",
        ["Increased Damage taken on Low Life"] = "低血时承受伤害提高",
        ["Cannot cast Spells or Warcries"] = "无法施放法术或战吼",
        ["50% increased Damage taken"] = "承受伤害提高 50%", ["Cursed"] = "被诅咒",
        ["Increased Damage taken"] = "承受伤害提高",
        ["Active debuff"] = "生效中的减益",
    };

    static readonly Dictionary<string, string> Parenthesized = new(StringComparer.Ordinal)
    {
        ["Chilled"] = "冰缓", ["Shocked"] = "感电", ["Scorched"] = "焦灼", ["Sapped"] = "精疲力尽",
        ["Blinded"] = "致盲", ["Crushed"] = "碾压", ["Maimed"] = "残废", ["Hindered"] = "阻碍",
        ["Withered"] = "凋零", ["Fire Exposure"] = "火焰曝露", ["Cold Exposure"] = "冰霜曝露",
        ["Lightning Exposure"] = "闪电曝露", ["Vulnerability"] = "脆弱",
        ["Temporal Chains"] = "时空锁链", ["Elemental Weakness"] = "元素要害",
        ["Flammability"] = "易燃", ["Frostbite"] = "冻伤", ["Conductivity"] = "导电",
        ["Despair"] = "绝望", ["Chilled Ground"] = "冰缓地面",
    };

    static readonly Dictionary<string, string> ResistanceTypes = new(StringComparer.Ordinal)
    {
        ["Physical"] = "物理", ["Fire"] = "火焰", ["Cold"] = "冰霜", ["Lightning"] = "闪电", ["Chaos"] = "混沌",
    };

    static readonly Regex DamageOverTime = new(@"^(\d[\d,]*) (Physical|Fire|Cold|Lightning|Chaos) per second$", RegexOptions.Compiled);
    static readonly Regex SecondsRemaining = new(@"^([\d.]+)s remaining$", RegexOptions.Compiled);
    static readonly Regex Stacks = new(@"^(\d+) stacks?$", RegexOptions.Compiled);
    static readonly Regex ParenthesizedNumber = new(@"^(.+) \(([+-]?[\d.]+)%\)$", RegexOptions.Compiled);
    static readonly Regex NameWithStacksAndPercent = new(@"^(.+) x(\d+) \(([+-]?[\d.]+)%\)$", RegexOptions.Compiled);
    static readonly Regex NameWithStacks = new(@"^(.+) x(\d+)$", RegexOptions.Compiled);
    static readonly Regex Percent = new(@"^([+-]?[\d.]+)% (.+)$", RegexOptions.Compiled);
    static readonly Regex MinusResistance = new(@"^-([\d.]+)% (Fire|Cold|Lightning|Chaos) Resistance$", RegexOptions.Compiled);
    static readonly Regex MinusElementalResistances = new(@"^-([\d.]+)% to Elemental Resistances$", RegexOptions.Compiled);
    static readonly Regex PlusCritTaken = new(@"^\+([\d.]+)% Critical Strike Chance taken$", RegexOptions.Compiled);
    static readonly Regex PhysicalReduction = new(@"^-([\d.]+)% Physical Damage Reduction$", RegexOptions.Compiled);
    static readonly Regex BrittleName = new(@"^Brittle \(\+([\d.]+)%\)$", RegexOptions.Compiled);

    /// <summary>The attacker as shown: its name in the display language, marked when the damage was dealt back to the
    /// player's own hits.</summary>
    public static string AttackerName(string name, bool reflected, bool zh, Func<string, string>? monsterName = null)
    {
        string shown = name == DeathRecapProtocol.SelfName ? zh ? "自己" : name
            : monsterName is null ? name : monsterName(name);
        return reflected ? shown + ReflectedMark(zh) : shown;
    }

    public static string ReflectedMark(bool zh) => zh ? "（反射）" : " (reflected)";

    public static string FormatKillingBlow(DeathRecapKillingBlow? killing, bool zh, Func<string, string>? monsterName = null)
    {
        if (killing is null || killing.Kind == "none")
            return zh ? "没有伤害记录" : "No damage recorded";
        string atk = AttackerName(killing.Attacker, killing.Reflected, zh, monsterName);
        if (killing.Kind == "dot")
        {
            string type = DeathRecapProtocol.TypeName(killing.Type, zh);
            return zh
                ? string.Create(Inv, $"未记录到致命一击。最后一次持续伤害：{killing.Amount:N0} {type}")
                : string.Create(Inv, $"Killing blow not recorded. Last damage over time: {killing.Amount:N0} {type}");
        }
        string label = zh
            ? (killing.Kind == "hit" ? "致命一击" : "未记录到致命一击。最后一次命中")
            : (killing.Kind == "hit" ? "Killing blow" : "Killing blow not recorded. Last hit");
        // Chinese punctuation around the type: a half-width pair inside a Chinese sentence reads as a typo.
        bool hasType = (uint)killing.Type < (uint)DeathRecapProtocol.Types.Length;
        string suffix = zh
            ? hasType ? $"（{DeathRecapProtocol.TypeName(killing.Type, true)}）" : ""
            : hasType ? $" ({DeathRecapProtocol.TypeName(killing.Type, false)})" : "";
        return zh
            ? string.Create(Inv, $"{label}：{atk}，{killing.Damage:N0}{suffix}")
            : string.Create(Inv, $"{label}: {atk}, {killing.Damage:N0}{suffix}");
    }

    public static (string Name, string[] Lines) LocalizeDebuff(DeathRecapDebuff debuff, bool zh)
    {
        if (!zh) return (debuff.Name ?? string.Empty, [.. debuff.Lines]);
        string name = string.IsNullOrEmpty(debuff.Name) ? debuff.Name ?? string.Empty : TranslateName(debuff.Name);
        var lines = new string[debuff.Lines.Count];
        for (int i = 0; i < lines.Length; i++) lines[i] = TranslateLine(debuff.Lines[i]);
        return (name, lines);
    }

    static string TranslateName(string name)
    {
        if (Names.TryGetValue(name, out string? exact)) return exact;
        Match brittle = BrittleName.Match(name);
        if (brittle.Success) return $"脆骨（+{brittle.Groups[1].Value}%）";
        Match m = ParenthesizedNumber.Match(name);
        if (m.Success && Parenthesized.TryGetValue(m.Groups[1].Value, out string? p))
            return $"{p}（{m.Groups[2].Value}%）";
        m = NameWithStacksAndPercent.Match(name);
        if (m.Success && Parenthesized.TryGetValue(m.Groups[1].Value, out p))
            return $"{p} x{m.Groups[2].Value}（{m.Groups[3].Value}%）";
        m = NameWithStacks.Match(name);
        if (m.Success && (Names.TryGetValue(m.Groups[1].Value, out string? n) || Parenthesized.TryGetValue(m.Groups[1].Value, out n)))
            return $"{n} x{m.Groups[2].Value}";
        if (name.StartsWith("Debuff #", StringComparison.Ordinal)) return "减益 #" + name["Debuff #".Length..];
        return name;
    }

    static string TranslateLine(string line)
    {
        if (LineText.TryGetValue(line, out string? exact)) return exact;
        Match m = DamageOverTime.Match(line);
        if (m.Success && ResistanceTypes.TryGetValue(m.Groups[2].Value, out string? type))
            return $"每秒 {m.Groups[1].Value} 点{type}伤害";
        m = SecondsRemaining.Match(line);
        if (m.Success) return $"剩余 {m.Groups[1].Value} 秒";
        m = Stacks.Match(line);
        if (m.Success) return $"{m.Groups[1].Value} 层";
        m = MinusResistance.Match(line);
        if (m.Success && ResistanceTypes.TryGetValue(m.Groups[2].Value, out type))
            return $"{type}抗性 -{m.Groups[1].Value}%";
        m = MinusElementalResistances.Match(line);
        if (m.Success) return $"元素抗性 -{m.Groups[1].Value}%";
        m = PlusCritTaken.Match(line);
        if (m.Success) return $"承受暴击率 +{m.Groups[1].Value}%";
        m = PhysicalReduction.Match(line);
        if (m.Success) return $"物理伤害减免 -{m.Groups[1].Value}%";
        m = Percent.Match(line);
        if (m.Success)
        {
            string value = m.Groups[1].Value, rest = m.Groups[2].Value;
            if (rest == "reduced Action Speed") return $"行动速度降低 {value}%";
            if (rest == "less Action Speed") return $"行动速度更少 {value}%";
            if (rest == "increased Damage taken") return $"承受伤害提高 {value}%";
            if (rest == "less Damage dealt") return $"造成的伤害更少 {value}%";
            if (rest == "less Accuracy & Evasion") return $"命中与闪避更少 {value}%";
            if (rest == "reduced Movement Speed") return $"移动速度降低 {value}%";
            if (rest == "increased Physical taken") return $"承受物理伤害提高 {value}%";
            if (rest == "increased Chaos Damage taken") return $"承受混沌伤害提高 {value}%";
            if (rest == "increased Fire Damage taken") return $"承受火焰伤害提高 {value}%";
            if (rest == "increased Cold Damage taken") return $"承受冰霜伤害提高 {value}%";
            if (rest == "increased Lightning Damage taken") return $"承受闪电伤害提高 {value}%";
            if (rest == "reduced Life Recovery Rate") return $"生命回复速度降低 {value}%";
        }
        return line;
    }
}
