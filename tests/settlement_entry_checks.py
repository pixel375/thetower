"""M02 preparation only: verify a constructive starting-economy witness.
Synthetic quantities and names are not approved gameplay balance or runtime logic.
"""
from dataclasses import dataclass, replace


@dataclass(frozen=True)
class Step:
    costs: tuple = ()
    outputs: tuple = ()
    facility: str = ""
    unlock: str = ""
    deposit: str = ""
    hq: int = 1


@dataclass(frozen=True)
class State:
    stock: dict
    facilities: frozenset
    deposits: frozenset
    hq: int = 1


CAPACITY = dict(wood=12, stone=12, copper=6, iron=6, plank=4)
START = State(dict(wood=4, stone=2, copper=0, iron=0, plank=0),
              frozenset(), frozenset(("wood", "stone", "copper", "iron")))
STEPS = {
    "build-lumber": Step((("wood", 2), ("stone", 1)), unlock="lumber", deposit="wood"),
    "build-quarry": Step((("wood", 2), ("stone", 1)), unlock="quarry", deposit="stone"),
    "harvest-wood": Step(outputs=(("wood", 4),), facility="lumber", deposit="wood"),
    "harvest-stone": Step(outputs=(("stone", 4),), facility="quarry", deposit="stone"),
    "build-copper": Step((("wood", 2), ("stone", 2)), unlock="copper-mine", deposit="copper"),
    "build-iron": Step((("wood", 2), ("stone", 2)), unlock="iron-mine", deposit="iron"),
    "harvest-copper": Step(outputs=(("copper", 2),), facility="copper-mine", deposit="copper"),
    "harvest-iron": Step(outputs=(("iron", 2),), facility="iron-mine", deposit="iron"),
    "build-workshop": Step((("wood", 2), ("stone", 2)), unlock="workshop"),
    "make-plank": Step((("wood", 2),), (("plank", 1),), facility="workshop"),
    "gated": Step(outputs=(("plank", 1),), hq=2),
}
WITNESS = ("build-lumber", "build-quarry", "harvest-wood", "harvest-stone",
           "build-copper", "build-iron", "harvest-copper", "harvest-iron",
           "harvest-wood", "harvest-stone", "build-workshop", "make-plank")
GOAL = {"copper": 2, "iron": 2, "plank": 1}


def apply(state, name):
    if name not in STEPS:
        raise ValueError("unknown action")
    step = STEPS[name]
    if state.hq < step.hq:
        raise ValueError("HQ gate")
    if step.deposit and step.deposit not in state.deposits:
        raise ValueError("missing deposit")
    if step.facility and step.facility not in state.facilities:
        raise ValueError("missing facility")
    if step.unlock and step.unlock in state.facilities:
        raise ValueError("duplicate fixture facility")
    stock = state.stock.copy()
    for resource, amount in step.costs:
        if stock[resource] < amount:
            raise ValueError("insufficient inputs")
        stock[resource] -= amount
    for resource, amount in step.outputs:
        if stock[resource] + amount > CAPACITY[resource]:
            raise ValueError("output blocked")
        stock[resource] += amount
    facilities = state.facilities | {step.unlock} if step.unlock else state.facilities
    return replace(state, stock=stock, facilities=facilities)


def replay(state, actions, goal):
    for name in actions:
        state = apply(state, name)
    if any(state.stock[resource] < amount for resource, amount in goal.items()):
        raise ValueError("goal not reached")
    return state


def run():
    checks = 0
    def check(ok, label):
        nonlocal checks
        if not ok:
            raise AssertionError(label)
        checks += 1
    def reject(state, actions, reason, goal=None):
        before = (state.stock.copy(), state.facilities, state.deposits, state.hq)
        try:
            replay(state, actions, goal or {})
        except ValueError as error:
            check(str(error) == reason, reason)
        else:
            raise AssertionError("accepted invalid witness: " + reason)
        check((state.stock, state.facilities, state.deposits, state.hq) == before,
              "input state unchanged after rejection")

    final = replay(START, WITNESS, GOAL)
    check(final.stock == dict(wood=0, stone=2, copper=2, iron=2, plank=1), "final stock")
    check(len(final.facilities) == 5, "all required facilities")
    check(final == replay(START, WITNESS, GOAL), "repeatable witness")
    check(START.stock == dict(wood=4, stone=2, copper=0, iron=0, plank=0), "starting state intact")
    reject(replace(START, stock={**START.stock, "wood": 3}), WITNESS, "insufficient inputs")
    reject(replace(START, deposits=START.deposits - {"iron"}), WITNESS, "missing deposit")
    reject(START, ("harvest-wood",), "missing facility")
    reject(START, ("build-lumber", "build-lumber"), "duplicate fixture facility")
    reject(START, ("gated",), "HQ gate")
    reject(START, ("unknown",), "unknown action")
    reject(final, (), "goal not reached", {"plank": 2})
    full = replace(final, stock={**final.stock, "wood": 4, "plank": CAPACITY["plank"]})
    reject(full, ("make-plank",), "output blocked")
    check(full.stock["wood"] == 4, "blocked output retains input")
    over = replace(final, stock={**final.stock, "wood": CAPACITY["wood"] + 1})
    reject(over, ("harvest-wood",), "output blocked")
    check(apply(over, "make-plank").stock["wood"] == CAPACITY["wood"] - 1,
          "overcapacity stock can still be consumed")
    print(f"TOWER_SETTLEMENT_ENTRY_OK checks={checks} steps={len(WITNESS)}")


if __name__ == "__main__":
    run()
