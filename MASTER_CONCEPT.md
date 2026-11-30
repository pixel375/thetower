# The Tower — Master Concept Notes

Status: pre-production / brainstorming, 2026-11-29. Repository: pixel375/thetower (public). The Tower is a temporary working title, not a cleared commercial name. This is a source/reference document, not the approved implementation specification. See [GAME_PLAN.md](GAME_PLAN.md) for decisions. Preserve original ideas even where later decisions differ. All numerical values, names, visuals, pricing and release scopes below are illustrative unless explicitly approved in the game plan.

## 1. Project intent and approved starting direction

Create a commercially approachable, replayable tower defense game with a persistent mining, crafting and industrial settlement. The owner selected original variation 2 as the foundation and wants to consider/incorporate the proposed additions through a decision-by-decision planning process. The game is separate from Evolvium, which remains a personal experiment. Aim for a simple pitch, intuitive first minutes, meaningful depth, visually satisfying growth and creator-friendly emergent moments, rather than complexity for its own sake.

Pitch: Build an industrial empire, use its resources to develop powerful defenses, and fight increasingly dangerous enemies to unlock new technologies and expand your territory.
Possible tagline: Mine. Build. Defend. Expand.
Design pillars: permanent industrial empire; replayable tower defense; extraordinary tower synergies. Both industry and combat must matter.

## 2. Owner's original variation 2 (cleaned up, preserved)

### 2.1 Persistent settlement and repeatable battles

- The player has a persistent top-down mining settlement, with a central base, nearby forests and resource deposits, and limited initial land. The settlement, unlocked territory, resource inventory, research and upgrades survive the end of a TD run.
- TD runs are separate repeatable battles: a path leads from enemy spawn to the player's defensive base. Enemies become increasingly difficult. Place towers strategically and upgrade them during the run. Enemies that reach the base threaten its survival.
- A slower pace than Bloons TD, with irregular spawns (possibly one enemy per minute or a burst of ten, increasing at higher levels). The player can switch to the mining screen and manage their operation during combat. These timings are examples, not requirements.
- Enemies yield rewards; the run's coins are only usable in that run and reset afterwards. The permanent rewards support industrial expansion and permanent research. Losing or voluntarily ending a run should still contribute toward long-term progress; exact reward rules remain open.
- Spend gems and selected combat items on mining outposts, land expansion and research. Unlock new territory for more building space and resource deposits. Sell surplus resources for gems or buy resources at an exchange rate, subject to later balance decisions.
- Use the mining settlement to develop defenses capable of completing more difficult TD runs, which in turn produce better rewards. The settlement grows continuously over many runs.

### 2.2 Original economy

| Resource | Source | Purpose / persistence |
|---|---|---|
| Wood, stone, copper, iron | Settlement production | Permanent construction and research materials |
| XP | TD runs | Player levels and building capacity unlocks; permanent |
| Keys | RNG per win, higher tier may yield more | Unlock commanders/heroes; permanent |
| Coins | TD runs | Place and upgrade ordinary towers during battle; reset on run end |
| Gems (diamonds) | TD runs, potentially trading | Main persistent map currency |
| Gold, silver, platinum | Killing enemies in TD runs | Combat-exclusive permanent research and unlock materials |

Ordinary towers cost run coins to place in variation 2; the industrial economy pays for permanent research and unlocks. The earlier variation allowed raw materials to build towers during runs, a separate option to evaluate. TD-sourced materials have no storage limit in the original idea; settlement-produced materials are storage capped.

### 2.3 Permanent TD base upgrades

The battlefield base itself can be permanently improved using a combination of gems and mined/combat resources. Examples from the owner:

| Upgrade | Illustrative cost |
|---|---|
| Shield +1 | 5 gems, 100 wood, 50 stone, 10 copper, 1 gold |
| Health regeneration +1/s | 10 gems, 25 copper, 5 platinum, 5 silver |

Other possibilities: health, shield capacity, regeneration. Determine caps, upgrade curves, damage rules and balance later.

### 2.4 Towers

Unlock tower types with permanent resources and gems; unlock upgrades through research (speed, range, strength, efficiency, etc.). Example: Arrow Tower unlock costs 10 gems, 200 wood, 25 stone, 15 gold. Bullet and laser towers are additional examples; their costs are undecided. Placement uses coins in battle; exact distinction between permanent stat research and temporary in-run upgrades must be finalized.

### 2.5 Commanders (main towers/heroes)

Powerful, rare main tower selectable before a run, immediately available to the player; only one may be placed per run (placement cost and exact mechanics to decide). Unlock with keys, gems and rare materials. Original examples: William costs 75 keys, 300 gems, 100 platinum; Gerald is an unspecified additional commander. Each has unique abilities and branching upgrade paths, with upgrades researched permanently and paths chosen inside a run. Illustrative paths: range (T1 +20%, T2 +20%, T3 +20%, T4 full map), strength, earnings (x1.2, x1.5, x2, x3). These are example values, not balanced specifications.

### 2.6 Land and buildings

- Land expansion costs gems; cost increases with distance and amount of land unlocked. New land adds buildable space and resources.
- Buildings cost resources and gems. Original proposal sets per-building limits based on player level.
- Storage shed: +100 capacity per settlement-mined resource per shed. Example max 2 at level 1, 4 at level 5, 6 at level 10, 8 at level 15. Production stalls at capacity.
- Lumber outpost (originally “tree mine”) placed beside trees continuously produces wood; example max 2 at level 1.
- Stone quarry at stone deposits, copper mine at copper deposits, iron mine at iron deposits. Limits and exact costs TBD.

### 2.7 Earlier variation 1 (reference, not selected baseline)

Both battle and mining operation would reset when a run ends; players start with example stocks of 100 copper, 100 iron and 100 wood, spend raw materials on towers, use enemy coins to build mines/outposts/storage and use the resulting materials for defenses and upgrades. Enemies give coins, diamonds and small resource drops. Gems persist for base, tower and starting mining/storage upgrades. The selected variation 2 retains a permanent settlement instead. Consider useful parts (resource linkage, switching screens, slower wave pace) without silently reverting the persistent economy.

## 3. Proposed additions from design discussion (not yet individually finalized)

### 3.1 Four main areas and integrated loop
Battlefield (fight, survive, earn rewards, claim territory); Settlement (mines, production, storage, expansion); Research (towers, recipes, upgrades, technologies); Commanders (collect and specialize). Loop: fight -> earn loot/gems -> expand land -> build industry -> research -> stronger defenses -> harder battles. Keep navigation consistent and complexity progressive.

### 3.2 Battlefield pacing, controls and modes
Replace excessive downtime with semi-random waves, predictable warnings and varied compositions. Include next-assault countdown and enemy preview; mini battlefield preview in settlement, base danger alerts, pause both systems, 1x/2x/4x speed and optional automatic wave progression. Determine whether battle can continue during research and how speed affects settlement production.
Proposed modes: Expedition (fixed waves, captures land); Endless (increasing rewards); Elite assault (difficult enemy combinations); Boss hunt (keys/rare materials); Resource raid (targeted material); Challenge (special restrictions). Modes are candidates, not all required at launch.

### 3.3 Meaningful territory
Consider victory-gated land capture combined with gem costs, rather than only purchasing tiles. New territories may have distinctive resources, abandoned facilities, maps, enemies, relics or commander blueprints. Examples: Pinewood Forest (wood), Old Quarry (stone), Copper Ridge/Fields (copper), Iron Valley (iron), Northern Mountains, Southern Wastes, Ancient Ruins, Deepwood, Abandoned Foundry, Crystal Basin. Illustrative territory tiers and prices (e.g. Pinewood 60 gems/tier 2, Copper Ridge 120/tier 3, Iron Valley 200/tier 4, Ancient Ruins 900/tier 8) are not final. Preserve combat-exclusive metals unless explicitly changed: earlier illustrative maps showing naturally mined gold/silver/platinum conflict with the owner's base economy and are open alternatives, not approved rules.
Example objective: claim Iron Valley -> construct mine -> smelt iron -> research machine gun. Physical world should represent player progress.

### 3.4 Production and logistics
Begin with effortless deposit-based extraction into shared inventory, no mandatory manual conveyors. Introduce deeper manufacturing later: ore -> bars, iron + coal -> steel, copper bars -> wiring, steel -> components, components/wiring -> advanced tech. Proposed buildings: lumber mill, quarry, ore mines, smelter, foundry, workshop, electronics factory, power plant, storage warehouse, laboratory, trading post, command center. Power may enable or boost advanced production. Optional future conveyors, distribution bonuses and logistics networks, only if they improve gameplay. Decide recipes, unlock progression, placement, resource rates, whether deposits deplete, and whether resources transfer automatically.

### 3.5 Currencies, trading and progression
Keep four categories: settlement materials, combat salvage (silver/gold/platinum and possible relics), progression (gems, keys, XP), temporary coins. Explain precious metals as salvage from enemy machinery. Introduce only a few currencies initially (coins, gems, wood, stone), then copper/iron and higher-tier materials/keys. Consider limited trading demand, changing exchange rates and delivery contracts to avoid passive gem farming replacing combat. Trading supplements, not replaces, combat. No real-money gems, mandatory energy limits, 24-hour construction timers or compulsory daily logins proposed.

### 3.6 Towers and research
Distinct roles and meaningful branch behavior rather than redundant stat increases:

| Tower | Role | Candidate paths |
|---|---|---|
| Arrow | Cheap early defense | Piercing / multishot / poison |
| Machine gun | Rapid single-target | Gatling / armor piercing / incendiary |
| Cannon | Area damage | Artillery / cluster / siege |
| Tesla | Chain electricity | Chain lightning / stun / overload |
| Cryo | Slow/freeze | Deep freeze / frost aura / shatter |
| Laser | Sustained heavy damage | Beam splitter / plasma / disintegration |
| Missile silo | Long-range explosions | Barrage / guided / heavy warhead |
| Support | Buff nearby defenses | Damage / speed / economy |

Permanent research examples: reinforced barrels (+5% starting damage), targeting (+10% range), manufacturing efficiency (placement discount), ammunition (new projectile types), experimental weapons (higher tiers). Battle upgrades cost coins and reset, with visibly altered behavior and appearance. Example Tesla branches: Chain Arc (3 hits) -> Branching Arc (8) -> Lightning Storm (hordes); Static Shock -> EMP Pulse -> Time Lock (control); High Voltage -> Overcharge -> Thunder Core (damage). Decide path exclusivity, cross-path rules, upgrade tiers, costs, targeting and unlock requirements.

### 3.7 Commanders
Consider enormous experimental industrial machines with distinct personalities and appearance instead of human heroes; the owner's original human-name examples remain valid alternatives.
- Atlas: siege / barrage / fortification.
- Midas: income / salvage / manufacturing.
- Volta: lightning / EMP / energy support.
- Frost: freeze / shatter / battlefield control.
- Bastion: shields / regeneration / counterattack.
Potential commander XP unlocks cosmetics, abilities and research. Combine random elite/boss key drops with guaranteed milestone keys, allowing directed unlocks and preventing endless unlucky grind.

### 3.8 Signature mechanics: synergies and breakthroughs
Borrow Chainfall and Loot Factory concepts as tower interactions, not separate games. Example combos: Cryo+Cannon shatter explosions; Tesla+metal armor conducts; oil+flame chain ignition; laser+reflector splits beam; cannon+seismic shockwaves; Midas+salvage earns extra loot; Tesla+water conducts; gravity+artillery groups enemies. Make spectacular combinations legible and satisfying.
Every 5 or 10 waves, offer three randomly selected temporary technologies; choose one for current run. Examples: Volatile Ammunition (rare, projectile kills 20% secondary explosion); Industrial Surge (uncommon, +50% settlement production during run); Infinite Voltage (legendary, electrical attacks gain a chain on kill). Balance proc chains, stacking, rarity, exploitation and randomness. Use meaningful choices and rare exciting builds, not unavoidable luck.

### 3.9 Enemies and regions
Normal grunt, runner, armored tank, swarm, shield carrier, regenerator, splitter, detection-requiring phantom, elite juggernaut, tower-disabling disruptor, unit-spawning carrier, bosses with distinct abilities. Factions may vary by region: biological forest enemies, armored mountain enemies, mechanical industrial enemies, experimental-tech late-game enemies. Difficulty should diversify tactics, not only HP inflation. Warnings/readability are important.

### 3.10 Capacity, offline production and waiting
Alternative to strict per-type caps: total infrastructure slots increase with level; choose more mines versus storage. Example offline model: base capacity 100 + 100 per shed, mine rate 30/hour, two mines/two sheds => 60/hour and 300 capacity, starting empty fills after 5h. These are illustrative. Offline production capped by storage; active play must be rewarding without waiting. Decide whether offline generation exists, how clocks/caps work, how active speed scales, and whether storage is per resource or shared. No pay-to-skip waiting.

### 3.11 Technology ages (optional progression structure)
Frontier (wood/stone/arrow towers); Industrial (copper/iron/steel/cannons/factories/machine guns); Electrical (power, Tesla, advanced components); Advanced (electronics, lasers, missiles, robotics); Experimental (plasma, gravity, fusion, commander technologies). Visibly transform settlement from small outpost to futuristic industrial complex. Decide whether ages fit setting, pacing and player freedom.

### 3.12 First-hour experience and long-term progression
Illustrative pacing: 0–2 min place arrow tower; 2–5 min first waves; 5–8 min first expedition victory/gems; 8–12 min lumber and quarry; 12–15 min first research; 15–25 min capture neighbor; 25–35 min copper operation; 35–45 min new tower/synergies; 45–60 min first boss/key/blueprint.
Rewards across time scales: seconds (kills/coins/effects); minutes (placement/upgrades/breakthroughs); session (victory/land/buildings); multiple sessions (new towers/commanders/production); dozens of hours (ages/advanced industry); endgame (experimental builds/endless/optimization). Ensure meaningful goals and avoid endless low-value grind.

### 3.13 Visual identity and UI
Proposed colorful stylized 2D/top-down battlefield with clear readable towers, enemies and projectiles; stylized isometric or consistent top-down settlement. Other candidates: industrial pixel art, steampunk. Avoid dark cluttered realistic graphics unless deliberately chosen. Upgrade appearance changes, animated drills, smoke, lights and satisfying hits; build for clarity at different zoom levels and Steam Deck controls. Tutorial should introduce one mechanic at a time. Reference art is inspiration only; no assets selected.

### 3.14 Commercial and technical proposal
Primarily offline premium single-player Steam title, Windows and Steam Deck initially; suggested Godot 4/GDScript, subject to decision; free demo, illustrative US$12.99–19.99 launch pricing, no microtransactions, later content updates (regions/towers/commanders/tech). No promise of sales or final price. Build data-driven definitions and automated balance tests, regression tests and visual/functional verification. Research trademark/store-name conflicts before commercial naming; The Tower is temporary. Consider localization architecture early, creator-friendly clips, readable store hook, private testing, itch.io/Steam demo, creator outreach and Steam Next Fest when ready. Track retention/feedback rather than assuming viral success. Prior discussion of Slotbound motivates approach, not a guarantee.

### 3.15 Initial playable prototype proposal
One persistent expandable settlement with 3 deposits; one TD map/path/base; four towers (arrow, cannon, machine gun, Tesla); five enemy types (normal, fast, armored, swarm, boss); three extraction types (wood, stone, copper); automatic production/storage; small ~10 unlock research tree; persistent settlement/resources/research/XP; randomized breakthrough choices; one territory capture; one commander to unlock; speed and pause. Prove fun and complete progression loop before building full content. Scope to be approved, not an implementation task yet.

### 3.16 Risks and mitigations
Too many currencies -> stagger introductions. Too many menus -> clear navigation. Boring battle -> pacing, combinations and visual effects. Tedious mining -> automatic production. Forced grind -> milestone rewards and generous early pacing. Meaningless research -> new behaviors. Balance -> automated simulations and playtesting. Overwhelming tutorials -> contextual learning. Scope creep -> validate core loop first. Main risk is becoming another complex technical experiment instead of a player-friendly game.
Concept comparison from discussion: Chainfall is smaller/easier to market; Loot Factory, Junkyard Millionaire, Avalanche, Monster Buffet, Last Train Standing, Cosmic Collector and Dungeon Vending Machine are alternative concepts, not planned features. TD + industry offers substantial depth and retention potential but larger development scope. Earlier subjective ratings: core 9/10, progression 10, replayability 9, accessibility 8, visual marketing 8, originality 7, solo feasibility 6; these are opinion, not market evidence.
Comparable games to study: Bloons Monkey City (persistent city/capture), Mindustry (industry/defense), Nordhold (economy/TD/roguelite), Tower Factory (production/TD), Infinitode 2 (research/mining), The Tower - Idle Tower Defense (progression/currencies, also potential naming conflict). Bloons TD inspires accessible combat. Validate current competitive landscape separately. Creator-video opportunities: giant armies, massive Tesla chains, industrial growth from lumber mill to nuclear fortress, extreme wave survival, powerful tower builds. Do not script misleading claims about capabilities.

## 4. Optional future online systems (owner's MAYBE ideas)

### 4.1 Steam Inventory / Community Market
Potentially discover rare tower variants, commanders, experimental upgrades, factory variants, skins, decorations, seasonal or founder items; allow trading/selling through Steam Community Market if supported and approved. Acquisition ideas: boss drops, rare blueprints, high-tier battles, research discoveries, achievements, territory milestones, seasonal challenges, early rewards. Example collectibles: Golden Tesla (legendary), Atlas MK-II (epic), Overcharge Module (rare), Experimental Reactor (mythic). Earlier fictional market prices are not targets or guarantees.
Essential content remains attainable without extra payments; no paid randomized loot boxes. Prefer sidegrades or cosmetic variants rather than buyable superior power, especially with PvP. Need trusted issuance, anti-duplication, replay protection, secure inventory and abuse prevention. Offline save editing cannot be trusted to grant valuable tradable items; investigate Valve inventory eligibility and serverless versus trusted server model before commitment. Keep marketable inventory separate from offline progression; no client-side secrets. Valve approval, infrastructure, rules, cost and viability unresolved. References: https://partner.steamgames.com/doc/features/inventory and https://partner.steamgames.com/doc/features/inventory/schema

### 4.2 Online competition and PvP
Conditional on consistent player population and demand. Potential modes: identical seeded waves competitive survival (last alive wins); sabotage (send extra enemies using coins); co-op shared base; industrial warfare (manufacture attacking units); weekly seeded tournaments; asynchronous competition against recorded performances; global leaderboards (wave, speed, challenge scores). Start with asynchronous/weekly competition if appropriate, since simultaneous player demand is lower. Ranked standard mode may normalize stats/loadouts; unrestricted mode may allow personal rare items/upgrades. Avoid pay-to-win. Need fair seeds, deterministic/reproducible simulation, validation/anti-cheat, networking, matchmaking, disconnect handling and maintenance. Steamworks lobbies/networking may help; https://partner.steamgames.com/doc/features/multiplayer
Do not advertise a "Coming Soon" multiplayer button until scope is actually committed. Do not promise either feature at launch.

### 4.3 Conditional roadmap
Proposed launch: offline TD, permanent settlement, research, rare discoveries, local stats/achievements. Steam achievements/leaderboards at launch or shortly after if feasible. Investigate inventory during planning; market trading, weekly challenges, co-op, real-time PvP and ranked matchmaking are conditional post-launch possibilities. Use modular simulation, stable IDs, versioned saves, separated inventory and clear interfaces so optional online systems can be added without making core offline play dependent on servers. Do not implement speculative online backend now.

## 5. Planning workflow
The next phase is an interactive design review, one decision at a time. Ask the owner multiple distinct options for ONE decision, with a short tradeoff explanation and recommendation; accept custom/hybrid answers. Record the answer in GAME_PLAN.md, including exact implications, dependencies and any unresolved parameters. Never silently convert these brainstorm notes into approved requirements. Where choices conflict, the newest explicit owner decision controls and superseded decisions remain traceable. Update blueprint after each answer; do not begin implementation until directed. All changes should be reviewable on the repository main branch.
