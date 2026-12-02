<?php
declare(strict_types=1);
// Development CLI fixture only. Never deploy as an endpoint or reward verifier.
if (PHP_SAPI !== 'cli' || PHP_INT_SIZE !== 8) { exit(1); }

// Unsigned 64-bit arithmetic as four little-endian 16-bit limbs. No floats.
function limbs(string $hex): array {
    if (!preg_match('/^[0-9a-f]{16}$/D', $hex)) { throw new InvalidArgumentException('hex'); }
    return array_reverse(array_map('hexdec', str_split($hex, 4)));
}
function hex64(array $a): string {
    return implode('', array_map(static fn(int $n): string => sprintf('%04x', $n), array_reverse($a)));
}
function add64(array $a, array $b): array {
    $out = []; $carry = 0;
    for ($i = 0; $i < 4; ++$i) { $v = $a[$i] + $b[$i] + $carry; $out[] = $v & 65535; $carry = $v >> 16; }
    return $out;
}
function mul64(array $a, array $b): array {
    $out = []; $carry = 0;
    for ($i = 0; $i < 4; ++$i) {
        $v = $carry;
        for ($j = 0; $j <= $i; ++$j) { $v += $a[$j] * $b[$i - $j]; }
        $out[] = $v & 65535; $carry = $v >> 16;
    }
    return $out;
}
function xor64(array $a, array $b): array { return array_map(static fn(int $x, int $y): int => $x ^ $y, $a, $b); }
function shr64(array $a, int $bits): array {
    $out = []; $whole = intdiv($bits, 16); $rest = $bits % 16;
    for ($i = 0; $i < 4; ++$i) {
        $j = $i + $whole;
        $out[] = ((($a[$j] ?? 0) >> $rest) | (($rest === 0 ? 0 : ($a[$j + 1] ?? 0)) << (16 - $rest))) & 65535;
    }
    return $out;
}
function draw64(array &$state): array {
    $state = add64($state, limbs('9e3779b97f4a7c15'));
    $z = mul64(xor64($state, shr64($state, 30)), limbs('bf58476d1ce4e5b9'));
    $z = mul64(xor64($z, shr64($z, 27)), limbs('94d049bb133111eb'));
    return xor64($z, shr64($z, 31));
}
function le64(array $a): string { return pack('v4', ...$a); }
function idBytes(string $id): string { return pack('V', strlen($id)) . $id; }
function check(bool $ok, string $label): void { if (!$ok) { throw new RuntimeException($label); } }

$state = limbs('0000000000000000');
foreach (['e220a8397b1dcdaf', '6e789e6aa1b965f4', '06c45d188009454f'] as $expected) {
    check(hex64(draw64($state)) === $expected, 'SplitMix64 golden mismatch');
}
$seed = substr(hash('sha256', "tower.local-rng.v1\0" . pack('P', 123) . 'test.combat', true), 0, 8);
check(bin2hex(strrev($seed)) === '1591e17af19d2263', 'named stream seed');
$encoded = idBytes('tower.test.v1') . pack('P', -7) . pack('P', 9) . pack('V', 2) . idBytes('a') . idBytes('b');
check(hash('sha256', $encoded) === 'dc9fa0fe27033c59b6c94d6c3de5ff125a3b3b0ce9ad338d9c06fe3ca4b4d0a3', 'canonical digest');
// Fixed-size deterministic primitive benchmark, not a combat or hosting benchmark.
$state = limbs('ffffffffffffffff');
$hash = hash_init('sha256');
$t0 = hrtime(true);
for ($i = 0; $i < 10000; ++$i) { hash_update($hash, le64(draw64($state))); }
$elapsed = (hrtime(true) - $t0) / 1000000;
$digest = hash_final($hash);
check($digest === '93bddfd47aad3685494c680b612627a069ec3cd2e1cc57f9f9eabbfb1975838a', '10000-draw parity digest');
printf("TOWER_PHP_PARITY_OK draws=10000 elapsed_ms=%.3f peak_bytes=%d digest=%s\n", $elapsed, memory_get_peak_usage(true), $digest);

 // Bounded synthetic command replay: fixed fixture-owned initial state; no wire/API input.
function replayFixture(string $version, string $anchor, int $ticks, array $commands): string {
    if ($version !== 'test.replay.v1' || $anchor !== 'test.anchor.v1' ||
        $ticks < 0 || $ticks > 128 || count($commands) > 256 || !array_is_list($commands)) {
        throw new InvalidArgumentException('invalid fixture envelope');
    }
    $state = limbs('000000000000007b');
    $stock = 10; $spent = 0; $next = 0;
    for ($tick = 0; $tick < $ticks; ++$tick) {
        while ($next < count($commands)) {
            $command = $commands[$next];
            if (!is_array($command) || !array_is_list($command) || count($command) !== 3 ||
                !is_int($command[0]) || !is_int($command[1]) || !is_int($command[2])) {
                throw new InvalidArgumentException('malformed fixture command');
            }
            [$at, $sequence, $amount] = $command;
            if ($at > $tick) { break; }
            if ($at !== $tick || $sequence !== $next || $amount < 1 ||
                $amount > 16 || $amount > $stock) {
                throw new InvalidArgumentException('illegal fixture command');
            }
            $stock -= $amount; $spent += $amount; ++$next;
        }
        $draw = draw64($state);
        $stock += $draw[0] & 15; // Exact power-of-two bound, equivalent to NextBelow(16).
    }
    if ($next !== count($commands)) { throw new InvalidArgumentException('command beyond boundary'); }
    return hash('sha256', idBytes($version) . idBytes($anchor) .
        pack('P4', $ticks, $next, $stock, $spent) . le64($state));
}
function rejectReplay(callable $action, string $label): void {
    try { $action(); } catch (InvalidArgumentException) { return; }
    throw new RuntimeException('accepted invalid replay: ' . $label);
}
$journal = [[0,0,3],[0,1,2],[2,2,5],[7,3,8]];
$golden = 'c33fc4716c427914c94bb5d4704cdc16e86077a853631e77ba4fed54e11f69df';
$replay = static fn(int $ticks, array $commands): string => replayFixture('test.replay.v1', 'test.anchor.v1', $ticks, $commands);
$t0 = hrtime(true);
$actual = $replay(8, $journal);
$replayMs = (hrtime(true) - $t0) / 1000000;
check(hash_equals($golden, $actual), 'bounded replay golden');
check(!hash_equals(str_repeat('0', 64), $actual), 'false claim');
check($replay(8, [[0,0,3]]) !== $golden, 'changed legal journal');
rejectReplay(fn() => replayFixture('test.replay.v2','test.anchor.v1',8,$journal), 'version');
rejectReplay(fn() => replayFixture('test.replay.v1','test.foreign',8,$journal), 'anchor');
foreach ([
    [-1, []], [129, []], [8, array_fill(0,257,[0,0,1])],
    [8, [[0,0,3],[0,0,2]]], [8, [[0,1,3]]], [8, [[2,0,3],[1,1,2]]],
    [8, [[8,0,1]]], [8, [[0,0,11]]], [8, [[0,0,0]]], [8, [[0,0,17]]],
    [8, [[-1,0,1]]], [8, [[0,0,'1']]], [8, [[0,0]]]
] as $index => [$ticks,$commands]) {
    rejectReplay(fn() => $replay($ticks,$commands), 'case ' . $index);
}
check($replay(8, $journal) === $golden, 'failed replay cannot mutate anchor');
printf("TOWER_PHP_REPLAY_OK ticks=8 commands=4 elapsed_ms=%.3f digest=%s\n", $replayMs, $actual);
