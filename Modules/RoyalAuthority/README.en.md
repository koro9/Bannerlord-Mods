# Royal Authority

[简体中文](README.md) · koro · v0.4.2 preview · Windows Steam single player v1.5.8.128017

**This build targets Bannerlord v1.5.8.128017.** The Workshop, published ZIP and earlier playtests still correspond to v1.5.7. Back up your original campaign and test loading, saving and reloading on a copy.

**The v0.4.1 preview** adds diplomacy and native army locations. It includes the monarch’s disband command and search fix. Offline checks passed. In-game save loading was verified on v0.4.0 only. Back up your save before updating. The older v0.4.0 ZIP on GitHub does not include these changes.

[Subscribe on Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3861146188) · [All 5 screenshots](../../Docs/Screenshots/RoyalAuthority/README.md) · [Source](src)

[![Compare kingdom strength](../../Docs/Screenshots/RoyalAuthority/01-Intelligence.jpg)](../../Docs/Screenshots/RoyalAuthority/README.md)

## Features

Press **Left Ctrl + F9** on the campaign map or **N** and select **军事情报** in the encyclopedia. The panel uses Simplified Chinese. Select a category, search by name and choose a row for details and available actions. The two optional rules start off and are saved per campaign.

- **Diplomacy** Open 军事情报 → 各国外交 to check wars (交战), alliances (结盟) and peace (和平) even as an independent clan. Search by kingdom and status together or choose 查看外交 under 王国兵力. Clear the search to see all pairs.
- Browse kingdoms, armies, settlements, lords and wanderers. Army locations use the settlement or nearby landmark shown on the vanilla kingdom screen. Sort settlements by loyalty, security, garrison, militia, prosperity or food. Intelligence can reveal enemy information early.
- Only the reigning monarch can disband armies of their own kingdom in Army Command or Military Intelligence → Armies. Vassals cannot use this command even for their own armies. Confirm **解散军团** to release its parties and end its siege orders without spending influence or losing relations. Muster costs are not refunded. Parties in battle or a siege must finish first. The vanilla disband command is unchanged.
- Choose an attack target from a settlement or redirect or recall an eligible siege army.
- Put the eligible player clan first before the fief shortlist is cut. Voting and the final decision remain native.
- As ruler, hire a non-hostile company remotely, including a company under a foreign contract. Review its employer and rate before signing. Busy companies and ordinary vassals are excluded.
- Commission a family party leader or, as ruler, a vassal to gather an army and attack an enemy fortification. Pick the commander, target and supporting parties. The commander’s clan pays native influence costs. Same-clan calls can be free.
- Set independent bandit and minimum-tier restrictions per controlled clan. Tier 3 includes tier 3. The rules cover automatic lord-party hiring, prisoner conversion and rescued soldiers. Existing rosters, player recruitment and garrisons are unchanged.

## Area patrols

Select a friendly town or castle, an available lord party and a term of 7, 15, 30 or 60 days. Your clan patrols for free and may serve indefinitely. Rulers can also assign non-mercenary vassals. The weekly rate is the native call cost with a minimum of one influence. Multiply by the term in days, divide by seven and round up. Approval charges your clan once. Early recall gives no refund.

Patrols operate independently. Each game hour they yield to combat, flight and resupply, then prioritize raids on bound villages and nearby bandits of equal or lower estimated strength. Bandit pursuit is limited to 18 map units from both the party and a protected site. Naval targets require naval capability. Quiet patrols rotate between sites every eight hours. Orders persist in the save and end on recall, expiry, army membership, change of leader or loss of control.

## Remote marriage

Select an eligible relative and a specific candidate. Combine search terms with spaces. Review the clan leader, relation, skills and predicted clan before opening a remote conversation. Cancel or negotiate the specified match in the native barter screen. Native rules determine eligibility and settlement. The player character follows normal courtship.

For testing, check both panel entry points and existing orders on a copied save. Save and reload an active patrol. Try two eligible siblings in one clan, cancel the first proposal and verify the second pair in barter and the resulting clan. Check ordinary conversations afterwards.

## Intrigue

Sponsor an immediate independent rebellion in an eligible foreign town, including a peaceful kingdom, or a town owned by another clan in your kingdom. Castles, villages, your own towns, occupied rebel towns and ongoing sieges or battles are excluded. Leave the target town before acting. The mod sends the former ruling faction’s lord parties outside and leaves garrisons, militia and rebels to the native event. It does not reveal the sponsor or declare war for the player. Each town has a separate 30-day cooldown.

Base cost is 50,000 denars plus 200 influence. Compare town culture with the owner clan and kingdom. Two mismatches cost half, one costs the base amount and zero costs triple, before the loyalty adjustment. Low loyalty reduces the price. Pay normally, use available influence and cover the rest with gold, or pay entirely in gold. Each missing point costs 250 denars. Independent clans can pay in gold.

## Installation

Close the game and back up any manual installation outside the game directory before subscribing on Steam. Wait for the download to finish. For a manual build, copy the complete `RoyalAuthority` folder into `Modules`. Use only one installation method.

Enable Royal Authority after Native, SandBoxCore and Sandbox. Disable standalone Military Intelligence. Harmony 2.3.6 and its MIT license are bundled. Avoid loading conflicting copies.

## Important notes

Individual features, reloading a save made with the mod, long campaigns and removal still need testing. Test on a separate save. Contracts and influence changes persist even after removal. Siege orders expire in 14 game days and stop on siege, peace, loss of command or disbandment. Recall hands control to the game without a refund. Low supplies can delay movement and a high minimum tier can prevent replenishment.
