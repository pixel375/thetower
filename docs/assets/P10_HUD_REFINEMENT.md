# P10 compact expedition HUD

## P10.04a verified completion
Run 47491175586 passed both starter variants, four synthetic route cases, actual five-segment path 53.123 m² (1360 top + 48 side triangles), original native regression and all three layout/stress resolutions. No errors in logs. Rounding correction works; no native graphics/FPS approval.

## P10.04b — compact expedition HUD candidate
Layer only on validated isolated P8/P9 + P10 terrain pin. Fixed context title/status and always-accessible Help/Diagnostics footer, compact notice with original notice tooltip, 38px tower buttons with existing icons, smaller text hierarchy without removing wave/air warnings or reward totals, explicit localized Snap on/off toggle and contextual cancel button only during placement. Preserve current focus gate, control actions, reward strings and modal behavior; move focus before hiding cancel. No assertion about exact cause of prior blank-looking control. Retain existing right-side width, camera framing and all original gameplay. Verify native construction and utility bounds/containment/disjointness with inherited P9 audits at 1280x800, 1280x720 and 1680x1050 for both starter variants. No main edits; consolidated P10 asset integration remains P10.04c. No individual owner test until consolidated batch.
