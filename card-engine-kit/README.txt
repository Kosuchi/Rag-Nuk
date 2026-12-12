RagNuk — Card Engine kit
========================

This folder has the art and the data for the 30 RagNuk fight cards. Make them
by hand in Card Engine, then export print-ready PNG cards.

All art is CC0 (Kenney, kenney.nl). You can print it and sell it.

What is in this folder
  frames/   7 card backgrounds, 745 x 1040 px. This is the print size the game
            cards are drawn at.
              frame_attack          normal attack
              frame_attack_special  special attack (has the gold cost coin)
              frame_guard  frame_dodge  frame_heal  frame_boost  frame_weapon
  icons/    30 pictures, 512 x 512 px, cream on transparent. The file name is
            the card id: jab.png, sear.png, guard.png ...
  paper/    one parchment sheet (1024 x 1024). Reuse it for card backs.
  cards.csv      the 30 cards with all numbers.
  card_list.txt  the same list as plain text, to copy by hand.

Where each part goes on the 745 x 1040 card
  frame image     position 0, 0            size 745 x 1040
  icon image      centre of the medal ring size 240 x 240, position 252, 148
  name text       y 520, size 44, colour #2a1a12, centred on the card
  stat text       y 600, size 24, colour #7a2f18, centred
  hint text       y 660, size 20, colour #5b4a3a, centred
  cost number     centre of the gold coin at 617, 912, size 40, colour #2a1a08

Steps in Card Engine
--------------------
1. Home menu: make a new project. Name it RagNuk. Pick a custom card size of
   745 x 1040. Set the card corners to 40.

2. Open the asset browser and make a new category called RagNuk. Drag the files
   from frames/ and icons/ onto the Card Engine window. They go into that
   category. (You can also click the + button in the asset browser.)

3. Make your first card. Set the card background colour to black. Add an image
   object and pick frame_attack.png. Put it at 0, 0 and use "fit image to card
   size" so it covers the card.

4. Add a second image object and pick icons/jab.png. Put it at 252, 148 and set
   the size to 240 x 240. It sits inside the gold medal ring.

5. Add the text objects: name, stat line, hint. Use the positions above. Put the
   cost number on the special frames only.

6. Give every object a tag: Name, Stat, Hint, Icon, Cost. Tags become the CSV
   column names, so use the same words on every card.

7. Save the card as a template called "RagNuk card". Each new card copies the
   template, so you only change the icon and the text. A card only needs the
   frame file that matches its type.

8. Fill in the 30 cards with card_list.txt. For each card, pick the icon file
   with the card id name, and the frame for the card type.

9. Card data: open the Card Data window and export the CSV once. Open it, and
   paste the rows of cards.csv under its header row. The first column must be
   the quantity. Then import the CSV. If Card Engine names its columns
   differently, rename our columns to match and try again.

10. Export: choose Export, then individual images, quality 200% (Ultra). That
    gives one PNG per card. To print on paper, use the paper export and pick
    US or ISO paper.

Notes
  * Quantity 1 in cards.csv means one copy of each card. Change it to 5 for the
    jab, 3 for the kick and so on if you want full play decks.
  * Import of very large images is slow. Our frames are already at print size,
    so Card Engine will not shrink them.
