using Godot;
using System.Collections.Generic;

// CC0 art used by the cards: Kenney "Board Game Icons" and "Game Icons Fighter
// Expansion" (kenney.nl, CC0) plus a Kenney parchment texture for the paper.
// The files live in assets/cards/icons.
public static class CardArt
{
    private static readonly Dictionary<string, Texture2D> Cache = new();

    public static Texture2D Load(string name)
    {
        if (Cache.TryGetValue(name, out var cached)) return cached;
        var path = "res://assets/cards/icons/" + name + ".png";
        var texture = ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
        Cache[name] = texture;
        return texture;
    }

    public static Texture2D Parchment => Load("parchment");

    // The picture that sits in the card medallion.
    public static Texture2D Icon(CardDef card)
    {
        return card == null ? null : Load(IconName(card.Key));
    }

    public static string IconName(string key)
    {
        switch (key)
        {
            case "jab": return "punchCircle";
            case "kick": return "kickHigh";
            case "guard": return "shield";
            case "dodge": return "arrow_right_curve";
            case "power": return "punchHigh";
            case "bat": return "sword";

            case "sear": return "fire";
            case "spit": return "bow";
            case "iron": return "punchLow";
            case "salsa": return "arrow_diagonal";
            case "tornado": return "arrow_rotate";
            case "guac": return "flask_full";
            case "splat": return "exploding";
            case "squeeze": return "arrow_diagonal_cross";
            case "quake": return "arrow_cross";
            case "bone": return "arrow_clockwise";
            case "grease": return "arrow_horizontal";
            case "bite": return "skull";
            case "butter": return "pouch";
            case "flip": return "arrow_counterclockwise";
            case "syrup": return "hourglass";
            case "fish": return "direction_e";
            case "ice": return "arrow_right";
            case "storm": return "exploding";
            case "laser": return "card_target";
            case "blink": return "arrow_diagonal";
            case "stare": return "crown_a";
            case "throw": return "sword";
            case "verdict": return "crown_a";
            case "slam": return "arrow_cross";
            default: return "punchCircle";
        }
    }
}
