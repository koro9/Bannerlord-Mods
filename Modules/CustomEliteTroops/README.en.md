# Custom Elite Troops · 自建禁军

[简体中文](README.md) · koro · v0.1.0 · Windows Steam single-player release v1.5.7.125802

**First playtest build with a Simplified Chinese interface.** Use a copy of a normal campaign and keep your original pre-mod save. Windows gameplay has yet to be verified.

## Installation

Exit the game and merge the ZIP's `Modules` folder into the game root. Check for `Modules/CustomEliteTroops/SubModule.xml`. Enable **Custom Elite Troops** after Native, SandBoxCore and Sandbox in the single-player launcher. No other mod or separate Harmony install is required. Keep your save's existing dependencies.

## Features

- On the idle campaign map press **Left Ctrl + F10**. Alternatively click 禁军晋升 in the normal P party screen, then Done. Cancel discards the request. The editor opens after the party screen commits its changes.
- Each supported culture gets one guard. The mod follows its elite tree to tier six. Nord support requires a matching culture and troop line. Select a culture, edit the name and set a price of at least 2,000 denars per soldier.
- Select a slot and search by item name, culture or ID. Switch weapon categories with the filter. Displayed values are for comparison. Provide a usable melee weapon on foot, compatible weapons on horseback and matching ammunition. Removing both mount and harness converts cavalry to foot troops. A bow, crossbow or sling selects a ranged formation.
- Inherit source skills and assign 50 bonus points in steps of 10. Confirm 保存设计 to apply the design to existing troops for free, including garrisons and prisoners. Edits are blocked while a holder is fighting. Uncommitted drafts are discarded on exit.
- Enter an amount or choose 最多 for the affordable maximum, then confirm 晋升. Only healthy soldiers in the player party can be promoted. No XP, inventory or warhorse requirement. Base wage is double the source wage before native discounts. No AI upgrade path is added.
- Save the campaign in a **new slot** and restart to check persistence. Designs belong to the campaign. Edit `Settings.xml` while the game is closed to change `BonusSkillPoints` (0–1000 in tens) or set `Preview3D="false"`. A lower budget requires reducing excess points on the next edit.

## Important notes

Test one soldier first, then check wages, field battles, sieges, simulations, transfers, prisoners and reloading. Verify another campaign separately. Ironman, ongoing saves and migrations are blocked. Keep the original load order. Other troop, culture or wage mods can interfere.

**全部还原** converts guards in current party and settlement rosters back to their original troops and clears designs without refund. Back up first and reload a separate save with the mod enabled. Quests, history and third-party references may survive. Safe removal is unverified. Restore a pre-mod save to revert reliably.
