# Codex rigging and animation reference policy

Owner direction: Codex/Blender produces assets and performs technical rigging; Rig Studio is a lightweight correction tool, not a Blender replacement. Keep Rig/Animate UI and direct manipulation. Automated tests first; ask owner only for meaningful visual decisions or genuine blockers.

## Reuse before downloading
- The exact pinned Mesh2Motion app is already staged locally by Rig Studio. Its included rig and animation assets are useful reference for organic quadrupeds, humanoids and multi-legged creatures. Inspect existing pinned assets and individual attribution before retrieving more. Code MIT, upstream original art CC0, individual third-party assets may differ.
- Existing local Scout R2 editable .blend, neutral rig and rebaker (owner/Codex produced) are preferred mechanical quadruped references. Inventory exact local files under ~/Applications/Tower-P11/scout-rig/revision2 before assuming names. Do not execute embedded scripts blindly; Blender --disable-autoexec. Copy into new work folder; preserve source.
- Blender 4.5.1 Python API can construct bones, weights, constraints, actions and glTF exports directly. Codex does not need a generic imported animation for mechanical turrets, wheels, pistons, conveyors, hover/flying machines and most robot joints. Build own parameterized mechanical templates, reusable Idle/Move/Attack/Work recipes, preserve actual mesh pivots and physical segmentation.

## Verified public reference candidates (not downloaded yet)
| Source | Intended use | License/constraints |
| --- | --- | --- |
| https://github.com/Mesh2Motion/mesh2motion-assets | Blender source rigs and motions, animal/humanoid reference | Repository CC0; verify individual files/attribution |
| https://extensions.blender.org/add-ons/rigify/versions/ | Blender-compatible Rigify version, organic/IK reference | Check exact Blender 4.5.1 compatible release and license; no install unless required |
| https://docs.blender.org/manual/en/4.5/addons/rigging/rigify/basics.html | Metarig concepts, basic quadruped, wolf/cat/horse | Documentation, not a preanimated robot rig |
| https://quaternius.com/packs/universalanimationlibrary.html | Humanoid locomotion/combat, .blend/GLB/FBX | CC0 pack, 120+ clips advertised; humanoids only |
| https://github.com/RamonLinares/atlas-09 | Mechanical mecha Blender source and motion examples, promising research pilot | Repository describes art CC0, code MIT; verify specific files/license and provenance, not approved game asset |
| https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html | Optional later humanoid clip source | Adobe ID, commercial project use allowed per FAQ; biped humanoids only, no raw library redistribution; do not automate login |

No bulk download, paid API, new accounts or add-on install required now. Existing Scout template and Blender tools are enough for next mechanical assets. For a later reference intake, pin exact source revision/release, allowlisted paths, license text, hashes and size; download selected reference assets only into local private cache, no repository binary blobs, no automatic script execution or game publication. Distinguish generic references from final approved assets. Do not replace visual art direction with third-party models. Retarget per real rest axes, actual bone lengths, contacts and runtime motion, not names alone. Codex should use exact rig/animation contracts from P11 profiles and preserve UV/PBR, weights, animations and original source; return editable .blend, candidate GLB and validation receipt. Local Codex session not controlled by this remote chat.

## RS-05a structural contract
See [Codex mechanical rig contracts](CODEX_RIG_CONTRACTS.md) and the machine-readable rig_contracts.json in Rig Studio workspace. Use the structural CLI before model delivery; draft families are not approved rigs. Prefer original Scout and pinned local references; no external intake in this pass.
