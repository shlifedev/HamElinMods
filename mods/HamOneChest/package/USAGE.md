# Ham One Chest

See how many days you can survive with one chest for your entire party.
This optional challenge uses the storage and items in your game.
It never moves, locks or deletes them.

## Start a run

- Install an ordinary, unlocked chest in a permanent base of yours.
- Stand beside it, with only one eligible chest within one tile.
- Empty your other containers, including nested bags, the deposit box, the shipping chest and the outgoing delivery chest.
- Choose **Esc → Ham → Ham One Chest → Start challenge**.
- Review the chest and slot count, then confirm.

The challenge binds to that specific chest.
Shared, magical, shop and special-purpose storage cannot be the chosen chest.
If the start check finds a problem, fix it and try again.

## Survive each day

- Each stack in the chest or carried by the player or living companions costs one slot.
- Equipped gear and ability shortcuts are free.
- Physical items on the hotbar still use slots.
- Separate stacks cost separate slots even if they could merge.
- At no time may the total exceed the chest's actual capacity.
- Return every unequipped physical item to the chest before midnight.
- Use **Challenge status** to check your slots and days survived.
- At or after 21:00 the mod warns you if anyone still carries loose stacks.
- Survive another midnight to add a day to your record.

Death, losing access to the registered chest, using another container, overfilling or missing the midnight inspection ends the run.
Leaving an item from your party or chest on a base or tent floor also ends the run.
You can **Abandon challenge** at any time.
Starting a new run replaces your previous result in this slot.

## What the mod can see

It checks your party, the global deposit, shipping and delivery chests, and the currently loaded player base or tent.
It checks other bases when you visit them.
Away from home it keeps the last observed chest count.
It samples the game during play, including day and zone changes, and waits for a drag to finish.
The floor check follows previously observed item IDs and ignores natural clutter.
It cannot see unloaded maps or transfers completed between samples.
Normal installations and incoming parcels waiting in the delivery queue are outside the inventory count.

Records live in the game's data directory under `HamOneChest/`, separately for each local or cloud slot.
They update independently of game saves and do not sync between devices.
Loading an earlier save does not rewind your run.
If access fails, check the BepInEx log and reload after fixing access.
Removing the mod leaves the game save usable.
