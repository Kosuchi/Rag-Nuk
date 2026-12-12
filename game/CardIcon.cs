using Godot;
using System.Collections.Generic;

public enum CardIconKind
{
    Fist,
    Boot,
    Shield,
    Swoosh,
    Flame,
    Orb,
    Arrow,
    UpArrow,
    Rings,
    Cross,
    Fish,
    Eye,
    Hammer,
    Bolt,
    Power,
    Bat
}

// Small vector icon drawn on each card so the hand reads at a glance.
public partial class CardIcon : Control
{
    public CardIconKind Kind = CardIconKind.Fist;
    public Color Accent = Colors.White;
    public Texture2D Art;   // CC0 picture; drawn instead of the vector shapes when set

    private static readonly Color Ink = new Color("#f7eeda");
    private static readonly Color Cut = new Color(0.17f, 0.07f, 0.05f);

    public override void _Draw()
    {
        if (Art != null)
        {
            var side = Mathf.Min(Size.X, Size.Y) * 0.9f;
            var rect = new Rect2((Size - new Vector2(side, side)) * 0.5f, new Vector2(side, side));
            DrawTextureRect(Art, rect, false, Ink);
            return;
        }

        var center = Size * 0.5f;
        var radius = Mathf.Min(Mathf.Min(Size.X, Size.Y) * 0.42f, 30f);
        DrawCircle(center, radius * 1.18f, new Color(0f, 0f, 0f, 0.26f));

        switch (Kind)
        {
            case CardIconKind.Fist: DrawFist(center, radius); break;
            case CardIconKind.Boot: DrawBoot(center, radius); break;
            case CardIconKind.Shield: DrawShield(center, radius); break;
            case CardIconKind.Swoosh: DrawSwoosh(center, radius); break;
            case CardIconKind.Flame: DrawFlame(center, radius); break;
            case CardIconKind.Orb: DrawOrb(center, radius); break;
            case CardIconKind.Arrow: DrawArrow(center, radius); break;
            case CardIconKind.UpArrow: DrawUpArrow(center, radius); break;
            case CardIconKind.Rings: DrawRings(center, radius); break;
            case CardIconKind.Cross: DrawCross(center, radius); break;
            case CardIconKind.Fish: DrawFish(center, radius); break;
            case CardIconKind.Eye: DrawEye(center, radius); break;
            case CardIconKind.Hammer: DrawHammer(center, radius); break;
            case CardIconKind.Bolt: DrawBolt(center, radius); break;
            case CardIconKind.Power: DrawPower(center, radius); break;
            case CardIconKind.Bat: DrawBat(center, radius); break;
        }
    }

    private void Poly(Vector2 center, float radius, Color color, params float[] xy)
    {
        var points = new Vector2[xy.Length / 2];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = center + new Vector2(xy[i * 2], xy[i * 2 + 1]) * radius;
        }
        DrawColoredPolygon(points, color);
    }

    // A closed fist: four knuckles, dark gaps between the fingers, a wrist below.
    private void DrawFist(Vector2 c, float r)
    {
        var width = r * 1.24f;
        var height = r * 0.78f;
        var top = c.Y - r * 0.22f;
        var left = c.X - width / 2f;

        DrawRect(new Rect2(left, top, width, height), Ink);
        for (var i = 0; i < 4; i++)
        {
            var x = left + width * (i + 0.5f) / 4f;
            DrawCircle(new Vector2(x, top), width / 8f, Ink);
        }
        for (var i = 1; i < 4; i++)
        {
            var x = left + width * i / 4f;
            DrawLine(new Vector2(x, top - width / 8f), new Vector2(x, top + height * 0.62f), Cut, 2f);
        }
        DrawLine(new Vector2(left, top + height * 0.62f), new Vector2(left + width, top + height * 0.62f), Cut, 2f);
        DrawRect(new Rect2(c.X - width * 0.26f, top + height, width * 0.52f, r * 0.3f), Ink);
    }

    // A side-on boot: shaft, foot, dark sole and a heel.
    private void DrawBoot(Vector2 c, float r)
    {
        Poly(c, r, Ink, -0.5f, -0.72f, 0.04f, -0.72f, 0.04f, 0.02f, 0.58f, 0.02f, 0.62f, 0.28f, 0.62f, 0.44f, -0.5f, 0.44f);
        DrawLine(c + new Vector2(-0.5f, 0.44f) * r, c + new Vector2(0.62f, 0.44f) * r, Cut, 3f, true);
        DrawRect(new Rect2(c.X - r * 0.5f, c.Y + r * 0.44f, r * 0.3f, r * 0.16f), Ink);
        DrawLine(c + new Vector2(-0.5f, 0.02f) * r, c + new Vector2(0.04f, 0.02f) * r, Cut, 2f, true);
    }

    private void DrawShield(Vector2 c, float r)
    {
        Poly(c, r, Ink, -0.55f, -0.6f, 0.55f, -0.6f, 0.55f, 0.05f, 0f, 0.65f, -0.55f, 0.05f);
        DrawLine(c + new Vector2(0f, -0.4f) * r, c + new Vector2(0f, 0.32f) * r, Cut, 3f, true);
    }

    // Two chevrons: step aside, fast.
    private void DrawSwoosh(Vector2 c, float r)
    {
        for (var i = 0; i < 2; i++)
        {
            var x = c.X - r * 0.42f + i * r * 0.48f;
            var points = new[]
            {
                new Vector2(x - r * 0.16f, c.Y - r * 0.44f),
                new Vector2(x + r * 0.2f, c.Y),
                new Vector2(x - r * 0.16f, c.Y + r * 0.44f)
            };
            DrawPolyline(points, Ink, 5f, true);
        }
    }

    // A flame with a dark inner tongue so the shape does not read as a leaf.
    private void DrawFlame(Vector2 c, float r)
    {
        Poly(c, r, Ink, 0f, -0.82f, 0.4f, -0.16f, 0.44f, 0.24f, 0.24f, 0.55f, 0f, 0.64f, -0.24f, 0.55f, -0.44f, 0.24f, -0.4f, -0.16f);
        Poly(c, r, Cut, 0f, -0.3f, 0.17f, 0.06f, 0.16f, 0.32f, 0f, 0.46f, -0.16f, 0.32f, -0.17f, 0.06f);
    }

    // A flying ball with speed lines behind it.
    private void DrawOrb(Vector2 c, float r)
    {
        DrawLine(c + new Vector2(-0.82f, -0.2f) * r, c + new Vector2(-0.5f, -0.2f) * r, Ink, 3f, true);
        DrawLine(c + new Vector2(-0.9f, 0.2f) * r, c + new Vector2(-0.55f, 0.2f) * r, Ink, 3f, true);
        DrawCircle(c + new Vector2(0.12f, 0f) * r, r * 0.52f, Ink);
        DrawArc(c + new Vector2(0.12f, 0f) * r, r * 0.52f, 0f, Mathf.Tau, 24, Cut, 2f, true);
        DrawCircle(c + new Vector2(-0.04f, -0.16f) * r, r * 0.1f, Accent);
    }

    private void DrawArrow(Vector2 c, float r)
    {
        DrawLine(c + new Vector2(-0.6f, 0f) * r, c + new Vector2(0.28f, 0f) * r, Ink, 5f, true);
        Poly(c, r, Ink, 0.28f, -0.36f, 0.75f, 0f, 0.28f, 0.36f);
    }

    private void DrawUpArrow(Vector2 c, float r)
    {
        DrawLine(c + new Vector2(0f, 0.6f) * r, c + new Vector2(0f, -0.26f) * r, Ink, 5f, true);
        Poly(c, r, Ink, -0.36f, -0.26f, 0f, -0.75f, 0.36f, -0.26f);
    }

    private void DrawRings(Vector2 c, float r)
    {
        DrawArc(c, r * 0.3f, 0f, Mathf.Tau, 20, Ink, 3f, true);
        DrawArc(c, r * 0.58f, 0f, Mathf.Tau, 24, Ink, 3f, true);
        DrawArc(c, r * 0.86f, 0f, Mathf.Tau, 28, Ink, 3f, true);
    }

    private void DrawCross(Vector2 c, float r)
    {
        DrawRect(new Rect2(c.X - r * 0.16f, c.Y - r * 0.6f, r * 0.32f, r * 1.2f), Ink);
        DrawRect(new Rect2(c.X - r * 0.6f, c.Y - r * 0.16f, r * 1.2f, r * 0.32f), Ink);
    }

    private void DrawFish(Vector2 c, float r)
    {
        var points = new List<Vector2>();
        for (var i = 0; i < 16; i++)
        {
            var angle = Mathf.Tau * i / 16f;
            points.Add(c + new Vector2(Mathf.Cos(angle) * 0.62f, Mathf.Sin(angle) * 0.38f) * r);
        }
        DrawColoredPolygon(points.ToArray(), Ink);
        Poly(c, r, Ink, -0.5f, 0f, -0.92f, -0.32f, -0.92f, 0.32f);
        DrawCircle(c + new Vector2(0.32f, -0.06f) * r, r * 0.09f, Cut);
    }

    private void DrawEye(Vector2 c, float r)
    {
        Poly(c, r, Ink, -0.75f, 0f, -0.4f, -0.34f, 0f, -0.44f, 0.4f, -0.34f, 0.75f, 0f, 0.4f, 0.34f, 0f, 0.44f, -0.4f, 0.34f);
        DrawCircle(c, r * 0.28f, Cut);
        DrawCircle(c, r * 0.11f, Ink);
    }

    // A mallet held at an angle: handle from lower left, head across the top right.
    private void DrawHammer(Vector2 c, float r)
    {
        var handle = new Vector2(0.72f, -0.9f).Normalized();
        var head = new Vector2(0.9f, 0.72f).Normalized();

        DrawLine(c - handle * r * 0.62f, c + handle * r * 0.2f, Ink, 6f, true);

        var hc = c + handle * r * 0.34f;
        var a = hc + head * r * 0.52f + handle * r * 0.17f;
        var b = hc + head * r * 0.52f - handle * r * 0.17f;
        var d = hc - head * r * 0.52f - handle * r * 0.17f;
        var e = hc - head * r * 0.52f + handle * r * 0.17f;
        DrawColoredPolygon(new[] { a, b, d, e }, Ink);
        DrawLine(hc - head * r * 0.52f, hc + head * r * 0.52f, Cut, 2f, true);
    }

    private void DrawBolt(Vector2 c, float r)
    {
        Poly(c, r, Ink, 0.15f, -0.75f, -0.35f, 0.05f, -0.05f, 0.05f, -0.15f, 0.75f, 0.4f, -0.1f, 0.1f, -0.1f);
    }

    // A four point sparkle: a power up.
    private void DrawPower(Vector2 c, float r)
    {
        Poly(c, r, Ink, 0f, -0.85f, 0.18f, -0.18f, 0.85f, 0f, 0.18f, 0.18f, 0f, 0.85f, -0.18f, 0.18f, -0.85f, 0f, -0.18f, -0.18f);
        DrawCircle(c, r * 0.16f, Cut);
    }

    // A club: thin handle at the lower left, fat head at the upper right.
    private void DrawBat(Vector2 c, float r)
    {
        var dir = new Vector2(0.72f, -0.9f).Normalized();
        var side = new Vector2(-dir.Y, dir.X);

        DrawLine(c - dir * r * 0.72f, c - dir * r * 0.1f, Ink, 5f, true);

        var basePoint = c - dir * r * 0.14f;
        var tip = c + dir * r * 0.66f;
        DrawColoredPolygon(new[]
        {
            basePoint + side * r * 0.11f,
            tip + side * r * 0.24f,
            tip - side * r * 0.24f,
            basePoint - side * r * 0.11f
        }, Ink);
        DrawCircle(tip, r * 0.24f, Ink);
        DrawLine(basePoint + side * r * 0.11f, basePoint - side * r * 0.11f, Cut, 2f, true);
    }
}

public static class CardIcons
{
    public static CardIconKind For(CardDef card)
    {
        switch (card.Key)
        {
            case "jab": return CardIconKind.Fist;
            case "kick": return CardIconKind.Boot;
            case "guard": return CardIconKind.Shield;
            case "dodge": return CardIconKind.Swoosh;
            case "sear": return CardIconKind.Flame;
            case "spit": return CardIconKind.Orb;
            case "iron": return CardIconKind.UpArrow;
            case "salsa": return CardIconKind.Orb;
            case "tornado": return CardIconKind.Arrow;
            case "guac": return CardIconKind.Cross;
            case "splat": return CardIconKind.Orb;
            case "squeeze": return CardIconKind.Arrow;
            case "quake": return CardIconKind.Rings;
            case "bone": return CardIconKind.Orb;
            case "grease": return CardIconKind.Arrow;
            case "bite": return CardIconKind.UpArrow;
            case "butter": return CardIconKind.Orb;
            case "flip": return CardIconKind.UpArrow;
            case "syrup": return CardIconKind.Rings;
            case "fish": return CardIconKind.Fish;
            case "ice": return CardIconKind.Arrow;
            case "storm": return CardIconKind.Rings;
            case "laser": return CardIconKind.Eye;
            case "blink": return CardIconKind.Bolt;
            case "stare": return CardIconKind.UpArrow;
            case "throw": return CardIconKind.Hammer;
            case "verdict": return CardIconKind.Arrow;
            case "slam": return CardIconKind.Rings;
            case "power": return CardIconKind.Power;
            case "bat": return CardIconKind.Bat;
            default: return CardIconKind.Orb;
        }
    }
}
