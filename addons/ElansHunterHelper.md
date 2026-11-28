# Elan's Hunter Helper

The hunter toolkit for **WoW Forever**: your pet, where to tame the next one, the Auto Shot rhythm and the range you
shoot from, all in one place.

[![Download ElansHunterHelper.zip](https://img.shields.io/badge/Download-ElansHunterHelper.zip-2da44e?style=flat-square&logo=github)](https://github.com/Elanoran/ElanAddonHub/releases/latest/download/ElansHunterHelper.zip)

Needs [Elan's Toolkit](ElansToolkit.md); get both with [Elan's Outpost](../README.md) to keep them up to date.

## What it does

**Your pet**
- **My Pet**: your pet's training plan (what it can still learn, and from which beasts) and what it eats.
- **Stable**: a snapshot of each pet you have had out, and which pets are stabled.
- **Pet Build**: a training-point planner (a rank costs its own training points; Forever has no Classic cap of 4 active abilities).
- **Feeding**: a Feed button that glows when your pet needs food and picks the right food. It reads happiness from the game's pet and stable info where it can;
  when WoW Forever hides it, it guesses from how fast your pet lost a level before (or a feed timer until it has learned that).
- **Pet spell bar**: a paw button that opens Call, Dismiss, Revive, Mend, Feed, Tame and Beast Lore, usable in combat. A small pet command bar of its own holds Attack, Follow, Stay, Move To and the stances, so they can come off the game's 10-slot pet bar.

**Taming**
- **Beast Finder**: 741 beasts with their spawn points, a 3D model and a waypoint button, including WoW Forever's new ones
  (the Fox family, Zephras Isle, Riverglades) from [Trueshot Lodge](https://github.com/chazlander/TrueshotLodge) (MIT).
- **Pet Abilities** and **Pet Families**: every ability rank and which beasts teach it; an overview of each family.
- **Tooltips** on beasts: at a glance with icons, tameable or not, what it teaches, whether that is a new rank for you, diet and
  speed. Hold Shift for the details.
- **Rare radar**: an icon when a tameable rare's spawn spot is near; alerts for rares and for beasts that teach you a new rank. With the Toolkit's Camp Boss switched on, she says your alerts instead of chat.
- **Taming helper**: after a tame, which ranks you still have to learn from that beast.
- **Map pins** for beasts (filterable), Stable Masters, hunter and pet trainers and ammo vendors: hover the paw button
  next to the world map. The vendor pins can also be switched in Elan's Toolkit's Map layers panel.
- **Routes for rares**: a rare with several spawn points, selected in the Finder, gets a numbered loop with a line on the
  world map and the minimap, starting at the spot nearest you. Record your own around cliffs with `/ehh route record`.
- **Learned vendors**: a vendor that sells arrows, bullets or pet food but isn't in the lists yet (WoW Forever's new
  vendors) is noted when you open its window, and from then on shows as an ammo vendor and in the pet food finder.

**Combat** (shown on Elan's Toolkit's HUD)
- **Distance strip**: melee, dead zone or in range. With the Toolkit's center bars on, it's a small pill beside the right arc.
- **Auto Shot timer** on the cast bar: "Reload - free to move" and "Aiming - don't move".
- A warning when Aspect of the Cheetah or Pack may daze you, and a **post-fight summary** (clipped shots, damage, tips).
- **Sting, Mark and trap timers** in the Toolkit's icon row, from your own casts.
- **Reminders**: no aspect at a dungeon pull, Growl autocast for where you are, Track Humanoids in battlegrounds, no pet.

**Hunter**
- **Hunter Skills**: what your trainer teaches by level (train now, coming up, known).
- **Specs**: 7 talent builds for WoW Forever (leveling, dungeon, raid, PvP and more); the talent window names your
  build's next talent. Builds can be shared as text.
- **Macros**: 17 tested macros for WoW Forever. **Tips & Tricks**: short tip cards.
- **Items**: a gear upgrade line for your build, a pet food line on food, ammo vendors on tooltips.
- **Sharing**: export and import your discoveries, or share them with your guild.

## Commands

| Command | |
|---|---|
| `/ehh` | open or close the window |
| `/ehh pet`, `stable`, `planner`, `abilities`, `families`, `skills`, `specs`, `macros`, `tips`, `settings` | open that tab |
| `/ehh find <name>` | search the Beast Finder |
| `/ehh stats` | show your last fight's summary again |
| `/ehh layout` | move the HUD pieces |
| `/ehh hud` | show or hide the feed / ammo strip |
| `/ehh pins off\|new\|tameable\|rare\|elite\|all` | which beasts get map pins |
| `/ehh route on\|off\|record\|stop\|cancel\|clear` | rare routes; record your own by riding the loop |
| `/ehh track <name>` | a banner and a sound when that beast's nameplate shows up · `list`, `clear`, `sound`, `test`, `scan` (what the scan key targets), `range 41/60/80/100/off` (nameplate range) |
| `/ehh feedtest` | show the hunger alert |
| `/ehh known` | the pet ability ranks you know |
| `/ehh fed` | reset the feed timer · `/ehh food`: foods you told it to ignore |
| `/ehh export`, `/ehh import`, `/ehh sync` | share discoveries |
| `/ehh minimap` | show or hide the minimap button |
| `/ehh bugs`, `/ehh debug` | for bug reports |

`/hunterhelper` works too. **Key bindings** (Key Bindings > AddOns): open the window, open the Beast Finder, open My Pet.

## Settings

The Settings tab starts with a **Quick setup** (Minimal, Recommended, Everything), then has sections for tooltips, the
Shot HUD, feeding, alerts, what the addon learns and records, the HUD, sharing, talents, and the window and map pins.

## Good to know

- **Install it together with Elan's Toolkit.** The HUD it adds its pieces to (cast bar, threat bar, flight timer) lives
  in the Toolkit. Folder names: `ElansHunterHelper` and `ElansToolkit`.
- A **Quick setup** window appears once after the first login. Open **Beast Training** once so the addon knows your pet's ranks.
- With Elan's Outpost, your pets also show on the Outpost's Characters page.

> [!WARNING]
> After an update that adds files, quit WoW completely and start it again; a `/reload` is not enough.

[All of Elan's addons](README.md) · [How to install by hand](README.md#installing-by-hand)
