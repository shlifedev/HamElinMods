# Ham Rescue

Turn the situation around your character into a rescue puzzle for a friend.
Both players need Ham Rescue.
Play in **Esc → Ham → Rescue request** during a game.

## Send a request

1. Open the window on a local map and click **Copy current situation**.
2. Send the copied text to a friend.
   It contains your HP percentage and a 7 by 7 square with your location at the center.
   The code omits names, world coordinates and save files.
3. Wait for your friend's reply before copying a different situation.
   A new request replaces the previous request and its best result.

## Play a rescue

1. Copy the request and click **Paste request or result**.
2. Click a tile next to **R** to move one square horizontally or vertically.
   Reach the stranded character **V** in the middle, then escort them to **G**.
   Passing the exit before picking up the character does not finish the rescue.
3. Watch the turn counter.
   An ordinary move costs 1 turn, fire **F** costs 3 and a hostile **!** costs 4.
   Unseen tiles, blocks and map edges become impassable **X** tiles.
   The board abstracts terrain and line-of-sight enemies into fixed obstacles and costs.
   It needs two reachable clear tiles for the start and exit.
4. The budget covers the least expensive route, plus one turn per full 20% HP.
   Reaching the exit exactly on the last turn counts.
   Choose **Restart** to try the same board again.
5. Click **Copy rescue result** after a win and send the code back.

## Compare results

The sender clicks **Paste request or result** to replay the reply and see the turn count.
Only completed routes for the last copied request count.
The lowest turn count wins.
Anyone with a code can work out a route, so a result proves the route works without identifying its author.

The request and best route are local to this installation in `BepInEx/config/ham.elin.rescue.cfg`.
Closing the window discards the current attempt.
The puzzle never moves, heals or revives characters in either player's save.
Remove the package to uninstall.
