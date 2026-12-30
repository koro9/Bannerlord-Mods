# Dynasty Branches

**Now available on the Steam Workshop** · [Subscribe on Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534) · By **koro**

[简体中文](README.md) · **English**　|　v0.3.2 stable · Windows single-player · Bannerlord release v1.5.8.128017

**This build targets Bannerlord v1.5.8.128017.** The Workshop provides this build. With all three mods enabled, two loads reached the campaign map and a save completed between them. Older GitHub ZIP files target v1.5.7. Back up your campaign before updating.

Grant a town or castle to an adult relative or a recruited wanderer and make them the leader of a new clan in your kingdom. Name the clan, design its banner and optionally give a small household two extra members.

> **Back up your save before making a grant.** On Windows Steam, v0.3.1 started successfully, loaded an existing save into the campaign map and granted a fief to a relative. Reloading after a grant, long campaigns and removal still need testing.

[All 10 screenshots](../../Docs/Screenshots/DynastyBranches/README.md) · [Source](src)

[![Open the grant menu](../../Docs/Screenshots/DynastyBranches/01-Menu.jpg)](../../Docs/Screenshots/DynastyBranches/README.md)

## Features

- **Vassal status.** The mod checks kingdom membership, noble status, leadership and fief ownership. It sets the founder’s initial relation with the player to **100** once. Relations can change normally. Existing branches keep their current relations. Loyalty is not guaranteed.
- **Clan history.** The introduction records the ruler, kingdom, founder and original fief. If the game does not accept the encyclopedia text, the in-mod profile still shows a summary. No automatic save migration is performed.
- **Marriage.** After the grant, the profile shows eligibility under the game’s marriage model. Reopen **管理分支家族 → 家族介绍与联姻状态** to check allegiance, current relation and eligible members. Age, kinship, existing marriage and pair-specific restrictions still apply. The mod does not force a wedding.

- **Name and banner.** Choose a unique name of 1–24 characters. Start with a copy of your own banner, preview changes, and select a new emblem, background color and emblem color. Kingdom rules may override some colors.
- **Family members.** The founder’s living spouse and living minor children who still belong to the player’s clan move with the founder. Adult children and children in other clans stay where they are.
- **Two optional retainers.** This choice is available for any household size. The first option adds no one. The second option draws two different random tavern wanderer templates after final confirmation. It creates two new adult nobles in the new clan at its fief. They cost no extra gold, use no player companion slots and leave existing tavern characters untouched.
- **Later edits.** Rename or redesign a surviving branch while it belongs to your kingdom. Only clans created by this mod are listed. Retainers can only be added once, at foundation.

## Installation and controls

> **Windows load error**　If the error names `DynastyBranches.dll` and reports `0x80131515`, verify the download source and release checksum first. For a trusted copy, exit the game and launcher, right-click `bin\Win64_Shipping_Client\DynastyBranches.dll`, open **Properties → General**, and select **Unblock** if available. Apply the change to this DLL only.

1. **Choose one installation method.** [Subscribe on Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3860981534) and wait for the download to finish. If you previously installed the mod manually, exit the game, back up `Modules/DynastyBranches` and move it outside the game directory first. For a manual installation, download the DynastyBranches ZIP from [GitHub Releases](https://github.com/koro9/Bannerlord-Mods/releases) and copy the extracted `DynastyBranches` folder into the game’s `Modules` directory.
2. Enable **Dynasty Branches** after the official modules in the single-player launcher. War Sails, Harmony and MCM are not required. Preserve other mods and their load order if your existing save depends on them.
3. Close other windows on the open campaign map and press **Left Ctrl + F8**. The menus are in Simplified Chinese. Choose **册封亲属** (relative) or **册封已招募同伴** (recruited companion), select a founder and a fief, enter a clan name, edit the banner and choose **采用此旗帜** (use this banner).
4. In **分支随员** (retainers), review the adult and child counts. Select **不额外招募** (no extra recruits) or **额外加入 2 名随机 NPC** (add two random NPCs). Check the household, fief and cost before confirming. The completion message lists the two newly generated names.
5. Save to a new slot, exit and reload. Check the new clan’s roster, banner, fief and gold. Verify that the original clan’s remaining members and banner are intact. Use **管理分支家族** (manage branches) for later edits.

## Requirements

- Rule your kingdom and hold at least two towns or castles. Either path transfers **20,000 denars** to the founder and costs your clan **500 influence**. Optional retainers cost nothing extra. This applies only to the mod menu. Vanilla dialogue is unchanged.
- Choose an adult noble in your clan or a recruited wanderer who can lead a party. The player and their spouse are excluded. A promoted companion leaves the companion roster and becomes a noble. The founder and their living spouse must be idle at an unbesieged town or castle owned by your clan. They cannot be in a party, governing, captive, traveling or busy with an issue.
- Choose a fief with confirmed ownership, no governor, siege or pending ownership vote. Hover over a disabled candidate for details.

## Important notes

- **Suggested test.** Record gold, influence and fiefs. Test a relative and a recruited companion on separate copies. Leave the companion in an owned town without dismissing them. Check fees, the kingdom roster, encyclopedia, relation and marriage status. Save separately, restart and let time pass to observe party formation and kingdom activity.

- Retainers join as nobles without invented marriages or blood ties. They may not lead parties immediately. If two distinct templates are unavailable, the grant is canceled. Retry with family only.
- The mod is designed for existing regular saves and recognizes v0.1.x and v0.2.0 branch IDs. Reloading after a grant, long campaigns, removal and compatibility with other mods remain unverified. Actions are blocked in Ironman mode, during saving and during save conversion. Finish any base-game save upgrade separately first.
- The game applies the grant in several steps. If an error occurs, quit without saving and restore your backup. Disabling the mod will not undo saved transfers or remove newly created characters.

[Changelog](https://github.com/koro9/Bannerlord-Mods/blob/main/Modules/DynastyBranches/CHANGELOG.md) · [Report an issue](https://github.com/koro9/Bannerlord-Mods/issues)

This independent project takes inspiration from [LordFromFamily](https://www.nexusmods.com/mountandblade2bannerlord/mods/1453) by sue / suetree. It includes no code or assets from that mod and no game files.
