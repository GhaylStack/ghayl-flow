# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`WorkflowsDbContext` · `ProductFlowRecords` · `FlowCorrectionsAndDeadlines` · `src/Host/GhaylFlow.Migrations.PostgreSQL/Workflows`

The first migration adds purchases, tenant keys and claim and approval fields. The second adds prior values to decisions and indexes the next scheduled notice by tenant. Apply both in order. Pre-existing pending purchases without a next notice need operator review before enabling scheduled alerts.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylFlow.DbMigrator -c Release -- apply
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Workflows.Request`

Request a purchase of OMR 12.750. Confirm a reviewer must explain a rejection and that the decision appears in history.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.

## Check a populated recovery

Use PostgreSQL 18 tools and Python 3 from the repository root. Configure separate libpq services with protected password files. Set `SOURCE_DB` and `EMPTY_TEST_DB` to service references such as `service=flow_source` and `service=flow_restore`. Confirm that the second service points to a fresh empty database on an isolated recovery host. Set `PRIVATE_DIR` to a new absolute directory outside the checkout. The source fixture must contain a purchase, path, request, decision and audit record.

Stop writes and scheduled jobs. Capture matching object versions before taking the dump. Run the following in a separate POSIX shell. Keep applications and jobs offline until comparison finishes. Each capture reads every ordinary user table and needs permission to read all rows. A missing privilege or timeout must stop the rehearsal.

```sh
set -eu
umask 077
: "${SOURCE_DB:?}" "${EMPTY_TEST_DB:?}" "${PRIVATE_DIR:?}"
test "$SOURCE_DB" != "$EMPTY_TEST_DB"
mkdir "$PRIVATE_DIR"
psql -X -w -qAt -d "$SOURCE_DB" -f scripts/flow-snapshot.sql -o "$PRIVATE_DIR/source.txt"
pg_dump -w -Fc -d "$SOURCE_DB" -f "$PRIVATE_DIR/flow.dump"
pg_restore -w --exit-on-error -d "$EMPTY_TEST_DB" "$PRIVATE_DIR/flow.dump"
psql -X -w -qAt -d "$EMPTY_TEST_DB" -f scripts/flow-snapshot.sql -o "$PRIVATE_DIR/restored.txt"
python3 scripts/check-flow-restore.py "$PRIVATE_DIR/source.txt" "$PRIVATE_DIR/restored.txt"
```

Exit 0 means the table inventories, column names, types, nullability, counts and sorted SHA-256 row digests matched. Exit 1 identifies changed tables. Exit 2 indicates invalid inputs or insufficient source data. Keep manifests private and protect their integrity. The comparison cannot prove that two captures came from independent hosts. It excludes sequences, permissions, indexes, views and object storage.

Repeat for each populated tenant database. Restore the matching object store separately, compare file digests, and start the matching binaries. Verify owner access and foreign tenant denial for a private attachment. Check `/health/ready` and `/health/live`. Stop traffic if readiness fails. Keep backups outside the checkout.
