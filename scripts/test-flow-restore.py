#!/usr/bin/env python3
"""Small isolated PostgreSQL rehearsal. Requires the cached postgres:18.7-alpine image."""
import os
from pathlib import Path
import secrets
import subprocess
import sys
import tempfile
import time

SCRIPTS = Path(__file__).resolve().parent


def docker(*args, data=None, env=None):
    return subprocess.run(["docker", *args], check=True, input=data, env=env,
                          stdout=subprocess.PIPE, timeout=60).stdout


def rehearse(container, directory):
    def pg(*args, data=None):
        return docker("exec", "-i", container, *args, data=data)

    def sql(database, script):
        return pg("psql", "-X", "-w", "-qAt", "-v", "ON_ERROR_STOP=1", "-U", "postgres",
                  "-d", database, "-f", "-", data=script.encode())

    for _ in range(60):
        # The permanent server listens on loopback only after initialization finishes.
        try:
            pg("pg_isready", "-h", "127.0.0.1", "-U", "postgres")
            break
        except subprocess.CalledProcessError:
            time.sleep(0.5)
    else:
        raise RuntimeError("PostgreSQL did not start")
    capture = (SCRIPTS / "flow-snapshot.sql").read_text(encoding="utf-8")
    pg("createdb", "-U", "postgres", "source")
    pg("createdb", "-U", "postgres", "restored")
    sql("source", """
        CREATE SCHEMA workflows;
        CREATE SCHEMA audit;
        CREATE TABLE audit."AuditRecords" (tenant text, payload jsonb);
        CREATE TABLE workflows."Definitions" (version integer);
        CREATE TABLE workflows."Requests" (tenant text, subject text, submitted timestamptz);
        CREATE TABLE workflows."Decisions" (actor text, decision text);
        CREATE TABLE workflows."Purchases" (amount numeric(15,3));
        CREATE TABLE workflows."Delegations" (expires timestamptz);
        CREATE TABLE workflows."Attachments" (id integer);
    """)
    empty = sql("source", capture)
    sql("source", """
        INSERT INTO audit."AuditRecords" VALUES ('a', '{"action":"Approve"}');
        INSERT INTO workflows."Requests" VALUES
            ('a','Synthetic review','2026-12-14T12:00+04:00'), ('b','شراء',NULL);
        INSERT INTO workflows."Purchases" VALUES (12.750), (12.750);
        INSERT INTO workflows."Decisions" VALUES ('reviewer','Approve');
        INSERT INTO workflows."Definitions" VALUES (1);
    """)
    baseline = sql("source", capture)
    source, target = directory / "source.txt", directory / "restored.txt"
    source.write_bytes(baseline)
    if b"Synthetic review" in baseline or "شراء".encode() in baseline:
        raise RuntimeError("A raw row was included in the manifest")
    dump = pg("pg_dump", "-Fc", "-U", "postgres", "-d", "source")
    pg("pg_restore", "--exit-on-error", "-U", "postgres", "-d", "restored", data=dump)

    def check(label, expected, contents=None, same_file=False):
        target.write_bytes(sql("restored", capture) if contents is None else contents)
        result = subprocess.run([sys.executable, SCRIPTS / "check-flow-restore.py",
                                 source, source if same_file else target], capture_output=True, timeout=15)
        if result.returncode != expected:
            raise RuntimeError(f"{label}: expected {expected}, got {result.returncode}")
        print("PASS", label)

    source.write_bytes(empty)
    check("unpopulated rehearsal refused", 2, empty)
    source.write_bytes(baseline)
    check("populated restore", 0)
    sql("restored", """
        CREATE TEMP TABLE copy AS SELECT * FROM workflows."Requests";
        TRUNCATE workflows."Requests";
        INSERT INTO workflows."Requests" SELECT * FROM copy ORDER BY tenant DESC;
    """)
    check("physical row order ignored", 0)
    check("incomplete output refused", 2, baseline.split(b"flow-snapshot-complete")[0])
    check("duplicate input path refused", 2, same_file=True)
    sql("restored", """UPDATE audit."AuditRecords" SET tenant = 'b';""")
    check("cross-tenant audit change detected at equal count", 1)
    sql("restored", """UPDATE audit."AuditRecords" SET tenant = 'a';
                       ALTER TABLE workflows."Attachments" ALTER COLUMN id SET NOT NULL;""")
    check("empty-table schema drift detected", 1)
    sql("restored", """ALTER TABLE workflows."Attachments" ALTER COLUMN id DROP NOT NULL;
                       DELETE FROM workflows."Purchases" WHERE ctid IN
                           (SELECT ctid FROM workflows."Purchases" LIMIT 1);""")
    check("lost duplicate detected", 1)
    sql("restored", 'DROP TABLE workflows."Decisions";')
    check("missing history table refused", 2)
    if sql("source", capture) != baseline:
        raise RuntimeError("Source changed during rehearsal")
    print("PASS source unchanged")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as temp:
        cid = docker("run", "--detach", "--rm", "--pull=never", "--network=none",
                     "--cpus=1", "--memory=384m", "-e", "POSTGRES_PASSWORD",
                     "postgres:18.7-alpine", env={**os.environ, "POSTGRES_PASSWORD": secrets.token_hex(32)}).decode().strip()
        try:
            rehearse(cid, Path(temp))
        finally:
            docker("stop", "-t", "5", cid)
