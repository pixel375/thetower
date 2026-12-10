# Settlement river test map

Run the scene `game/terrain_fit/river_map.tscn` from The Tower's Godot editor
(F6 with this scene open). Use The Tower's matching Godot 4.7.2 .NET editor
when opening the normal game project. The same scene can be launched explicitly:

```sh
godot --path game res://terrain_fit/river_map.tscn
```

From a fresh scene:

1. Press **C**. The cart cannot reach the other bank across open water.
2. With the gold cursor at **(13,3)**, press **B**, **Enter**, then **C**.
   A bridge spans the water and the cart follows the crossing to the opposite bank.
3. Press **H**, move three cells left to **(10,3)**, then press **Enter**.
   The turbine spins and its test output is shown. Moving one cell up would
   still fit along the north side; placing in the bank or over the bridge is rejected.
4. Press **R** to clear the scene. This never reads or writes settlement saves.
   Mouse placement also works: choose the construction mode, then click a cell.
   Arrow keys nudge the cursor and Enter tries placement. Building footprints
   use the selected cell; the bridge anchors on the straight reach at Z=3.

The test uses 1×1 X/Z cells with 16×16 plot lines. Repeatable straight and
rotated curve sections join at shared coordinates. The terrain surface is cut
along the banks; the current has its own mesh and cumulative flow UV. Both
bridge landings must be dry and its intervening cells fully wet. A turbine
reserves a 2×2 wetted area without occupying the complete cross-section.
The route explicitly disallows unbridged water; a bridge does not turn water
into valid land construction. The cart is a grid traversal test, not a rigid
body or the live road vehicle.

This is deliberately a dedicated scene in the game tree. Main startup,
production world generation, save format, budgets, research, and the live power
grid remain unchanged. The graybox channel width, bridge dimensions and 20-unit
test output are not final gameplay balance or art. The scene is settlement-only:
Expedition placement has separate rules and is not modified here.

To run automated checks:

```sh
godot --headless --path game --script terrain_fit/check.gd
```

The checks load this exact scene; they cover route joins/rotations, actual
water-mesh vertices and UV at plot boundaries, fit and rejection rules, a cart
crossing, and reset. The headless test does not replace visual/device review.
