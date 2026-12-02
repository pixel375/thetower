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
