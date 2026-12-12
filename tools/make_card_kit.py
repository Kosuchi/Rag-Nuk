"""Build the Card Engine kit: print size card frames, big icons and a card list.

Run from the workspace root:
  python godot-game/tools/make_card_kit.py --icons <godot project>/assets/cards/icons --out godot-game/card-engine-kit
"""
import argparse
import csv
import os
import shutil

from PIL import Image, ImageDraw, ImageFilter

CARD_W, CARD_H = 745, 1040
MAT = 46           # frame thickness
CORNER = 56
GOLD = (214, 172, 96)
CREAM = (243, 232, 208)
PAPER = (243, 231, 207)

KINDS = {
    "attack": (0x7a, 0x33, 0x26),
    "attack_special": (0x8a, 0x3c, 0x63),
    "guard": (0x3d, 0x7d, 0x9a),
    "dodge": (0x3f, 0x7d, 0x5a),
    "heal": (0x4d, 0x8a, 0x4a),
    "boost": (0x8a, 0x6a, 0x1f),
    "weapon": (0x5c, 0x4a, 0x8a),
}

# key, name, type, cost, speed, damage, stat line, hint, icon file
CARDS = [
    ("jab", "Jab", "ATTACK", 0, 5, "5-7", "SPEED 5 · 5-7 DMG", "quick poke", "punchCircle"),
    ("kick", "Kick", "ATTACK", 0, 3, "9-11", "SPEED 3 · 9-11 DMG", "heavy boot", "kickHigh"),
    ("guard", "Guard", "GUARD", 0, 0, "", "BLOCKS 6", "hold the line", "shield"),
    ("dodge", "Side Step", "DODGE", 0, 6, "", "SPEED 6 · AVOID", "let it whiff", "arrow_right_curve"),
    ("power", "Punch +1", "BOOST", 0, 0, "", "ALL ATTACKS +1", "all attacks +1 dmg", "punchHigh"),
    ("bat", "Bat", "WEAPON", 0, 0, "", "+2 DMG · 1-3 ROUNDS", "extra punch for a while", "sword"),

    ("sear", "Sear Rush", "ATTACK", 30, 4, "12-16", "SPEED 4 · 12-16 DMG", "burning dash punch", "fire"),
    ("spit", "Grill Spit", "ATTACK", 25, 2, "10-14", "SPEED 2 · 10-14 DMG", "lobbed hot chunk", "bow"),
    ("iron", "Cast-Iron Uppercut", "ATTACK", 35, 6, "14-18", "SPEED 6 · 14-18 DMG", "launches the foe", "punchLow"),

    ("salsa", "Salsa Sling", "ATTACK", 20, 2, "9-13", "SPEED 2 · 9-13 DMG", "fast sauce shot", "arrow_diagonal"),
    ("tornado", "Taco Tornado", "ATTACK", 25, 4, "11-15", "SPEED 4 · 11-15 DMG", "spinning shell charge", "arrow_rotate"),
    ("guac", "Guac Guard", "HEAL", 35, 0, "", "HEALS 16", "heals 16 health", "flask_full"),

    ("splat", "Splat Cannon", "ATTACK", 25, 2, "11-15", "SPEED 2 · 11-15 DMG", "heavy sauce blob", "exploding"),
    ("squeeze", "Squeeze Dash", "ATTACK", 20, 5, "9-13", "SPEED 5 · 9-13 DMG", "bottle rocket tackle", "arrow_diagonal_cross"),
    ("quake", "Tomato Quake", "ATTACK", 30, 1, "13-17", "SPEED 1 · 13-17 DMG", "ground sauce wave", "arrow_cross"),

    ("bone", "Bone Boomerang", "ATTACK", 25, 2, "10-14", "SPEED 2 · 10-14 DMG", "thrown bone", "arrow_clockwise"),
    ("grease", "Grease Slide", "ATTACK", 20, 5, "8-12", "SPEED 5 · 8-12 DMG", "low sliding kick", "arrow_horizontal"),
    ("bite", "Mega Bite", "ATTACK", 35, 6, "15-19", "SPEED 6 · 15-19 DMG", "chomping anti-air", "skull"),

    ("butter", "Butter Bomb", "ATTACK", 20, 2, "8-12", "SPEED 2 · 8-12 DMG", "slippery projectile", "pouch"),
    ("flip", "Flapjack Flip", "ATTACK", 30, 6, "13-17", "SPEED 6 · 13-17 DMG", "flipped into the air", "arrow_counterclockwise"),
    ("syrup", "Syrup Slick", "ATTACK", 25, 1, "10-14", "SPEED 1 · 10-14 DMG", "sticky ground pool", "hourglass"),

    ("fish", "Fish Missile", "ATTACK", 25, 2, "10-14", "SPEED 2 · 10-14 DMG", "icy fish torpedo", "direction_e"),
    ("ice", "Ice Slide", "ATTACK", 20, 5, "9-13", "SPEED 5 · 9-13 DMG", "belly slide", "arrow_right"),
    ("storm", "Blizzard Stomp", "ATTACK", 30, 1, "12-16", "SPEED 1 · 12-16 DMG", "freezing ground slam", "exploding"),

    ("laser", "Eye Laser", "ATTACK", 20, 3, "8-12", "SPEED 3 · 8-12 DMG", "fast beam", "card_target"),
    ("blink", "Blink Rush", "ATTACK", 25, 6, "11-15", "SPEED 6 · 11-15 DMG", "teleport tackle", "arrow_diagonal"),
    ("stare", "Stare Down", "ATTACK", 30, 5, "12-16", "SPEED 5 · 12-16 DMG", "unblinking launch", "crown_a"),

    ("throw", "Hammer Throw", "ATTACK", 25, 1, "12-16", "SPEED 1 · 12-16 DMG", "flying hammer", "sword"),
    ("verdict", "Judge's Rush", "ATTACK", 25, 4, "13-17", "SPEED 4 · 13-17 DMG", "verdict dash", "crown_a"),
    ("slam", "Floor Slam", "ATTACK", 35, 1, "14-18", "SPEED 1 · 14-18 DMG", "thread closed", "arrow_cross"),
]

FIGHTERS = {
    "sear": "Steak", "spit": "Steak", "iron": "Steak",
    "salsa": "Taco", "tornado": "Taco", "guac": "Taco",
    "splat": "Ketchup", "squeeze": "Ketchup", "quake": "Ketchup",
    "bone": "Drumstick", "grease": "Drumstick", "bite": "Drumstick",
    "butter": "Pancake", "flip": "Pancake", "syrup": "Pancake",
    "fish": "Penguin", "ice": "Penguin", "storm": "Penguin",
    "laser": "Eye Fighter", "blink": "Eye Fighter", "stare": "Eye Fighter",
    "throw": "Ban Hammer", "verdict": "Ban Hammer", "slam": "Ban Hammer",
}


def frame_name(kind_value):
    return kind_value.lower()


def kind_of(card):
    key, name, kind, cost, speed, damage, stat, hint, icon = card
    if kind == "ATTACK" and cost > 0:
        return "attack_special"
    return kind.lower()


def darken(color, factor):
    return tuple(int(c * factor) for c in color)


def lighten(color, factor):
    return tuple(int(c + (255 - c) * factor) for c in color)


def make_background():
    """Soft vertical gradient behind the frame."""
    bg = Image.new("RGB", (CARD_W, CARD_H), (18, 14, 20))
    return bg


def make_frame(kind, paper_source, with_gem):
    base = KINDS[kind]
    card = Image.new("RGBA", (CARD_W, CARD_H), (0, 0, 0, 0))

    # frame body: rounded slab with a vertical gradient
    body = Image.new("RGB", (CARD_W, CARD_H), darken(base, 0.42))
    top, bottom = darken(base, 0.72), darken(base, 0.34)
    grad = Image.new("RGB", (1, CARD_H))
    for y in range(CARD_H):
        t = y / (CARD_H - 1)
        grad.putpixel((0, y), tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)))
    body = grad.resize((CARD_W, CARD_H))

    mask = Image.new("L", (CARD_W, CARD_H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, CARD_W - 1, CARD_H - 1], CORNER, fill=255)
    card.paste(body, (0, 0), mask)

    draw = ImageDraw.Draw(card)
    draw.rounded_rectangle([6, 6, CARD_W - 7, CARD_H - 7], CORNER - 4, outline=lighten(base, 0.35) + (255,), width=7)

    # parchment panel
    panel_box = (MAT, MAT, CARD_W - MAT, CARD_H - MAT)
    pw, ph = panel_box[2] - panel_box[0], panel_box[3] - panel_box[1]
    paper = Image.new("RGB", (pw, ph), PAPER)
    sheet = paper_source.crop((16, 16, 16 + int(paper_source.width * 0.235), 16 + int(paper_source.height * 0.235)))
    sheet = sheet.resize((pw, ph), Image.LANCZOS)
    paper = Image.blend(paper, sheet, 0.45)
    tint = Image.new("RGB", (pw, ph), lighten(base, 0.62))
    paper = Image.blend(paper, tint, 0.28)

    panel_mask = Image.new("L", (pw, ph), 0)
    ImageDraw.Draw(panel_mask).rounded_rectangle([0, 0, pw - 1, ph - 1], 24, fill=255)
    card.paste(paper, (MAT, MAT), panel_mask)

    # gold line and corner marks
    draw.rounded_rectangle([MAT + 10, MAT + 10, CARD_W - MAT - 10, CARD_H - MAT - 10], 18, outline=GOLD + (170,), width=3)
    for x, y in ((MAT + 34, MAT + 34), (CARD_W - MAT - 34, MAT + 34),
                 (MAT + 34, CARD_H - MAT - 34), (CARD_W - MAT - 34, CARD_H - MAT - 34)):
        draw.polygon([(x, y - 11), (x + 11, y), (x, y + 11), (x - 11, y)], fill=GOLD + (220,))

    # medallion for the picture
    cx, cy, r = CARD_W // 2, 268, 134
    draw.ellipse([cx - r - 6, cy - r - 6, cx + r + 6, cy + r + 6], fill=darken(base, 0.30) + (255,))
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=darken(base, 0.55) + (255,))
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], outline=GOLD + (255,), width=8)

    # thin rules where the name and the numbers sit
    draw.line([(MAT + 60, 470), (CARD_W - MAT - 60, 470)], fill=GOLD + (150,), width=3)

    if with_gem:
        gx, gy, gr = CARD_W - 128, CARD_H - 128, 62
        draw.ellipse([gx - gr, gy - gr, gx + gr, gy + gr], fill=(227, 183, 87, 255))
        draw.ellipse([gx - gr, gy - gr, gx + gr, gy + gr], outline=(107, 74, 24, 255), width=6)

    # soft inner shadow on the outer edge
    shadow = Image.new("RGBA", (CARD_W, CARD_H), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle([0, 0, CARD_W - 1, CARD_H - 1], CORNER, outline=(0, 0, 0, 90), width=18)
    shadow = shadow.filter(ImageFilter.GaussianBlur(9))
    card = Image.alpha_composite(card, shadow)
    return card


def make_icon(path, size=512):
    icon = Image.open(path).convert("RGBA")
    icon = icon.resize((size, size), Image.LANCZOS)
    tinted = Image.new("RGBA", icon.size, CREAM + (0,))
    tinted.putalpha(icon.getchannel("A"))
    return tinted


def write_lists(out_dir):
    csv_path = os.path.join(out_dir, "cards.csv")
    with open(csv_path, "w", newline="", encoding="utf-8") as handle:
        writer = csv.writer(handle)
        writer.writerow(["Quantity", "CardID", "Deck", "Name", "Type", "Cost",
                         "Speed", "Damage", "Stat", "Hint", "Icon"])
        for card in CARDS:
            key, name, kind, cost, speed, damage, stat, hint, icon = card
            writer.writerow([1, key, "RagNuk", name, kind, cost, speed, damage, stat, hint, key + ".png"])

    list_path = os.path.join(out_dir, "card_list.txt")
    with open(list_path, "w", encoding="utf-8") as handle:
        handle.write("RagNuk card list — %d cards\n" % len(CARDS))
        handle.write("Quantity 1 = print one copy of each card.\n\n")
        header = "%-11s %-19s %-11s %-7s %-4s %-6s %-8s %-22s %s\n"
        handle.write(header % ("CardID", "Name", "Owner", "Type", "Cost", "Speed",
                               "Damage", "Stat line", "Icon file"))
        handle.write("-" * 118 + "\n")
        for card in CARDS:
            key, name, kind, cost, speed, damage, stat, hint, icon = card
            owner = FIGHTERS.get(key, "all decks")
            handle.write(header % (key, name, owner, kind, cost if cost else "-",
                                   speed if speed else "-", damage or "-", stat, key + ".png"))
    return csv_path, list_path


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--icons", required=True, help="folder with the Godot card icons")
    parser.add_argument("--out", required=True, help="folder for the kit")
    args = parser.parse_args()

    frames_dir = os.path.join(args.out, "frames")
    icons_dir = os.path.join(args.out, "icons")
    paper_dir = os.path.join(args.out, "paper")
    for folder in (args.out, frames_dir, icons_dir, paper_dir):
        os.makedirs(folder, exist_ok=True)

    paper_source = Image.open(os.path.join(args.icons, "parchment.png")).convert("RGB")
    paper_source.save(os.path.join(paper_dir, "parchment_1024.png"))

    for kind in KINDS:
        frame = make_frame(kind, paper_source, with_gem=(kind == "attack_special"))
        frame.save(os.path.join(frames_dir, "frame_%s.png" % kind))

    seen = set()
    for card in CARDS:
        key, icon = card[0], card[8]
        if key in seen:
            continue
        seen.add(key)
        source = os.path.join(args.icons, icon + ".png")
        make_icon(source).save(os.path.join(icons_dir, key + ".png"))

    csv_path, list_path = write_lists(args.out)
    with open(os.path.join(args.out, ".gdignore"), "w", encoding="utf-8") as handle:
        handle.write("")

    print("frames: %d" % len(KINDS))
    print("icons: %d" % len(seen))
    print("csv: %s" % csv_path)
    print("list: %s" % list_path)


if __name__ == "__main__":
    main()
