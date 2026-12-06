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
