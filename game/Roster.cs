using Godot;
using System.Collections.Generic;

public enum CardKind
{
    Attack,
    Guard,
    Dodge,
    Heal,
    Buff,
    Equip
}

public sealed class CardDef
{
    public string Key = "";
    public string Name = "";
    public CardKind Kind = CardKind.Attack;
    public int Speed;
    public int DamageMin;
    public int DamageMax;
    public int Guard;
    public int Heal;
    public int Cost;
    public int MeterGain;
    public int Buff;          // permanent damage bonus for the rest of the match
    public int EquipBonus;    // temporary damage bonus
    public int EquipMin = 1;  // shortest time the equipment lasts, in rounds
    public int EquipMax = 1;  // longest time the equipment lasts, in rounds
    public string Hint = "";

    public bool IsSpecial => Cost > 0;

    public CardDef Copy()
    {
        return (CardDef)MemberwiseClone();
    }

    public Color KindColor()
    {
        switch (Kind)
        {
            case CardKind.Guard: return new Color("#3d7d9a");
            case CardKind.Dodge: return new Color("#3f7d5a");
            case CardKind.Heal: return new Color("#4d8a4a");
            case CardKind.Buff: return new Color("#8a6a1f");
            case CardKind.Equip: return new Color("#5c4a8a");
            default: return IsSpecial ? new Color("#8a3c63") : new Color("#7a3326");
        }
    }

    // bonus = the damage this fighter adds to every attack right now.
    public string StatLine(int bonus = 0)
    {
        switch (Kind)
        {
            case CardKind.Guard:
                return "BLOCKS " + Guard;
            case CardKind.Dodge:
                return "SPEED " + Speed + " · AVOID";
            case CardKind.Heal:
                return "HEALS " + Heal;
            case CardKind.Buff:
                return "ALL ATTACKS +" + Buff;
            case CardKind.Equip:
                return "+" + EquipBonus + " DMG · " + EquipMin + "-" + EquipMax + " ROUNDS";
            default:
                var low = DamageMin + bonus;
                var high = DamageMax + bonus;
                return "SPEED " + Speed + " · " + (low == high ? low.ToString() : low + "-" + high) + " DMG";
        }
    }
}

public sealed class FighterDef
{
    public string Id = "";
    public string Name = "";
    public string Nick = "";
    public Color Color = Colors.White;
    public string ModelPath = "";
    public int Hp = 100;
    public CardDef[] Specials = System.Array.Empty<CardDef>();

    public List<CardDef> BuildDeck()
    {
        var deck = new List<CardDef>();
        for (var i = 0; i < 5; i++) deck.Add(Cards.Jab.Copy());
        for (var i = 0; i < 3; i++) deck.Add(Cards.Kick.Copy());
        for (var i = 0; i < 3; i++) deck.Add(Cards.Guard.Copy());
        for (var i = 0; i < 2; i++) deck.Add(Cards.Dodge.Copy());
        deck.Add(Cards.PunchUp.Copy());
        deck.Add(Cards.Bat.Copy());
        foreach (var special in Specials) deck.Add(special.Copy());
        return deck;
    }
}

public static class Cards
{
    public static readonly CardDef Jab = new()
    {
        Key = "jab", Name = "Jab", Kind = CardKind.Attack, Speed = 5, DamageMin = 5, DamageMax = 7, Hint = "quick poke"
    };

    public static readonly CardDef Kick = new()
    {
        Key = "kick", Name = "Kick", Kind = CardKind.Attack, Speed = 3, DamageMin = 9, DamageMax = 11, Hint = "heavy boot"
    };

    public static readonly CardDef Guard = new()
    {
        Key = "guard", Name = "Guard", Kind = CardKind.Guard, Guard = 6, MeterGain = 12, Hint = "hold the line"
    };

    public static readonly CardDef Dodge = new()
    {
        Key = "dodge", Name = "Side Step", Kind = CardKind.Dodge, Speed = 6, MeterGain = 8, Hint = "let it whiff"
    };

    public static readonly CardDef PunchUp = new()
    {
        Key = "power", Name = "Punch +1", Kind = CardKind.Buff, Buff = 1, MeterGain = 6, Hint = "all attacks +1 dmg"
    };

    public static readonly CardDef Bat = new()
    {
        Key = "bat", Name = "Bat", Kind = CardKind.Equip, EquipBonus = 2, EquipMin = 1, EquipMax = 3, MeterGain = 6,
        Hint = "extra punch for a while"
    };

    private static CardDef AttackCard(string key, string name, int speed, int min, int max, int cost, string hint)
    {
        return new CardDef
        {
            Key = key, Name = name, Kind = CardKind.Attack,
            Speed = speed, DamageMin = min, DamageMax = max, Cost = cost, Hint = hint
        };
    }

    private static CardDef HealCard(string key, string name, int heal, int cost, string hint)
    {
        return new CardDef
        {
            Key = key, Name = name, Kind = CardKind.Heal, Heal = heal, Cost = cost, Hint = hint
        };
    }

    public static CardDef[][] SpecialSets()
    {
        return new[]
        {
            // steak
            new[] { AttackCard("sear", "Sear Rush", 4, 12, 16, 30, "burning dash punch"), AttackCard("spit", "Grill Spit", 2, 10, 14, 25, "lobbed hot chunk"), AttackCard("iron", "Cast-Iron Uppercut", 6, 14, 18, 35, "launches the foe") },
            // taco
            new[] { AttackCard("salsa", "Salsa Sling", 2, 9, 13, 20, "fast sauce shot"), AttackCard("tornado", "Taco Tornado", 4, 11, 15, 25, "spinning shell charge"), HealCard("guac", "Guac Guard", 16, 35, "heals 16 health") },
            // ketchup
            new[] { AttackCard("splat", "Splat Cannon", 2, 11, 15, 25, "heavy sauce blob"), AttackCard("squeeze", "Squeeze Dash", 5, 9, 13, 20, "bottle rocket tackle"), AttackCard("quake", "Tomato Quake", 1, 13, 17, 30, "ground sauce wave") },
            // drumstick
            new[] { AttackCard("bone", "Bone Boomerang", 2, 10, 14, 25, "thrown bone"), AttackCard("grease", "Grease Slide", 5, 8, 12, 20, "low sliding kick"), AttackCard("bite", "Mega Bite", 6, 15, 19, 35, "chomping anti-air") },
            // pancake
            new[] { AttackCard("butter", "Butter Bomb", 2, 8, 12, 20, "slippery projectile"), AttackCard("flip", "Flapjack Flip", 6, 13, 17, 30, "flipped into the air"), AttackCard("syrup", "Syrup Slick", 1, 10, 14, 25, "sticky ground pool") },
            // penguin
            new[] { AttackCard("fish", "Fish Missile", 2, 10, 14, 25, "icy fish torpedo"), AttackCard("ice", "Ice Slide", 5, 9, 13, 20, "belly slide"), AttackCard("storm", "Blizzard Stomp", 1, 12, 16, 30, "freezing ground slam") },
            // eyefighter
            new[] { AttackCard("laser", "Eye Laser", 3, 8, 12, 20, "fast beam"), AttackCard("blink", "Blink Rush", 6, 11, 15, 25, "teleport tackle"), AttackCard("stare", "Stare Down", 5, 12, 16, 30, "unblinking launch") },
            // banhammer
            new[] { AttackCard("throw", "Hammer Throw", 1, 12, 16, 25, "flying hammer"), AttackCard("verdict", "Judge's Rush", 4, 13, 17, 25, "verdict dash"), AttackCard("slam", "Floor Slam", 1, 14, 18, 35, "thread closed") }
        };
    }
}

public static class Roster
{
    private static FighterDef _def(string id, string name, string nick, string color, int hp, int index)
    {
        return new FighterDef
        {
            Id = id,
            Name = name,
            Nick = nick,
            Color = new Color(color),
            Hp = hp,
            ModelPath = "res://assets/fighters/" + id + "_rigged.glb",
            Specials = Cards.SpecialSets()[index]
        };
    }

    public static readonly List<FighterDef> All = new()
    {
        _def("steak", "STEAK", "The Sirloin Savage", "#e14b3b", 100, 0),
        _def("taco", "COOL TACO", "Shell Shock", "#f2a541", 100, 1),
        _def("ketchup", "KETCHUP", "The Red Menace", "#c8323a", 95, 2),
        _def("drumstick", "DRUMSTICK", "Bone Collector", "#b8743a", 105, 3),
        _def("pancake", "PANCAKE", "Short Stack", "#d9a441", 100, 4),
        _def("penguin", "PENGUIN", "Frozen Assets", "#6fd0e8", 110, 5),
        _def("eyefighter", "EYE FIGHTER", "The Stare", "#a06bff", 92, 6),
        _def("banhammer", "BAN HAMMER", "The Moderator", "#8e9bb3", 108, 7)
    };

    public static FighterDef ById(string id)
    {
        return All.Find(f => f.Id == id) ?? All[0];
    }
}
