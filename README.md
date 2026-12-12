# Rag-Nuk — Friday Night MMA Bout-Out

A card duel game made with Godot 4.8 and C#. Eight food fighters fight in a
bamboo curtain theater, and every move is a card. Win two rounds to take the
match.

## What you need

- Godot 4.8, the .NET version
- .NET SDK 10

## Build and run

Build the C# code first:

    dotnet build

Open the project folder in Godot 4.8 .NET and press F5. To start the game from
a terminal:

    Godot_v4.8-stable_mono_win64.exe --path .

Run `dotnet build` after every code change, or the game will start with the old
build.

## Controls

- Mouse: click a fighter tile to pick a fighter. Click a card to play it. Click
  the buttons to change the mode, enter the arena or play again.
- Keys 1 to 5, or keypad 1 to 5: play the card in that spot of your hand.
- 2 PLAYERS mode is hot seat. Both players use the same mouse and keys in turn:
  P1 picks a card, then P2 picks a card.

## Card rules

Every fighter uses the same base deck: 5 Jab, 3 Kick, 3 Guard, 2 Side Step,
1 Punch +1, 1 Bat and 3 special cards that only that fighter has. You hold 5
cards, and the hand fills up again at the start of each turn. When the deck runs
out, the discarded cards are shuffled back in.

Both fighters show one card each turn.

- Attack cards roll a number between their two damage values, then add the
  fighter's bonus.
- Guard blocks 6 damage from an attack that lands in the same turn.
- Side Step makes the other fighter's attack miss.
- If both fighters attack, the card with the higher speed lands first. If that
  blow ends the round, the slower counter does not land.
- Punch +1 adds 1 damage to every attack for the rest of the match.
- Bat adds 2 damage for 1 to 3 rounds.
- Heal cards give health back.
- Special cards cost meter. You get meter for guarding, dodging, landing a hit
  and taking a hit. Specials cost 20 to 35 meter.

Health goes back to full at the start of each round. The first fighter to win
two rounds wins the match.

## Art credits

All the art in this project is CC0, so you can use it, change it and sell it.

- Card icons and card paper: Kenney, "Board Game Icons", "Game Icons Fighter
  Expansion" and "Cartography Pack" (kenney.nl).
- Fighter models: [Poly Pizza "100 Avatars R2"]
  (https://poly.pizza/bundle/100-Avatars-R2-1VwH0yHhlS).
- Theater backdrop, "Opera stage, Taogong Temple1" by Huangdan2060:
  [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Opera_stage,_Taogong_Temple1.jpg),
  CC0 1.0.

The detailed card art list is in `assets/cards/CREDITS.txt`.

## Project layout

- `game/` — all the game code in C#. `Duel.tscn` is the only scene.
- `assets/` — fighters, arena art, card art and the boot splash.
- `tools/` — the Blender rig script and the card kit script, in Python.
- `card-engine-kit/` — card art and card data for making print cards in Card
  Engine. Steps are in its README.

## Licence

MIT. See `LICENSE`.
