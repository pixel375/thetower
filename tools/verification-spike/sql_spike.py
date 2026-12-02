"""Disposable SQLite transaction experiment; no game, network or production DB."""
import concurrent.futures
import hashlib
import os
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile

SCHEMA = """
CREATE TABLE account (actor TEXT PRIMARY KEY, revision INTEGER NOT NULL CHECK(revision > 0), balance INTEGER NOT NULL CHECK(balance >= 0));
CREATE TABLE session (id TEXT PRIMARY KEY, actor TEXT NOT NULL REFERENCES account(actor), opportunity TEXT NOT NULL, revision INTEGER NOT NULL);
CREATE TABLE receipt (actor TEXT NOT NULL REFERENCES account(actor), request TEXT NOT NULL, opportunity TEXT NOT NULL, fingerprint TEXT NOT NULL, revision INTEGER NOT NULL, units INTEGER NOT NULL CHECK(units = 1), PRIMARY KEY(actor, request), UNIQUE(actor, opportunity));
INSERT INTO account VALUES ('test.actor',1,0);
INSERT INTO session VALUES ('a','test.actor','one',1),('alias','test.actor','one',1),('stale','test.actor','other',1),('b','test.actor','two',2);
"""


def connect(path):
    db = sqlite3.connect(path, timeout=10, isolation_level=None)
    db.execute('PRAGMA foreign_keys=ON')
    db.execute('PRAGMA synchronous=FULL')
    return db


def claim(path, request, session, fingerprint, crash='none'):
    # Only synthetic preverified inputs. Fingerprint binds the fixture request body.
    actor = 'test.actor'
    db = connect(path)
    try:
        db.execute('BEGIN IMMEDIATE')
        prior = db.execute('SELECT opportunity,fingerprint,revision,units FROM receipt WHERE actor=? AND request=?', (actor, request)).fetchone()
        if prior:
            if prior[1] != fingerprint:
                raise ValueError('conflicting retry')
            db.commit()
            return prior
        row = db.execute('SELECT opportunity,revision FROM session WHERE actor=? AND id=?', (actor, session)).fetchone()
        if row is None:
            raise ValueError('unknown session')
        opportunity, revision = row
        if db.execute('UPDATE account SET revision=revision+1,balance=balance+1 WHERE actor=? AND revision=?', (actor, revision)).rowcount != 1:
            raise ValueError('stale revision')
        db.execute('INSERT INTO receipt VALUES (?,?,?,?,?,1)', (actor, request, opportunity, fingerprint, revision+1))
        if crash == 'before':
            os._exit(71)
        db.commit()
        if crash == 'after':
            os._exit(72)
        return (opportunity, fingerprint, revision+1, 1)
    except BaseException:
        db.rollback()
        raise
    finally:
        db.close()


def body(session, payload='valid'):
    return hashlib.sha256((session + '\0' + payload).encode('ascii')).hexdigest()


def worker(path, request, session, payload, crash):
    try:
        result = claim(path, request, session, body(session, payload), crash)
        print('OK', *result)
    except (ValueError, sqlite3.IntegrityError):
        print('REJECT')
        return 3
    return 0


def run():
    checks = 0
    def check(condition, label):
        nonlocal checks
        if not condition:
            raise AssertionError(label)
        checks += 1
    with tempfile.TemporaryDirectory(prefix='tower-sql-') as tmp:
        path = str(Path(tmp) / 'fixture.sqlite')
        db = connect(path)
        db.executescript(SCHEMA)
        db.close()
        def inspect():
            db = connect(path)
            try:
                return (*db.execute('SELECT revision,balance FROM account').fetchone(), db.execute('SELECT COUNT(*) FROM receipt').fetchone()[0])
            finally:
                db.close()
        def child(request, session, payload='valid', crash='none'):
            return subprocess.run([sys.executable, str(Path(__file__).resolve()), '--worker', path, request, session, payload, crash], capture_output=True, text=True, timeout=20)
        check(inspect() == (1,0,0), 'initial')
        check(child('lost','a',crash='before').returncode == 71, 'precommit termination')
        check(inspect() == (1,0,0), 'rollback after process death')
        check(child('first','a',crash='after').returncode == 72, 'postcommit termination')
        check(inspect() == (2,1,1), 'committed despite lost response')
        retry = child('first','a')
        check(retry.returncode == 0 and retry.stdout.startswith('OK one '), 'receipt survives reopen')
        check(child('first','a','changed').returncode == 3, 'changed body rejected')
        check(child('other','alias').returncode == 3, 'alias duplicate rejected')
        check(child('other','stale').returncode == 3, 'stale anchor rejected')
        check(child('other','unknown').returncode == 3, 'unknown session rejected')
        check(inspect() == (2,1,1), 'rejections do not mutate')
        # Independent OS processes, not threads sharing one DB connection.
        with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
            results = list(pool.map(lambda i: child('race-'+str(i),'b'), range(16)))
        check(sum(r.returncode == 0 for r in results) == 1, 'one competing winner')
        check(sum(r.returncode == 3 for r in results) == 15, 'all other claims rejected')
        check(inspect() == (3,2,2), 'single durable grant')
        winner = next(i for i,r in enumerate(results) if r.returncode == 0)
        with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
            retries = list(pool.map(lambda _: child('race-'+str(winner),'b'), range(16)))
        check(all(r.returncode == 0 and r.stdout == results[winner].stdout for r in retries), 'parallel identical receipts')
        check(inspect() == (3,2,2), 'identical retries never grant again')
        db = connect(path)
        try:
            try:
                db.execute("INSERT INTO receipt VALUES ('test.actor','manual','one','x',4,1)")
            except sqlite3.IntegrityError:
                checks += 1
            else:
                raise AssertionError('database unique constraint missing')
            check(db.execute('PRAGMA integrity_check').fetchone() == ('ok',), 'integrity check')
        finally:
            db.close()
    print(f'TOWER_SQL_SPIKE_OK checks={checks} sqlite={sqlite3.sqlite_version}')


if __name__ == '__main__':
    if len(sys.argv) == 7 and sys.argv[1] == '--worker':
        sys.exit(worker(*sys.argv[2:]))
    if len(sys.argv) != 1:
        sys.exit('fixture only')
    run()
