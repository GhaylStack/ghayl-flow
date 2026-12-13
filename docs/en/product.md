# Ghayl Flow | Purchase approvals

## Try the first workflow

Open `/flow` in the organization dashboard with `Permissions.Workflows.Request` and an active unit grant. Use synthetic data during evaluation.

1. Ask a unit administrator to activate a path that prevents self-approval. Choose a reviewer other than the requester for the first step.
2. Enter the item as subject, a positive amount with up to three decimal places, a three-letter uppercase currency code and a calendar date. Save the draft and check the summary.
3. Submit the draft. Reviewers open **Awaiting my approval** and decide in order. A purchase rejection requires a comment. Check the history for the actor, time and revision.

Filter the latest 100 personal records on the page. Open a record for attachments, decisions and the pinned path version. The server checks workflow access on detail reads.

## API and persistence

- POST `/api/v1/workflows/flow` accepts `CreatePurchaseCommand` and returns a workflow request UUID. Supply a unique submission key for each intended draft. An identical retry by the same tenant and requester returns the existing ID. A changed payload conflicts.
- GET `/api/v1/workflows/flow` lists personal records. Pass `?requestId=<UUID>` for a single authorized record.
- `Modules.Workflows/Features/v1/CreatePurchase/` writes the Purchase and workflow request under the same transaction. The record ID is the workflow source ID. The tenant and request IDs form a composite foreign key. Workflow decisions use an expected revision.

## Deployment and verification

The integration script updates the generated Workflows module, its context and dashboard. Generate and inspect `ProductFlowRecords` using `scripts/migration-plan.json` before deployment. Back up the affected tenant databases, then use DbMigrator on disposable tenants. Check repeat migration and restoration before rollout. Restore application and database together if rollback is needed.

`PurchaseTests.cs` covers input validation. `FlowRecordTests.cs` covers concurrent retries, conflicting payloads, reserved source identifiers and cross-tenant denial. `tests/workflows/flow.spec.ts` uses mocked HTTP responses. The scripts passed repeat-application checks on renamed source excerpts. Client syntax was parsed. Compilation, migrations, integration and browser runs require separate CI evidence.

## Boundaries

The browser compares the due date with its local calendar. A late request remains open. Currency validation checks shape only. Monetary transfers, reminders, automatic escalation and parallel approvals are outside this slice.

[Competitor research and proposed roadmap](../research/competitors.md)
