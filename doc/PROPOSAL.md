> Copy of the team's proposal (v2). The original Google Doc contains level sketches and a character image that are not included here.

# Garden of Laws — serious game concept

Team The Gardeners · SASHIDA Osuke, ZHOU Pingtiao · Ages 9–12 · Python · Unity

## **The idea in one line**

Kids explore nature, discover the mathematical laws that make things beautiful, and write those laws in Python to grow their own art.

## **Learning objectives**

* **Variable and loop.** Change a drawing with a variable, and explain why turn(360 / n) closes any flower.  
* **Nested loop.** Repeat a whole arm to build a symmetric snowflake.  
* **Function.** Write a function with parameters and reuse it for new orders.  
* **Inquiry.** Guess, test, and generalise when the game changes the rules.

## **How one stage plays**

The phenomenon comes first, the answer is never shown, and the term is named only after the discovery.


## **Three levels: how a child wins**

**Level 1 · Flower (variable, loop).** ① Drag n and watch the number of petals follow. ② Drag the angle until the flower closes with no gap. ③ Shake: the game sets n \= 5, then 8, and the old angle breaks. **Win:** type one expression in turn() that closes the flower for every n. **Free stage:** any petal count and colour.

**Level 2 · Snowflake (nested loop).** ① Drop blocks into the empty slot to build one arm with three branches. ② Nest that arm in a second loop with a turn, so it repeats around the centre; arms that do not match turn red. ③ Shake: the game asks for 8 arms. **Win:** the drawing stays symmetric for 5, 6 and 8 arms. **Free stage:** design your own snowflake.

**Level 3 · Flower Tool (function).** No blocks this time: only the header def flower(n, size): is given. ① Type the body, reusing the Level 1 law, and the game runs it on an order card ("5 petals · size 30"). ② Shake: new orders arrive (3 petals, 8 petals), so hard-coded numbers break and the child must use n and size. ③ Flower bed: write for i in range(5): flower(i \+ 3, 30); next\_spot() to plant flowers with 3 to 7 petals (next\_spot() moves Lumi to the next plot). **Win:** every order and the whole bed are correct.

**Free Garden.** After Level 3, children use flower() and next\_spot() freely to create their own garden, saved in the Book of Laws. There is no right answer.

**Progression:** Level 1 changes values to discover a law; Level 2 arranges blocks to build a structure; Level 3 types code to turn the law into a reusable tool.

## **Level sketches**




## **How the game checks and helps**

Checks use the program's values, not the image. Level 1 passes when n × angle \= 360 for n \= 3, 5, 8 and 12\. Level 2 passes when arms × turn \= 360 and every arm starts from the centre. Level 3 passes when each call draws n petals whose turns add up to 360; in the flower bed the petal counts must be 3, 4, 5, 6, 7\.

On failure the game first shows what already works, then marks what differs in red. **Owl Kepler** helps in four steps: **Glow** (the drawing marks the gap) → **Ask** (a short question after 2 failed runs or 30 s idle) → **Nudge** (wiggles the line or slider to change) → **Fill-in** (partial code such as turn(360 / \_\_\_), only when the child asks). Text may ask a question but never states the law.

## **MDA framework**

| Level | Mechanics | Dynamics | Aesthetics |
| :---- | :---- | :---- | :---- |
| Whole game | Sliders, code blocks, typed code; the Shake; Kepler’s hints | Try, watch, refine; fixed answers break, so kids generalise | Discovery, challenge, expression (free stages and the Free Garden) |
| 1 Flower | Drag sliders, type one expression | Petals close only at a full turn: 360 / n | Discovery |
| 2 Snowflake | Drop code blocks, press Run | One arm becomes six | Challenge |
| 3 Flower Tool | Type the body of flower(n, size) | One function serves every order | Competence, expression |

## **Characters and color palette**

* **Lumi**, a firefly light: the code moves it, and its glowing trail is the drawing.  
* **Owl Kepler**: the guide. Never gives the answer, only asks.  
* **Book of Laws**: each law found unlocks a page with its Python name.


A dark night garden lit by discoveries. ■ Night Soil \#14161F background · ■ Moss Shadow \#1F2230 panels · ■ Moonlight \#ECEAF2 text · ■ Petal Rose \#C2557A drawings · ■ Pollen Gold \#F2B33D Lumi, rewards · ■ Law Blue \#5B8DEF current line, actions · ■ Loop Purple \#9B7BEA loops · ■ Leaf Green \#5FBF7F success, functions · ■ Ember Red \#E5534B gaps. Each concept keeps one colour in all three levels.

## **What makes it different**

| Existing | What it does | Gap we fill |
| :---- | :---- | :---- |
| Code.org Artist | Loop puzzles; trace grey lines to draw shapes | The goal is copying a target and writing shorter code, not finding why it is beautiful |
| Euclidea | Geometry puzzles that value mathematical beauty | No programming |
| Python Turtle courses | Draw patterns with code | Lessons, not a game; no inquiry structure |
