<?php
declare(strict_types=1);
// CLI-only disposable CI fixture; never deploy against a real database.
if (PHP_SAPI !== 'cli' || getenv('TOWER_DISPOSABLE_DB') !== '1') exit(1);
function db(): PDO {
    $port = getenv('TOWER_SQL_PORT'); $password = getenv('TOWER_SQL_PASSWORD');
    if (!is_string($port) || !ctype_digit($port) || (int)$port < 1024 ||
        (int)$port > 65535 || !is_string($password) || strlen($password) < 16)
        throw new RuntimeException('Missing disposable database configuration.');
    return new PDO("mysql:host=127.0.0.1;port=$port;dbname=tower_spike;charset=utf8mb4",
        'tower_fixture', $password, [PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION,
        PDO::ATTR_EMULATE_PREPARES => false, PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_NUM]);
}
function query(PDO $db, string $sql, array $args = []): PDOStatement {
    $s = $db->prepare($sql); $s->execute($args); return $s;
}
function claim(string $request, string $session, string $payload, string $disconnect): array {
    $db = db(); $actor = 'fixture';
    $fingerprint = hash('sha256', $session . "\0" . $payload);
    $db->beginTransaction();
    try {
        // Consistent actor-row lock order. Synthetic preverified inputs only.
        $account = query($db,'SELECT revision FROM fixture_account WHERE actor=? FOR UPDATE',[$actor])->fetch();
        if (!$account) throw new RuntimeException('Missing account');
        $prior = query($db,'SELECT opportunity,fingerprint,revision,units FROM fixture_receipt WHERE actor=? AND request_id=?',[$actor,$request])->fetch();
        if ($prior) {
            if (!hash_equals($prior[1],$fingerprint)) throw new InvalidArgumentException('conflicting retry');
            $db->commit(); return [$prior[0],$prior[1],(int)$prior[2],(int)$prior[3]];
        }
        $row = query($db,'SELECT opportunity,revision FROM fixture_session WHERE actor=? AND session_id=?',[$actor,$session])->fetch();
        if (!$row || $payload !== 'valid' || (int)$account[0] !== (int)$row[1])
            throw new InvalidArgumentException('stale or ineligible fixture');
        [$opportunity,$revision] = $row; $next = (int)$revision + 1;
        if (query($db,'UPDATE fixture_account SET revision=revision+1,balance=balance+1 WHERE actor=? AND revision=?',[$actor,$revision])->rowCount() !== 1)
            throw new InvalidArgumentException('stale revision');
        query($db,'INSERT INTO fixture_receipt VALUES (?,?,?,?,?,1)',[$actor,$request,$opportunity,$fingerprint,$next]);
        if ($disconnect === 'before') exit(71);
        $db->commit();
        if ($disconnect === 'after') exit(72);
        return [$opportunity,$fingerprint,$next,1];
    } catch (Throwable $e) {
        if ($db->inTransaction()) $db->rollBack();
        throw $e;
    }
}
if ($argc === 6 && $argv[1] === '--worker') {
    try {
        echo json_encode(claim(...array_slice($argv,2)),JSON_THROW_ON_ERROR),PHP_EOL;
        exit(0);
    } catch (InvalidArgumentException $e) { exit(3); }
    catch (PDOException $e) { if ($e->getCode() === '23000') exit(3); throw $e; }
}
if ($argc !== 1) exit(1);
$db = db(); $version = $db->query('SELECT VERSION()')->fetchColumn();
if (!is_string($version) || stripos($version,'MariaDB') === false) throw new RuntimeException('Expected MariaDB');
// Fresh fixture schema only. No DROP or production tables.
$db->exec("CREATE TABLE fixture_account (actor VARBINARY(64) PRIMARY KEY, revision BIGINT NOT NULL CHECK(revision>0), balance BIGINT NOT NULL CHECK(balance>=0)) ENGINE=InnoDB");
$db->exec("CREATE TABLE fixture_session (session_id VARBINARY(64) PRIMARY KEY, actor VARBINARY(64) NOT NULL, opportunity VARBINARY(64) NOT NULL, revision BIGINT NOT NULL, FOREIGN KEY(actor) REFERENCES fixture_account(actor)) ENGINE=InnoDB");
$db->exec("CREATE TABLE fixture_receipt (actor VARBINARY(64) NOT NULL, request_id VARBINARY(64) NOT NULL, opportunity VARBINARY(64) NOT NULL, fingerprint CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL, revision BIGINT NOT NULL, units BIGINT NOT NULL CHECK(units=1), PRIMARY KEY(actor,request_id), UNIQUE(actor,opportunity), FOREIGN KEY(actor) REFERENCES fixture_account(actor)) ENGINE=InnoDB");
$db->exec("INSERT INTO fixture_account VALUES ('fixture',1,0)");
$db->exec("INSERT INTO fixture_session VALUES ('a','fixture','one',1),('alias','fixture','one',1),('stale','fixture','other',1),('b','fixture','two',2)");
$checks = 0;
function checkFixture(bool $condition,string $label): void {
    global $checks; if (!$condition) throw new RuntimeException($label); ++$checks;
}
function inspect(): array {
    return array_map('intval',db()->query('SELECT revision,balance,(SELECT COUNT(*) FROM fixture_receipt) FROM fixture_account')->fetch());
}
function startWorker(string $request,string $session,string $payload='valid',string $disconnect='none'): array {
    $proc = proc_open([PHP_BINARY,__FILE__,'--worker',$request,$session,$payload,$disconnect],[0=>['pipe','r'],1=>['pipe','w'],2=>['pipe','w']],$pipes);
    if (!is_resource($proc)) throw new RuntimeException('worker launch');
    fclose($pipes[0]); return [$proc,$pipes];
}
function finishWorker(array $worker): array {
    [$proc,$pipes]=$worker;
    $out=stream_get_contents($pipes[1]); $err=stream_get_contents($pipes[2]);
    fclose($pipes[1]); fclose($pipes[2]); $status=proc_close($proc);
    if ($err!=='') throw new RuntimeException('worker error: '.$err);
    return [$status,$out];
}
function child(string $request,string $session,string $payload='valid',string $disconnect='none'): array {
    return finishWorker(startWorker($request,$session,$payload,$disconnect));
}
checkFixture(inspect()===[1,0,0],'initial');
checkFixture(child('lost','a','valid','before')[0]===71,'disconnect before commit');
checkFixture(inspect()===[1,0,0],'rollback');
checkFixture(child('first','a','valid','after')[0]===72,'disconnect after commit');
checkFixture(inspect()===[2,1,1],'durable committed receipt');
$retry=child('first','a');
checkFixture($retry[0]===0 && str_contains($retry[1],'"one"'),'receipt recovery');
checkFixture(child('first','a','changed')[0]===3,'changed retry');
checkFixture(child('other','alias')[0]===3,'duplicate opportunity');
checkFixture(child('other','stale')[0]===3,'stale anchor');
checkFixture(child('other','unknown')[0]===3,'unknown session');
checkFixture(inspect()===[2,1,1],'rejections atomic');
$workers=[];
for($i=0;$i<8;++$i) $workers[]=startWorker("race-$i",'b');
$results=array_map('finishWorker',$workers);
$winners=array_keys(array_filter($results,static fn(array $r):bool=>$r[0]===0));
checkFixture(count($winners)===1,'one competing winner');
checkFixture(count(array_filter($results,static fn(array $r):bool=>$r[0]===3))===7,'other claims rejected');
checkFixture(inspect()===[3,2,2],'single mutation');
$workers=[];
for($i=0;$i<8;++$i) $workers[]=startWorker('race-'.$winners[0],'b');
$retries=array_map('finishWorker',$workers);
checkFixture(count(array_filter($retries,static fn(array $r):bool=>$r===$results[$winners[0]]))===8,'parallel identical receipt');
checkFixture(inspect()===[3,2,2],'retries no mutation');
try {
    query($db,'INSERT INTO fixture_receipt VALUES (?,?,?,?,?,1)',['fixture','manual','one',str_repeat('a',64),4]);
    throw new RuntimeException('missing unique constraint');
} catch(PDOException $e) { checkFixture($e->getCode()==='23000','unique constraint'); }
checkFixture(inspect()===[3,2,2],'final state');
printf("TOWER_MARIADB_SPIKE_OK checks=%d version=%s\n",$checks,$version);
