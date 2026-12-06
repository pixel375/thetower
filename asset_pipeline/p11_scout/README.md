# P11 Scout local technical-art pilot
See ../../docs/assets/P11_ART_PIPELINE.md. The high-resolution GLB is owner-provided, not stored in Git. On Steam Deck use the existing toolchain and separate asset checkout. Script checks the exact known file hash, archives it outside Git and creates independently decimated static 3K/6K/12K candidates. No rigging yet. On the runner the same exact basename in ~/Downloads is tried if archive absent. If missing, stage the downloaded source at that location or run manually:

```bash
source "$HOME/Applications/TowerToolchain/environment.sh"
cd "$HOME/thetower-assets"
git fetch origin assets/development
git merge --ff-only origin/assets/development
python3 asset_pipeline/p11_scout/publish.py --cache "$TOWER_BUILD_CACHE" --revision "$(git rev-parse HEAD)" --source "$HOME/Downloads/Meshy_AI_Crimson_Iron_Prowler_20261206_texture.glb"
```

If ff-only fails, stop, never reset local edits. Outputs: $TOWER_BUILD_CACHE/p11-scout-static/generations/<generation>/{0,3000,6000,12000}; each views directory contains matched renders. 0 is source preview, others GLB + packed .blend + report. No automatic integration. Local Codex can work on a separate staging copy of the most promising GLB/Blend; do not modify archived source or P10. No API credentials required. First inspect mesh topology and joint cuts; propose a reversible segmentation/rigging plan based on actual geometry, not guessed primitive legs. Never label a static candidate game-ready. Preserve material UV mapping and compare rendered appearance, validate actual Idle and Move clips, root orientation/footprint against native scout contract. Only edit P11 staging files until review. License record pending.

## P11.04a verified completion and local Codex handoff
Run 47594874026 succeeded, job 145909401739. Exact static generation 7949bb6deec423f486ce09c830c775b229f2a876584463505cf6a52626302166; original 254878 triangles, optimized 3000/6000/12000 triangles exactly; all three native Godot geometry/material imports passed; no reported errors. Source bounds about .504 x .720 x .539m in Blender Z-up; 3K minimum Z -.00251m, 6K .000276m, 12K -.000033m; rest pose only. Embedded PBR maps retained; actual appearance, UV artifacts, articulation and frame rates unverified. Owner confirms source in Downloads and local Codex running. Next P11.04b local task documented in asset_pipeline/p11_scout/CODEX_TASK.md; owner pastes task to local Codex, work isolated outside Git, no push or gameplay changes. No requirement to install any other tool or generate more assets yet. Provider rights remain unverified for release.

Read [CODEX_TASK.md](CODEX_TASK.md) for the local articulation brief.
