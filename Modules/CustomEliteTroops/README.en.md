# Custom Elite Troops · 自建兵种

[简体中文](README.md) · koro · v0.1.1 preview · Windows Steam single-player release v1.5.8.128017

**This build targets Bannerlord v1.5.8.128017.** The Workshop provides this build. With all three mods enabled, two loads reached the campaign map and a save completed between them. Older GitHub ZIP files target v1.5.7. Back up your campaign before updating.

**Windows Steam playtest of v0.1.0** confirmed startup, loading an existing save into the campaign map and opening the equipment editor. The interface is in Simplified Chinese. Keep your original save and test on a copy.

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861775213) · [3 gameplay screenshots](https://github.com/koro9/Bannerlord-Mods/tree/main/Docs/Screenshots/CustomEliteTroops) · [Source](src)

The Workshop title is 自建兵种. The in-game panel still reads 自建禁军. The older v0.1.0 ZIP predates skill redistribution, armory updates and input fixes. Reloading a new save and long-term play still need verification.

## Installation

Exit the game, subscribe on Steam and wait for the download. Enable **Custom Elite Troops** after Native, SandBoxCore and Sandbox. No other mod or separate Harmony install is required. Keep your save's existing dependencies. Back up any previous manual installation outside the game folder. For manual installation, merge the ZIP's `Modules` folder into the game root. Use only one installation method.

## Features

- On the idle campaign map press **Left Ctrl + F10**. Alternatively click 禁军晋升 in the normal P party screen, then Done. Cancel discards the request. The editor opens after the party screen commits its changes.
- Each supported culture gets one guard. The mod follows its elite tree to tier six. Nord support requires a matching culture and troop line. Select a culture, edit the name and set a price of at least 2,000 denars per soldier. Check the new name in the save confirmation. Saving the design renames existing guards without another promotion.
- Select a slot and search by item name, culture or ID. Switch weapon categories with the filter. The catalog lists campaign merchandise only. Shields show only protection and weight. Other weapon details include reach, bow stats and ammunition details. Ammunition weight is shown per projectile and per full stack. Equipment changes are free. Armor lists show head, body, arm and leg protection and weight. Higher total protection comes first, with lighter pieces first on ties. The preview shows totals, the shoulder contribution already included in them, worn armor weight and daily wages. Horse armor is separate. Provide a usable melee weapon on foot, compatible weapons on horseback and matching ammunition. Removing both mount and harness converts cavalry to foot troops. A bow, crossbow or sling selects a ranged formation.
- Redistribute the eight base skills plus 50 extra points by default. Each skill is capped at 270. Toggle steps of 10, 50 or 1. Clear the allocation with 清零重分 or restore the source values with 原始分配. Confirm 保存设计 to apply the design to existing troops for free, including garrisons and prisoners. Edits are blocked while a holder is fighting. Uncommitted drafts are discarded on exit.
- Enter an amount or choose 最多 for the affordable maximum, then confirm 晋升. Only healthy soldiers in the player party can be promoted. No XP, inventory or warhorse requirement. Base wage is double the source wage before native discounts. No AI upgrade path is added.
- Save the campaign in a **new slot** and restart to check persistence. Designs belong to the campaign. Edit `Settings.xml` while the game is closed to change `BonusSkillPoints` (0–1000 in tens) or set `Preview3D="false"`. A lower budget requires reducing excess points on the next edit.

## Important notes

- Existing skill bonuses are imported up to the per-skill cap. Excess points return to the pool. Dummy armor is removed. Save new designs in a new campaign slot and keep the original save for downgrades.

Test one soldier first, then check wages, field battles, sieges, simulations, transfers, prisoners and reloading. Verify another campaign separately. Ironman, ongoing saves and migrations are blocked. Keep the original load order. Other troop, culture or wage mods can interfere.

**全部还原** converts guards in current party and settlement rosters back to their original troops and clears designs without refund. Back up first and reload a separate save with the mod enabled. Quests, history and third-party references may survive. Safe removal is unverified. Restore a pre-mod save to revert reliably.
