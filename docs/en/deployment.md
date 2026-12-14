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

## Optional signed purchase outcome

Leave `FlowCallback__Enabled` off for local use. To connect one unit, configure only the trusted server. Set `FlowCallback__TenantId`, `FlowCallback__UnitId` (UUID), `FlowCallback__Endpoint` (HTTPS on port 443 without credentials, query or fragment), `FlowCallback__AllowedHost` (exact DNS name), and `FlowCallback__AllowedIPv4` (approved public address). Inject `FlowCallback__SigningKey` as 32 random bytes encoded in Base64 through a secret manager. Set `FlowCallback__Enabled` to true, restrict network egress to that address and restart. Keep `EventingOptions__Provider` at `InMemory` with the PostgreSQL outbox dispatcher running. On every dispatcher set `EventingOptions__OutboxBatchSize` to 1 and `EventingOptions__OutboxClaimLeaseSeconds` to at least 300. Keep `EventingOptions__EnableInbox` true. The connector rejects other settings on startup. Restart every instance together. One claim isolates each five-second request from delays in a large batch. This reduces throughput across the shared dispatcher. Measure backlog and adjust the dispatch interval before rollout. Lease expiry during a process pause or loss of the response can still result in another attempt, so receiver deduplication is essential. Keep `EventingOptions__OutboxMaxRetries` between 1 and 10 (default 5). A failed attempt uses exponential backoff. Review the shared setting before changing it. Drain pending events before changing the address or rotating the key. Queued messages cannot follow a changed destination.

The POST contains only `deliveryId`, `tenantId`, `unitId`, `requestId`, `revision`, `outcome` and `occurredOnUtc`. Accept Approved or Rejected for the expected tenant and unit. Verify `X-Flow-Signature` as uppercase hex HMAC-SHA256 using the decoded key over UTF-8 `flow-v1`, `X-Flow-Time` (Unix seconds), `X-Flow-Nonce` and the exact JSON body separated by LF, with no trailing newline. Compare in constant time. Reject timestamps beyond five minutes and cache each nonce across the freshness window. Validate that `Idempotency-Key` equals the signed delivery ID. Persist that ID atomically with the effect and acknowledge fresh retries of the same delivery without repeating the effect.

Within five seconds return 2xx with `X-Flow-Ack` equal to uppercase hex HMAC-SHA256 over `ack-v1`, LF and the current signature with the same key. Redirects and missing or stale receipts fail. Delivery is asynchronous and can repeat after interruption. It cannot approve a request. If attempts stop, correlate `flow-result-` plus the request UUID without hyphens in the outbox, check the receiver and escalate to operations. Keep credentials and payloads out of support reports.
