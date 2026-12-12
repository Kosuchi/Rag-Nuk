using Godot;
using System;

// One card drawn in full: dark frame, parchment paper, medallion with a CC0
// picture, name, numbers and the cost gem. Used for the hand.
public partial class CardFace : Control
{
    public CardDef Card;
    public Color Accent = Colors.White;
    public int Bonus;
    public bool Affordable = true;

    public event Action Pressed;

    private bool _hover;
    private bool _held;

    private static readonly Color InkDark = new(0.16f, 0.10f, 0.07f);
    private static readonly Color InkStat = new(0.48f, 0.16f, 0.08f);
    private static readonly Color InkSoft = new(0.36f, 0.28f, 0.22f);
    private static readonly Color Cream = new(0.97f, 0.93f, 0.84f);
    private static readonly Color Gold = new(0.85f, 0.70f, 0.36f);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = Affordable ? CursorShape.PointingHand : CursorShape.Arrow;
        MouseEntered += OnMouseEnter;
        MouseExited += OnMouseExit;
    }

    private void OnMouseEnter()
    {
        _hover = true;
        QueueRedraw();
    }

    private void OnMouseExit()
    {
        _hover = false;
        _held = false;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (!Affordable || Card == null) return;

        if (@event is InputEventMouseButton button && button.ButtonIndex == MouseButton.Left)
        {
            _held = button.Pressed;
            QueueRedraw();
            AcceptEvent();
            if (!button.Pressed && new Rect2(Vector2.Zero, Size).HasPoint(button.Position))
            {
                Pressed?.Invoke();
            }
        }
    }

    public override void _Draw()
    {
        if (Card == null) return;

        var size = Size;
        var kind = Card.KindColor();
        var edge = _hover ? Colors.White : kind.Lightened(0.3f);

        // soft drop shadow so the hand sits above the arena
        Slab(new Rect2(new Vector2(0f, 4f), size), 14f, new Color(0f, 0f, 0f, 0.45f), Colors.Transparent, 0, 3f, new Color(0f, 0f, 0f, 0.35f));

        // dark frame with a bright rim
        Slab(new Rect2(Vector2.Zero, size), 13f, kind.Darkened(0.6f), edge, _hover ? 3 : 2);

        // parchment paper inside the frame
        const float mat = 8f;
        var paper = new Rect2(new Vector2(mat, mat), size - new Vector2(mat * 2f, mat * 2f));
        DrawRect(paper, new Color("#f3e7cf").Lerp(kind.Lightened(0.6f), 0.35f));
        var texture = CardArt.Parchment;
        if (texture != null)
        {
            // only the top left quarter of the sheet is used, so no fold lines show
            var quarter = new Rect2(16f, 16f, texture.GetWidth() * 0.235f, texture.GetHeight() * 0.235f);
            DrawTextureRectRegion(texture, paper, quarter, new Color(1f, 1f, 1f, 0.5f));
        }

        // thin gold line just inside the paper edge
        Slab(paper.Grow(-1f), 8f, Colors.Transparent, new Color(Gold, Card.IsSpecial ? 0.95f : 0.5f), 1);

        var centre = new Vector2(size.X * 0.5f, 58f);
        DrawCircle(centre, 32f, new Color(kind.Darkened(0.2f), 0.22f));

        // medallion
        DrawCircle(centre, 28f, kind.Darkened(0.5f));
        DrawArc(centre, 28f, 0f, Mathf.Tau, 40, Gold, 2f, true);
        var icon = CardArt.Icon(Card);
        if (icon != null)
        {
            const float art = 40f;
            DrawTextureRect(icon, new Rect2(centre - new Vector2(art, art) * 0.5f, new Vector2(art, art)), false, Cream);
        }

        var font = ThemeDB.FallbackFont;
        if (font == null) return;

        // kind label at the top of the paper
        var kindText = KindName(Card.Kind);
        DrawString(font, new Vector2(0f, 23f), kindText, HorizontalAlignment.Center, size.X, 8, new Color(kind.Darkened(0.35f), 0.9f));

        // name
        var name = Card.Name.ToUpper();
        var nameSize = Fit(font, name, size.X - 20f, 15, 10);
        DrawString(font, new Vector2(0f, 111f), name, HorizontalAlignment.Center, size.X, nameSize, InkDark);

        DrawLine(new Vector2(mat + 10f, 118f), new Vector2(size.X - mat - 10f, 118f), new Color(Gold, 0.65f), 1f, true);

        // numbers
        var stat = Card.StatLine(Bonus);
        var statSize = Fit(font, stat, size.X - 16f, 11, 8);
        DrawString(font, new Vector2(0f, 136f), stat, HorizontalAlignment.Center, size.X, statSize, InkStat);

        // flavour
        var hint = Card.Hint;
        var hintSize = Fit(font, hint, size.X - 18f, 9, 7);
        DrawString(font, new Vector2(0f, 158f), hint, HorizontalAlignment.Center, size.X, hintSize, new Color(InkSoft, 0.85f));

        // cost gem, bottom right
        if (Card.Cost > 0)
        {
            var gem = new Vector2(size.X - 26f, size.Y - 26f);
            DrawCircle(gem + new Vector2(0f, 1.5f), 15f, new Color(0f, 0f, 0f, 0.35f));
            DrawCircle(gem, 14f, new Color("#e3b757"));
            DrawArc(gem, 14f, 0f, Mathf.Tau, 32, new Color("#6b4a18"), 2f, true);
            DrawString(font, new Vector2(gem.X - 14f, gem.Y + 5f), Card.Cost.ToString(), HorizontalAlignment.Center, 28f, 13, new Color("#2a1a08"));
        }

    }

    private void Slab(Rect2 rect, float radius, Color fill, Color border, int borderWidth, float shadow = 0f, Color shadowColor = default)
    {
        var box = new StyleBoxFlat
        {
            BgColor = fill,
            BorderColor = border,
            CornerRadiusTopLeft = (int)radius,
            CornerRadiusTopRight = (int)radius,
            CornerRadiusBottomLeft = (int)radius,
            CornerRadiusBottomRight = (int)radius
        };
        box.SetBorderWidthAll(borderWidth);
        if (shadow > 0f)
        {
            box.ShadowSize = (int)shadow;
            box.ShadowColor = shadowColor.A > 0f ? shadowColor : new Color(0f, 0f, 0f, 0.3f);
            box.ShadowOffset = new Vector2(0f, 2f);
        }
        DrawStyleBox(box, rect);
    }

    private static int Fit(Font font, string text, float maxWidth, int size, int minSize)
    {
        var best = size;
        while (best > minSize && font.GetStringSize(text, HorizontalAlignment.Left, -1f, best).X > maxWidth) best--;
        return best;
    }

    private static string KindName(CardKind kind)
    {
        switch (kind)
        {
            case CardKind.Guard: return "GUARD";
            case CardKind.Dodge: return "DODGE";
            case CardKind.Heal: return "HEAL";
            case CardKind.Buff: return "BOOST";
            case CardKind.Equip: return "WEAPON";
            default: return "ATTACK";
        }
    }
}
