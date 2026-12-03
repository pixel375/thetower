# Electricity foundation — M04.03
Status: isolated prototype arithmetic; no live content or final balance.
Source: approved G-04 to G-09 and N-09.

## Current contract
- Caller supplies eligible powered operations with positive integer demand, unique facility IDs, and available renewable and affordable fuel-backed capacity in identical units. No paused/blocked/unpowered operation in active demand.
- Renewable supply serves demand first; fuel request is min(remaining demand, affordable fuel capacity). No idle generation or surplus consumption. No electricity storage.
- Served + unserved = demand. Efficiency is floor(served × 1,000,000 / demand), or full efficiency for zero demand. Conservative rounding error is less than one millionth. Exact capacity ledger retained even if displayed/work efficiency is rounded.
- Every powered operation uses the same represented efficiency. ScaleWork uses integer arithmetic and a fixed denominator, carrying fractional work without precision drift when efficiency changes. Whole work is not a completed production batch or resource grant. Zero supply gives zero new work.
- Unpowered work remains unchanged. No direct state mutation or inventory debit.

## Next integration gates
1. Pure fuel dispatch planning: deterministic stable-ID ordering (provisional), partial-load accounting with explicit fuel units and persistent remainder or prepaid credits; never generate unpaid energy. Distinguish nameplate, affordable capacity, actual dispatched capacity and actual fuel debit. Zero demand or renewable-covered demand cannot spend fuel. Prevent shared fuel double-spend, account for industrial contention/reserves, preserve recoverability when fuel is absent. Exact fuel ratios and order are provisional, not final owner balance.
2. Combine affordable supply and active demand without circular dependencies; define one tick phase ordering, conservative headroom, blocked operation eligibility and recipe atomicity. No same-tick circular fuel manufacture. Retain unpowered recovery chain and shared resource constraints.
3. Persist bounded fractional work and any fuel credits atomically; validate migration, order changes, demolition and invalid state. Extend offline stall detection and report actual generation, demand, shortage, fuel usage and production.
4. Activate generator/consumer definitions and approved assets only after pure and integrated tests; no final unlock, demand or capacity numbers assumed. Keep renewable priority, no grid batteries or manual priorities, no weather variation.
5. Physical SteamOS playtest, controller/layout and final balance. No release claims.

Native regression results for this new code pending.

## Isolated fuel dispatch implementation
PowerFuelDispatch now projects renewable-first actual dispatch, stable ascending generator ID order, shared opening stock and caller-protected reserves. Each generator has an integer output-per-fuel-unit rate and capacity. On demand, debit only enough whole units to cover output beyond its remaining prepaid fuel equivalent; carry the unused part of the last debited unit (0 <= credit < rate). Conservation: prior credit + debited units × rate = generated output + next credit. This is partially used fuel, not grid electricity storage: credit cannot exceed generator capacity per tick, transfer to another generator, be refunded as electricity or be used without demand. Future live persistence must bind credit to instance/fuel/rate, define conversion/discard rules for rate changes, and never mint credit on migration or demolition. No idle or renewable-covered debit. Shared material budget is evaluated from opening inventory, and the plan exposes projected immutable inventory plus per-generator exact debit, output, nameplate and affordable-at-turn values. Delivery.FuelAvailable reflects actually dispatched fuel-backed supply, not the aggregate nameplate or hypothetical shared-stock capacity. Caller must commit only once with matching state; no live integration or save change. Next integrate demand eligibility and shared industrial fuel reservations without circular dependencies.
