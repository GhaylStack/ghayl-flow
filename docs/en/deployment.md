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

Use PostgreSQL 18 tools with an operator-configured service and protected password file. Create the restore destination as a new isolated database. Repeat for each separate tenant database.

```sh
pg_dump -Fc -d "$SOURCE_DB" -f flow.dump
pg_restore --exit-on-error -d "$EMPTY_TEST_DB" flow.dump
```

Compare counts and ordered row hashes for Definitions, Requests, Purchases and Decisions in the workflows schema. Verify a private attachment separately in the matching object-store backup. Check `/health/ready` and `/health/live`. Stop traffic if readiness fails. Keep backups outside the checkout.
