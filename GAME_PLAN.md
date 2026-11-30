# The Tower — Game Plan / Development Blueprint

Status: **Pre-production — design interview in progress.**
Working title: The Tower (temporary, not commercially cleared).
Repository: pixel375/thetower; main branch.
Reference: [MASTER_CONCEPT.md](MASTER_CONCEPT.md) contains the original variation 2 and proposed additions, not final requirements.

## 1. Confirmed foundation

- The project is a standalone commercially oriented tower defense game, not Evolvium.
- The owner's variation 2 is the selected foundation: persistent mining/industrial settlement linked to repeatable tower defense battles, with permanent development and research between runs.
- The design will evaluate and incorporate the proposed improvements through individual owner decisions.
- Steam Community Market and online PvP are MAYBE features, conditional on feasibility and a sustained audience; not launch promises.
- No gameplay implementation is authorized at this stage. This file will become the authoritative development blueprint after decisions are made.

## 2. Decision process

1. Read MASTER_CONCEPT.md and this file at the start of each planning session.
2. Ask exactly one focused design question at a time, offering multiple viable options, short tradeoffs and a recommendation. A custom or hybrid answer is valid.
3. After the owner answers, record the actual choice, rationale if supplied, gameplay implications, constraints, dependent decisions and any numerical parameters that remain open. Commit to main before moving to the next question.
4. Distinguish APPROVED, PROPOSED, OPEN, DEFERRED and SUPERSEDED. Recommendations do not count as owner approval. Illustrative balance values remain placeholders unless approved.
5. Preserve earlier decisions when revising them: mark superseded entries and identify the replacement. Resolve conflicts explicitly.
6. Maintain a coherent blueprint organized by system, with decision IDs and a decision log. Do not silently invent requirements. Review cross-system consistency and scope before development.
7. Do not start the interview until the owner instructs us to begin; do not start implementation until authorized.

## 3. Decision queue (all OPEN unless noted)

The sequence is a proposed agenda; split each topic into individual decisions. Progress in dependency order and adapt to owner answers. No choices have been made within these topics yet.

| ID | Topic | Matters to decide |
|---|---|---|
| A | Vision and identity | Audience, core hook, genre emphasis, setting, tone, simplicity versus depth, commercial working identity |
| B | Overall gameplay loop | Relationship between settlement and combat, screen switching, battle-to-settlement flow, session length, loss and retreat |
| C | Battlefield fundamentals | Map layout, camera, placement grid/free placement, paths, spawning, wave timing, warning system, speed/pause, victory/failure conditions |
| D | Permanent world | Settlement layout, expansion method, territory unlocking, resource deposits, regional variety, capture rewards |
| E | Economy | Initial inventory, XP, gems, coins, keys, combat salvage, acquisition/spending, trading, sinks, resource caps, progression pacing |
| F | Extraction and construction | Building costs, placement, mine rates, limits, storage, offline/active production, upgrades, construction timing |
| G | Manufacturing | Raw versus refined materials, recipes, power, shared inventory, logistics, crafting, optional automation |
| H | Defensive base | HP, shield, regeneration, upgrades, limits, damage rules |
| I | Towers | Starting roster, unlocks, placement costs, stats, targeting, roles, permanent research versus in-run upgrades, branch/cross-path rules |
| J | Commanders | Theme, one-per-run rule, availability, unlock keys, selection, upgrade paths, abilities, XP, collection |
| K | Synergies and discoveries | Interactions, chain reactions, breakthrough cadence, choice count, rarity, temporary vs permanent bonuses, balance |
| L | Enemies and bosses | Archetypes, factions, abilities, escalation, composition, bosses and loot |
| M | Battle modes | Expedition, endless, elite, boss hunt, resource raids, challenges, mode-specific rewards |
| N | Research and long-term progression | Tech tree, ages, level progression, milestones, endgame, replayability and grind prevention |
| O | Player experience | First hour, onboarding, menus, HUD, accessibility, visual feedback, audio, art direction, controls and Steam Deck |
| P | Collectibles and optional online | Offline rare discoveries, market eligibility/security, cosmetic vs gameplay items, trusted issuance, leaderboards, asynchronous competition, co-op/PvP gates |
| Q | Technical design | Engine/language, platforms, simulation architecture, save schemas, stable IDs, test strategy, balance tools, performance, content data, localization |
| R | Commercial strategy | Premium pricing, demo scope, store name clearance, localization, Steam features, creator outreach, marketing and launch readiness |
| S | Prototype and development roadmap | Minimum playable slice, acceptance criteria, playtesting, iterative milestone plan, launch scope and deferred work |

## 4. Approved system specifications

Populate only after the relevant owner decisions. Until then, consult the master concept for options, not instructions to implement them.

### A. Vision and identity

**A-01 — Primary gameplay focus (APPROVED):** Hybrid of B (equal focus) and D (player-driven focus). Tower defense and the persistent industrial settlement are equally important design pillars, with meaningful gameplay and progression on both sides. Players are free to favor either activity and choose how to allocate their playtime; do not enforce a fixed 50/50 time split. Both systems remain connected and relevant to overall progression. Exact reward balance, resource dependencies and activity pacing remain open for later decisions.

**A-02 — Accessibility and gameplay depth (APPROVED):** Easy to learn, difficult to master (option D). Begin with intuitive tower placement, simple extraction and a readily understandable gameplay loop. Gradually introduce meaningful resource management, manufacturing, research, tower specializations and synergies. Provide deeper late-game optimization opportunities for experienced players without requiring casual players to master them in order to make meaningful progress. Teach mechanics progressively through play, maintain a readable interface, and make strategic mastery rather than interface complexity the source of challenge. Exact onboarding, difficulty settings and advanced mechanics remain open.

**A-03 — World setting and technological identity (APPROVED):** E, evolving technological civilization. Start with primitive tools, wooden structures, basic extraction and arrow towers; progress through industrial machinery, electricity, modern weapons, robotics and eventually futuristic experimental technologies. Advancement should be visible in the settlement, towers, equipment and defensive capabilities, not merely numerical stat increases. The evolving setting supports future technological content. Exact era boundaries, research prerequisites, enemy lore, visual style and progression pacing remain open.

**A-04 — Atmosphere and personality (APPROVED):** Hybrid D+E, stylized but mature with a relaxing settlement and exciting battlefield. Use a coherent, attractive, colorful visual identity across technological eras, with recognizable industrial machinery; avoid excessively childish, gritty or realistic military presentation. Settlement play should feel peaceful and satisfying, with animated machinery and a relaxing soundscape. Combat should deliver escalating spectacle, impactful weapons, dramatic moments and readable effects. The contrasting experiences should complement each other without becoming visually disconnected. Exact art direction, audio and effect intensity remain open.

**A-05 — Signature gameplay hook (APPROVED):** Custom F, emphasizing C and D. Combine all five pillars: technological evolution, extraordinary tower synergies, permanent empire expansion, rare discoveries/collecting and increasing combat power. The distinctive player fantasy and primary selling points are building an increasingly expansive permanent industrial empire and discovering/collecting rare towers, commanders, blueprints, experimental technologies and special upgrades. Technology progression and exciting tower combinations support these core attractions; combat power and records sustain replayability. Keep collection meaningful and empire growth tangible. Do not interpret this as approval of paid loot boxes, tradable power or any specific rarity/drop system; those rules and market feasibility remain open.

**A-06 — Story and world lore (APPROVED):** Hybrid A+B, strongly gameplay-first. Owner dislikes story-heavy games and wants to jump directly into gameplay. Use minimal background context only where it naturally explains the world, enemies, equipment or terminology. Short optional descriptions are acceptable; no mandatory narrative, cutscenes, lengthy dialogue, story-driven campaign, lore collection requirements or story gates. Onboarding should be practical and playable rather than narrative exposition.

Section A vision decisions complete for this planning pass; detailed art, onboarding, naming and commercial decisions will be addressed in their dedicated sections.
### B. Overall gameplay loop

**B-01 — Simultaneous gameplay / main world (APPROVED):** Option A, completely separate activities. The persistent mining settlement is the main world and home hub. Players choose when to initiate tower defense runs, framed as resource-gathering expeditions. Settlement production continues automatically during expeditions, but players cannot manage settlement buildings or research until the run ends and they return to the main world. Do not require simultaneous battlefield/settlement management or screen-switching during combat; this supersedes the simultaneous screen-switching proposal in the master concept. Both gameplay pillars remain equally important under A-01; the settlement being the main hub does not imply a required time allocation. Exact expedition selection, duration, return conditions, production timing and reward settlement remain open.

**B-02 — Expedition structure (APPROVED, refined by B-03):** Option D, victory objective with optional continuation. A standard TD expedition has a defined minimum victory objective. Upon completing it, the player can return to the settlement with earned rewards or continue into an endless resource-only phase under B-03. Victory is a clear milestone, not a forced ending. The earlier suggestion of rarer rewards during continuation is superseded by B-03. Exact wave counts and availability of specialized modes remain open.

**B-03 — Defeat, withdrawal and reward retention (APPROVED):** Custom wave-by-wave banking and completion rewards. During the normal expedition, each successfully completed wave banks its earned combat resources (e.g. gold, silver, platinum) and XP permanently. Defeat or voluntary withdrawal mid-wave forfeits everything earned in that unfinished wave only; all earlier banked rewards remain protected. Completing the expedition's defined victory objective grants gems, bonus XP, bonus resources, and rare-item rewards/discovery opportunities; exact quantities and rarity probabilities remain open. Award the completion reward once per completed expedition, not again during its continuation. After victory, the player may enter an optional endless continuation which earns only additional resources at a reduced earning rate; enemy difficulty increases substantially faster. No XP, gems or items (including rare items) are earned during endless continuation. Completed continuation waves bank their eligible resources; defeat or withdrawal during an unfinished continuation wave forfeits that wave's earnings only. Previously secured completion rewards remain protected. Run-local coins are governed by the existing temporary battle economy; their generation/handling in continuation remains to be finalized separately, as do key eligibility in completion rewards, the resource reduction formula, difficulty curves and exact extraction controls. Reward UI must clearly distinguish banked, at-risk, completion and continuation earnings.

**B-04 — Expedition selection and unlocks (APPROVED):** Custom, partly D, with player-level-based access as the primary progression mechanism. Use the regional expedition concept with replayable difficulty tiers and potential special expeditions, but make player XP and resulting player levels meaningful by tying expedition availability primarily to level requirements rather than relying on consecutive tier victories alone. Regions and tiers may provide different enemies, layouts, resources and discovery opportunities. Exact regional structure, level thresholds, secondary victory or territory prerequisites, special expedition availability and selection interface remain open; do not treat the illustrative regions, tier ranges or reward tables as approved. Earlier expeditions remain candidates for replay under this structure.

**B-05 — Expedition duration (APPROVED):** Hybrid D+E, progressively longer expeditions with player choice. Early expeditions should be short and approachable; longer, more demanding expeditions become available as players progress. Retain short, medium and long expedition choices across appropriate unlocked difficulty levels, including meaningful short-session opportunities in the endgame. Different durations may offer distinct reward opportunities, but balance rewards so one duration does not invalidate the others. Illustrative normal-speed targets (beginner 5 min, early 15 min, mid-game 30 min, late 45 min, endgame 60 min) are not fixed requirements. Optional endless continuation is excluded from standard duration and follows B-03. Exact durations, wave counts, reward rates, speed controls and save/resume behavior remain open.

**B-06 — Expedition saving and resuming (APPROVED):** Option E, automatic saving with crash recovery. Automatically checkpoint completed waves and safely save on intentional game exit, enabling the player to resume their unfinished expedition on reopening. Unexpected crashes recover from the most recent valid checkpoint. Permit only one active expedition; do not offer manual checkpoint reloads to reroll rewards. Preserve banked rewards and completion rewards exactly once, consistent with B-03, using atomic/versioned save handling, corruption recovery and backup saves. Autosave the settlement as well. Suspending an expedition is not voluntary withdrawal and must not grant unfinished-wave rewards or permit settlement management during the suspended run (B-01). Steam Cloud compatibility is a design objective, with synchronization details to be decided in technical planning. Local save integrity is not sufficient verification for future marketable items. Exact mid-wave safe-exit snapshot granularity, recovery behavior and save schema remain open technical details.

Section B core gameplay loop decisions complete for this planning pass. Detailed wave controls, economy, special modes and technical save design remain for their dedicated sections.
### C. Battlefield fundamentals

**C-01 — Battlefield perspective (APPROVED):** Option B, angled top-down (2.5D). Use a clear, slightly angled overhead view with visible tower/building height and depth, inspired by the readability of Bloons TD 6 rather than a freely rotating full-3D camera. Prioritize recognizable silhouettes, clear paths, accurate tower placement and readable combat effects; tower appearance should evolve substantially with upgrades and technological progression. Maintain performance during large battles. Rendering implementation (2D sprites, 3D assets with fixed camera, or hybrid), camera controls and settlement perspective remain open; this is a visual perspective decision, not an engine or asset-pipeline decision.

**C-02 — Camera navigation and battlefield size (APPROVED):** Option D, progressively expanding battlefield sizes. Early expeditions use compact battlefields that fit on screen; advanced expeditions introduce larger maps, longer paths and potentially multiple enemy entrances. All maps support zoom, panning and a convenient fit-to-map overview control; larger maps provide a minimap. Maintain readable tower silhouettes, enemy visibility and placement accuracy across supported zoom levels. Larger maps should add strategic opportunities without needlessly burdening the player. Exact map dimensions, camera limits, minimap behavior and route topology remain open.

**C-03 — Tower placement system (APPROVED):** Option D, free placement with strategic terrain. Players may place towers freely on suitable terrain, respecting enemy paths, obstacles, tower overlap and individual tower footprints. Larger towers may require more space. Terrain should provide strategic opportunities and construction restrictions, introduced gradually from straightforward early maps to more specialized later maps. Candidate mechanics include elevation-based range bonuses, aquatic tower placement, forest construction restrictions and terrain-specific bonuses; exact terrain types, modifiers, footprints and obstacle behavior remain open. Provide optional placement snapping for players who prefer organized defenses while retaining free placement as the default. Placement previews should clearly communicate validity and relevant terrain effects.

**C-04 — Enemy paths and route manipulation (APPROVED):** Custom A+B. Early-tier battlefields have one predetermined enemy path toward the base. Higher tiers introduce multiple predetermined paths and entrances, potentially branching or converging, increasing strategic demands progressively. Players place defenses around these routes but do not construct enemy mazes or manipulate routes as a core mechanic. Path count, geometry, entrance distribution and tier thresholds remain open for map design.

**C-05 — Enemy spawning and wave composition (APPROVED):** Option A for initial development. Use predetermined wave compositions, enemy counts, spawn sequences/timing and assigned entrances where applicable. Replaying the same expedition produces the same enemy waves, supporting learnable strategies, predictable difficulty and reliable balance testing. Keep wave definitions data-driven so future alternatives can be explored without rewriting the core combat simulation. Option D (controlled procedural randomness within difficulty budgets, combined with deliberately designed milestone/special waves) is explicitly DEFERRED for future exploration, not a current implementation requirement. Exact wave definitions, timing, milestone frequency and enemy balance remain open.

**C-06 — Wave initiation and preparation (APPROVED):** Option D with modifications. Default to manual wave initiation for new players: between waves, display a Start Wave button and wait for the player's input. Provide a simple Auto toggle; when enabled, subsequent waves start automatically after the preceding wave is cleared, without a user-configurable countdown or preparation-time selector. Disabling Auto restores the manual Start Wave button for the next wave; it does not interrupt a wave already underway. Persist the player's Auto/manual preference across future rounds and expeditions, including game restarts, until the player changes it. Preparation time does not itself award combat rewards. Upcoming-wave previews and exceptional transitions (such as the expedition victory/continuation choice under B-02) must remain compatible with this system; exact preview and transition details remain open.

**C-07 — Battle speed and pause controls (APPROVED):** Option B, standard speed controls. Provide 1×, 2× and 4× battle speed settings immediately to all players, with a pause/resume control; no level-based speed unlocks or higher-speed progression requirements. Speed changes should accelerate combat simulation consistently without changing per-wave difficulty or rewards. Settlement production must not be multiplied by combat speed; its time basis and offline production rules will be finalized separately. Exact control layout, speed preference persistence, and permitted actions while paused remain open.

**C-08 — Construction during combat (APPROVED):** Option D, anytime including while paused. Players can instantly place, upgrade and sell towers during active waves, between waves and while battle simulation is paused, subject to available run coins, unlocks, valid placement and tower-specific restrictions. No tower construction or upgrade timers. While paused, construction decisions take effect without advancing enemies, attacks or resource generation; resume continues from the resulting battlefield state. This supports strategy rather than reaction-speed requirements and is compatible with manual/automatic waves and standard speed controls. Refund percentages, relocation rules and any special tower restrictions remain open.

**C-09 — Tower selling and relocation (APPROVED):** Option D, researchable refund and relocation improvements. Initially, selling towers returns a partial refund of actual run coins invested in purchase and upgrades, and direct relocation is unavailable. Permanent research can increase the refund percentage, unlock relocation and reduce relocation costs. Direct relocation is restricted to between completed waves, retains tower upgrades and requires a valid destination footprint; selling remains available during combat and while paused under C-08. Prevent profit from repeated buying, upgrading, selling or relocating. Suggested refund percentages (70% initially, potentially 85–95% with research) and relocation fees (e.g. 10%) are illustrative rather than approved balance values. Exact research prerequisites, caps, rounding, special tower exceptions and relocation fees remain open.

**C-10 — Starting battle conditions (APPROVED):** Option D, difficulty-based starting coins with permanent bonuses. Each expedition defines a starting run-coin allowance appropriate to its difficulty and initial enemies. Permanent economic research, applicable commander bonuses and potentially rare technologies may increase this allowance. Starting coins are separate from persistent settlement resources; do not charge mined materials merely to attempt a standard expedition. This allows higher-tier expeditions to begin with meaningful challenges rather than unnecessarily repeating weak opening waves. Exact starting allowances, bonus formulas, stacking rules, applicable commander/technology effects and initial deployment details remain open for economy and tower design.

**C-11 — Upcoming wave information (APPROVED):** Option B, basic wave preview. Show the next wave's enemy types and quantities in a clear, concise preview, available to all players without research prerequisites. Do not clutter the wave preview with detailed HP, armor, movement speed, resistances, abilities or spawn entrance statistics. Detailed enemy reference information elsewhere, if desired, remains a separate design decision. Research-gated wave intelligence and extended future-wave previews are not part of the approved scope. Keep the preview compatible with manual and automatic wave progression under C-06.

**C-12 — Enemy damage to the base (APPROVED):** Option E, enemy-specific damage scaled by remaining health. Each enemy archetype has a defined maximum breach damage. When an enemy reaches the base, apply a single damage event scaled by its remaining health fraction (maximum breach damage × current HP / maximum HP), then remove the enemy from the battlefield; enemies do not remain to continuously attack the base. Partial damage inflicted by towers therefore reduces the threat of a surviving enemy. Exact breach damage values, rounding/minimum damage, shield absorption and regeneration interactions remain open for balance and defensive-base design. The example juggernaut values shown during the interview are illustrative only.

Section C battlefield fundamentals complete for this planning pass. Detailed enemy, tower, defensive base, terrain and combat economy specifications remain for their dedicated sections.
### D. Permanent world

**D-01 — Settlement visual perspective (APPROVED):** Option B, angled top-down (2.5D), consistent with the battlefield perspective in C-01. Buildings, natural features and machinery should have visible height and depth, with a coherent visual identity and reusable environmental assets where practical. Make the settlement feel alive through appropriate animations such as rotating drills, swaying trees, factory smoke, operating machinery, visible resource extraction/transport and visual building changes as upgrades progress. These are visual presentation goals, not approval of a mandatory logistics simulation. Exact camera controls, rendering implementation and art pipeline remain open.

**D-02 — Settlement map and expansion structure (APPROVED):** Hybrid E+A. Use square land plots for permanent settlement expansion, beginning with a deliberately designed central starting region with guaranteed essential resource access sufficient for early progression. Beyond the starting region, reveal procedurally generated plots as players expand outward, with deliberately designed landmarks and opportunities for rare discoveries (e.g. rich deposits, abandoned facilities and rare resource fields). Keep plot boundaries and expansion interactions intuitive while terrain within plots retains a natural appearance. Support extensive long-term expansion rather than a small fixed world; do not promise literally unlimited simulation size. Generation must preserve a stable world and avoid progression-blocking resource scarcity. Exact plot sizes, starting ownership, seed rules, resource distribution, expansion limits, landmark frequency, unlock requirements and construction grid rules remain open.

**D-03 — Land expansion requirements (APPROVED):** Option E, standard expansion with special territories. Ordinary neighboring land plots are unlocked using gems and appropriate player-level requirements; routine expansion does not require a separate battle for every plot. Special territories containing particularly valuable deposits, abandoned facilities or rare discoveries may additionally require a specific expedition victory. This reinforces the value of XP and combat rewards while keeping everyday settlement expansion accessible. Exact gem costs, level thresholds, special territory eligibility, victory prerequisites and expansion cost curves remain open. Illustrative plot prices and levels are not approved balance values.

**D-04 — Land visibility and exploration (APPROVED):** Option C, visible terrain with hidden discoveries. Before purchasing an unowned plot, players can identify general terrain, forests, mountains and ordinary resource types/deposits, allowing informed expansion decisions. Exact deposit richness/quality, hidden treasures and rare discoveries are revealed after unlocking the plot. Essential resource access must not depend on luck (D-02). Special-territory purchase requirements must remain visible before commitment (D-03). No research-gated surveying system is approved. Preserve generated plot contents consistently to prevent rerolling via save/reload. Exact discovery tables, rarity, presentation and reveal timing remain open; example probabilities are not approved balance values.

**D-05 — Natural resource depletion (APPROVED):** Option D, unlimited natural resource deposits with varying permanent richness. Deposits do not deplete or lose productivity through extraction, and established mining operations remain useful indefinitely. Each deposit has a stable richness/production modifier revealed when its plot is unlocked (D-04); exceptional deposits can provide enduring production advantages and encourage exploration and specialized industrial districts. Production remains subject to storage capacity and applicable building/operational rules. Ensure ordinary deposits support normal progression without requiring rare finds. Exact richness categories, multipliers, distribution and interaction with mining upgrades remain open; example values such as 0.5×–15× and rarity names are illustrative, not approved balance values.

**D-06 — Settlement building placement (APPROVED):** Option D, grid-based construction with natural resource placement. Settlement buildings snap to a construction grid within suitable owned land, with building-specific footprints; advanced facilities may require larger areas. Extraction facilities must be adjacent to or within an appropriate range of their corresponding natural resource deposits. Ordinary buildings such as factories, warehouses and laboratories can be placed on any suitable owned construction tiles. Support building rotation where applicable and clear previews of occupied tiles, placement validity and eligible deposits. This settlement grid is distinct from the free-placement battlefield system (C-03) and the larger square land plots (D-02). Exact tile sizes, footprints, extraction ranges, overlapping deposit access and neighboring-building bonuses remain open.

**D-07 — Settlement headquarters (APPROVED):** Option D, permanent central headquarters and regional command centers. The original headquarters remains fixed at its starting location, is upgradeable, and visibly evolves with technological advancement. Headquarters upgrades can unlock settlement capabilities and infrastructure; exact progression dependencies remain open. As the empire grows, players can construct additional regional command centers offering optional localized industrial benefits, potentially specializing in mining, forestry, manufacturing or storage. Ordinary buildings must not require command-center coverage to operate. Exact bonuses, specialization rules, coverage areas, stacking, unlock conditions and headquarters upgrade costs remain open. Example age-specific appearances are illustrative.

**D-08 — Building relocation and demolition (APPROVED):** Option E, free relocation with layout editing mode. Players can freely move eligible settlement buildings while retaining all upgrades, and a dedicated layout editor allows multiple building moves to be staged before validating and confirming the arrangement. Original headquarters remains fixed (D-07); extraction facilities must maintain eligible deposit access (D-06); all final footprints must fit suitable owned land without overlap. Demolition returns a partial refund of invested resources, with exact refund rates and handling of stored inventory, active manufacturing jobs and special structures to be finalized separately. Layout changes must not duplicate buildings/resources or grant production from invalid intermediate states. Ordinary relocation does not consume resources. Exact editor controls and implementation details remain open.

**D-09 — Roads and transportation infrastructure (APPROVED):** Option E, optional technologically evolving transportation networks. Resources enter the shared inventory automatically without mandatory road, rail, conveyor or vehicle connections. Players can construct and upgrade transportation infrastructure to earn optional industrial efficiency bonuses, with visual activity evolving alongside technological advancement (e.g. carts, railways, trucks and autonomous vehicles). Buildings remain functional without connections; visual transportation is not a prerequisite for resource delivery. Avoid mandatory routing, congestion management and logistics bottlenecks. Exact network eligibility, bonus formulas, stacking, technology unlocks, infrastructure costs and visual simulation details remain open. Example technologies and percentages are illustrative only.

**D-10 — Terrain modification and land preparation (APPROVED):** Option E, researchable terrain modification with protected deposits. Early settlement development supports basic clearing of ordinary vegetation and small obstacles; technological advancement unlocks more capable terrain preparation and ways to construct on previously unsuitable land. Permanent resource deposits, unique discoveries and designated major geographical features must be protected from irreversible destruction. Distinguish ordinary decorative vegetation from protected renewable resource deposits (D-05). Terrain modifications must respect owned land, existing structures and placement rules (D-06). Specific tools such as bridges, tunnels, advanced foundations and artificial platforms are illustrative proposals, not individually finalized features. Exact costs, unlocks, terrain restrictions and restoration rules remain open.

**D-11 — Settlement safety and environmental threats (APPROVED):** Option E, safe settlement with beneficial environmental events. The permanent settlement is protected from hostile attacks, destructive disasters, machinery breakdowns, deterioration and mandatory repair/maintenance. Occasional beneficial environmental or industrial events may grant temporary production bonuses, bonus resources or other opportunities without jeopardizing accumulated progress. Missing an event must not incur a penalty; do not require constant monitoring. Ordinary resource, storage and operational constraints remain applicable. Example rainfall, geological discoveries, industrial breakthroughs and travelling merchants are candidate events rather than individually approved features. Exact event frequency, duration, rewards, offline behavior and notification rules remain open.

**D-12 — Environmental variety and biomes (APPROVED):** Option E, specialized resource biomes with progression-based environments. Different biomes provide distinct resource concentrations and opportunities for specialized industrial districts; higher player levels and technological advancement unlock access to increasingly unusual environments and discoveries. Procedural generation should create natural transitions between neighboring biomes and maintain guaranteed essential resources in the starting region (D-02). Biomes must not introduce destructive environmental threats or mandatory survival mechanics (D-11). Temperate grasslands, forests, mountains, arid regions, frozen regions and anomalous regions are candidate environments, not individually finalized content. Exact biome roster, generation rules, resource distribution and progression requirements remain open.

Section D permanent world fundamentals complete for this planning pass. Detailed economy, extraction, manufacturing, construction, research and presentation rules remain for their dedicated sections.
### E. Economy

**E-01 — Resource categories and economy complexity (APPROVED):** Option D, gradually expanding economy. Begin with a small, approachable set of resources, introducing additional natural materials, refined products, manufactured components and specialized materials as technological ages progress. Distinguish settlement extraction/manufacturing resources, expedition-earned materials, temporary run coins, permanent gems, unlock keys and player XP. Maintain long-term uses for older resources rather than making them obsolete. Do not impose an arbitrary final resource count; content scope should be governed by meaningful gameplay and accessibility. Wood, stone, copper and iron are starting-resource candidates from the original concept; other examples and age-by-age resource counts shown during the interview are illustrative rather than a finalized catalog. Exact resource roster, source exclusivity, storage and exchange rules remain open.

**E-02 — Resource acquisition and exclusivity (APPROVED):** Option E, primary and secondary acquisition sources with trading. Maintain distinct primary acquisition methods for industrial materials (settlement extraction and manufacturing) and combat materials (expeditions). Eligible materials may also be obtained in smaller quantities through secondary sources, such as combat loot, settlement discoveries or trading. Enable exchanges of eligible materials at balanced rates so players can specialize without making either gameplay pillar irrelevant (A-01). Special currencies, collectibles and progression rewards should retain their intended acquisition restrictions; trading supplements rather than replaces gameplay. Exact material eligibility, secondary drop rates, trade rates, limits, market mechanics and special currency rules remain open. Example acquisition tables are illustrative only.

**E-03 — Material trading system (APPROVED):** Option E, permanent exchange market with special offers and research. Provide a settlement trading post/exchange facility through which eligible industrial and expedition materials can be exchanged at standard rates on demand once available. Permanent research improves exchange efficiency and may unlock additional eligible materials. Occasional merchant offers provide optional favorable exchanges; never require a time-limited offer for normal progression. Ordinary material trading operates entirely within the game without real money, online connectivity or player-to-player markets. Prevent profitable circular exchanges, rounding exploits and duplication; research and special offers must respect these safeguards. Preserve acquisition restrictions on special currencies, progression and collectibles (E-02). Exact unlock requirements, standard rates, research caps, offer frequency/limits and exchange interface remain open. Example rates and bonuses are illustrative only.

**E-04 — Gem acquisition (APPROVED):** Option E, multiple sources with repeatable industrial objectives. Expedition victories remain the primary gem source; achievements, progression milestones, rare discoveries and repeatable industrial objectives/contracts can additionally award gems. No ordinary passive gem extraction or purchasable gems. Avoid daily login requirements and real-world time restrictions on ordinary gem acquisition. Industrial objectives should reward meaningful production accomplishments rather than automatic unlimited gem generation; preserve combat's relevance and the resource-only endless continuation restriction (B-03). Exact rewards, objective requirements, repeatability rules and balance between industrial and combat acquisition remain open. Example rewards and objectives are illustrative only.

**E-05 — Gem spending (APPROVED):** Option E, strategic permanent purchases and special opportunities. Gems are used for territory expansion, selected permanent upgrades, special unlocks, collectible opportunities and occasional rare merchant offers. Candidate purchases include supplementary commander unlock costs, rare blueprints and special settlement customization; exact catalog and prices remain open. Gems must not become a universal substitute for ordinary resources or replace mining, manufacturing and combat progression. Do not use gems to revive after defeat, purchase temporary battle coins or skip artificial waiting timers. Preserve the earned-only currency rules in E-04 and distinct unlock requirements for collectibles and commanders. Example prices are illustrative only.

Other economy decisions pending.
### F. Extraction and construction
Pending.
### G. Manufacturing
Pending.
### H. Defensive base
Pending.
### I. Towers
Pending.
### J. Commanders
Pending.
### K. Synergies and discoveries
Pending.
### L. Enemies and bosses
Pending.
### M. Battle modes
Pending.
### N. Research and long-term progression
Pending.
### O. Player experience
Pending.
### P. Collectibles and optional online
Pending; Steam Market and PvP remain conditional possibilities.
### Q. Technical design
Pending.
### R. Commercial strategy
Pending.
### S. Prototype and development roadmap
Pending.

## 5. Decision log

| Decision | Date | Status | Choice |
|---|---|---|---|
| BASE-001 | 2026-11-29 | APPROVED | Temporary name The Tower; repository pixel375/thetower. |
| BASE-002 | 2026-11-29 | APPROVED | Use owner's variation 2 as the foundation; evaluate proposed additions in planning. |
| BASE-003 | 2026-11-29 | APPROVED | Separate concept reference from decision-led development blueprint; one question at a time; record responses. |
| BASE-004 | 2026-11-29 | DEFERRED | Marketable collectibles and online PvP are optional possibilities, not promised features. |
| BASE-005 | 2026-11-29 | APPROVED | Owner instructed us to begin the design interview. |
| A-01 | 2026-11-29 | APPROVED | Hybrid B+D: equal importance for combat and settlement, with freedom for players to focus more on either side. |
| A-02 | 2026-11-29 | APPROVED | D: easy to learn, difficult to master; progressively introduced depth and optional advanced optimization. |
| A-03 | 2026-11-29 | APPROVED | E: evolving technological civilization, from primitive tools to futuristic experimental technology. |
| A-04 | 2026-11-29 | APPROVED | D+E: stylized but mature; relaxing settlement and exciting, spectacular battlefield. |
| A-05 | 2026-11-29 | APPROVED | F with C+D emphasis: combined identity, primarily permanent empire expansion and rare discoveries/collecting. |
| A-06 | 2026-11-29 | APPROVED | A+B: gameplay-first, minimal optional background lore, no mandatory storytelling. |
| B-01 | 2026-11-29 | APPROVED | A: persistent mining settlement as main world; player-initiated separate TD resource expeditions; passive settlement production continues. |
| B-02 | 2026-11-29 | APPROVED | D: defined victory objective followed by a choice to return or continue; reward scope refined by B-03. |
| B-03 | 2026-11-29 | APPROVED | Custom: completed waves bank resources and XP; unfinished waves forfeit earnings on loss/withdrawal; victory grants gems, bonus XP/resources and rare-item rewards; endless continuation is reduced-rate resources only with faster difficulty growth. |
| B-04 | 2026-11-29 | APPROVED | Custom, partly D: regional/tiered expedition concept with player level as the primary unlock mechanism, increasing the value of XP. |
| B-05 | 2026-11-29 | APPROVED | D+E: progressively longer expeditions with short, medium and long choices as progression permits. |
| B-06 | 2026-11-29 | APPROVED | E: automatic wave checkpoints and safe exit, crash recovery, one active expedition, no manual rerolls or duplicate rewards. |
| C-01 | 2026-11-29 | APPROVED | B: angled top-down (2.5D) battlefield with readable depth and placement. |
| C-02 | 2026-11-29 | APPROVED | D: progressively larger battlefields, zoom/pan, overview control and minimap on larger maps. |
| C-03 | 2026-11-29 | APPROVED | D: free tower placement with strategic terrain, tower footprints and optional snapping. |
| C-04 | 2026-11-29 | APPROVED | Custom A+B: single predetermined path in early tiers, multiple predetermined paths in higher tiers. |
| C-05 | 2026-11-29 | APPROVED | A initially: predetermined enemy waves and spawn sequences; explore D (controlled randomness and special waves) in the future. |
| C-05-FUTURE | 2026-11-29 | DEFERRED | Evaluate budget-constrained procedural wave generation with designed special waves after the fixed-wave baseline is established. |
| C-06 | 2026-11-29 | APPROVED | Modified D: manual by default, simple persistent Auto toggle, Start Wave button when disabled, no adjustable start delay. |
| C-07 | 2026-11-29 | APPROVED | B: 1×, 2× and 4× battle speeds available immediately, with pause/resume and no level-based speed unlocks. |
| C-08 | 2026-11-29 | APPROVED | D: instant tower placement, upgrades and selling between waves, during combat and while paused. |
| C-09 | 2026-11-29 | APPROVED | D: partial selling refunds initially; research improves refunds and unlocks/reduces the cost of between-wave relocation. |
| C-10 | 2026-11-29 | APPROVED | D: expedition-specific starting coins with permanent research and applicable commander/technology bonuses. |
| C-11 | 2026-11-29 | APPROVED | B: basic next-wave preview showing enemy types and quantities; no research-gated intelligence. |
| C-12 | 2026-11-29 | APPROVED | E: enemy-specific breach damage scaled by remaining health; enemy removed after damage. |
| D-01 | 2026-11-29 | APPROVED | B: angled top-down (2.5D) settlement consistent with battlefield, with lively industrial and environmental animations. |
| D-02 | 2026-11-29 | APPROVED | E+A: handcrafted starting area with guaranteed essential resources, procedural outward expansion in square plots, designed landmarks and rare discoveries. |
| D-03 | 2026-11-29 | APPROVED | E: ordinary plots require gems and player levels; special territories may additionally require expedition victories. |
| D-04 | 2026-11-29 | APPROVED | C: visible general terrain and ordinary deposits before purchase; richness and rare discoveries revealed on unlock. |
| D-05 | 2026-11-29 | APPROVED | D: non-depleting natural deposits with stable, varying production richness. |
| D-06 | 2026-11-30 | APPROVED | D: grid-based settlement construction with resource proximity requirements for extraction facilities. |
| D-07 | 2026-11-30 | APPROVED | D: fixed upgradeable headquarters with optional regional command centers and localized industrial benefits. |
| D-08 | 2026-11-30 | APPROVED | E: free settlement relocation preserving upgrades, multi-building layout editor, partial demolition refunds. |
| D-09 | 2026-11-30 | APPROVED | E: optional evolving transport infrastructure provides efficiency bonuses; shared inventory requires no physical logistics. |
| D-10 | 2026-11-30 | APPROVED | E: researchable terrain modification with protected resource deposits, unique discoveries and major features. |
| D-11 | 2026-11-30 | APPROVED | E: safe permanent settlement without destructive threats or mandatory maintenance; optional beneficial events. |
| D-12 | 2026-11-30 | APPROVED | E: specialized resource biomes with increasingly unusual environments unlocked through progression. |
| E-01 | 2026-11-30 | APPROVED | D: gradually expanding resource economy across technological ages, retaining usefulness of older resources. |
| E-02 | 2026-11-30 | APPROVED | E: distinct primary sources, occasional secondary sources and trading of eligible materials. |
| E-03 | 2026-11-30 | APPROVED | E: permanent offline material exchange with researchable efficiency and optional special merchant offers. |
| E-04 | 2026-11-30 | APPROVED | E: gems primarily from expedition victories, also milestones, discoveries and repeatable industrial objectives; no passive gem extraction or purchases. |
| E-05 | 2026-11-30 | APPROVED | E: gems for territory, selected permanent upgrades, special unlocks, collectibles and rare offers; no universal resource substitution. |

For future entries use ID, date, status, selected option, rationale (if provided), implications, dependencies, remaining unknowns and supersession references. Keep the corresponding system specification updated.

## 6. Pre-development review gate

Before implementation: verify the approved core loop, economy consistency, resource sources/sinks, loss/reward rules, onboarding, scope, art/engine choices, save strategy, balance/testing criteria, launch requirements and explicitly deferred features. Identify unresolved choices and ask the owner before treating them as final. No code, assets or online services created in this documentation pass.

**Next action:** E-06 — decide how temporary expedition coins are earned during combat.
