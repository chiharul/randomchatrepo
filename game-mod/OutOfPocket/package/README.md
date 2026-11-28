# OutOfPocket

Every so often your robot gets "possessed" (like with the love potion) and types and says a completely random, out-of-pocket line out loud. The lines come from a model running on your own computer in LM Studio.

## Setup
1. In LM Studio, load a model and start the local server (Developer tab). It should say it's reachable at http://127.0.0.1:1234.
2. Install this mod, plus REPOConfig if you want to change settings in-game.
3. Start a run. A message comes out every Interval seconds while you're in a level, the shop or the truck.

## Settings (REPOConfig, under OutOfPocket)
- Enabled: on or off
- Wildness (1 to 10): how unhinged the lines are, from slightly odd to reality melting
- Interval (seconds): time between messages, 10 to 600
- Typing Speed: typing speed of each line
- Max Words: longest a line can be
- Keep It Clean: no swearing or adult content

API URL and Model are text settings, so change them in Gale's config editor (BepInEx/config/chiharul.OutOfPocket.cfg). Leave Model empty to use whatever is loaded in LM Studio.

Only your own robot talks, and each player needs their own LM Studio for their robot to join in.
