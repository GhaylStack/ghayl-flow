# Ghayl Flow | Purchase approvals

## Try the first workflow

Open `/flow` in the organization dashboard with `Permissions.Workflows.Request` and an active unit grant. Use synthetic data during evaluation.

1. Ask a unit administrator to activate a path that prevents self-approval. Choose a reviewer other than the requester for the first step.
2. Enter the item as subject, a positive amount with up to three decimal places, a three-letter uppercase currency code and a calendar date. Save the draft and check the summary.
3. Submit the draft. Reviewers open **Awaiting my approval** and decide in order. A purchase rejection requires a comment. Check the history for the actor, time and revision.

Filter the latest 100 personal records on the page. Open a record for attachments, decisions and the pinned path version. The server checks workflow access on detail reads.

## Review your recent purchases

1. Under **My latest 100 records**, choose a **Request status** and switch on **Overdue only** to find work past its due day. The search box narrows the same list by subject, record ID, amount, currency or date. **Clear filters** resets these controls without changing the draft above.
2. A draft, returned or pending purchase becomes overdue after its due day in the current step’s time zone. A missing zone falls back to Asia/Muscat. Refresh after midnight. An approved, rejected or cancelled request stays out of the overdue list.
3. Check the matching count and each currency subtotal. For example, two requests for 0.100 and 0.200 OMR show 0.300 OMR. A 15 USD request appears separately. With all statuses selected, totals include unsuccessful and unfinished requests. Choose **Approved** to restrict the amounts to approvals, and clear **Overdue only**.

Totals describe the matching personal records on this page. They cannot establish actual payments or spending across the organization. Reviewer inbox filters operate separately.

## API and persistence

- POST `/api/v1/workflows/flow` accepts `CreatePurchaseCommand` and returns a workflow request UUID. Supply a unique submission key for each intended draft. An identical retry by the same tenant and requester returns the existing ID. A changed payload conflicts.
- GET `/api/v1/workflows/flow` lists personal records. Pass `?requestId=<UUID>` for a single authorized record.
- `Modules.Workflows/Features/v1/CreatePurchase/` writes the Purchase and workflow request under the same transaction. The record ID is the workflow source ID. The tenant and request IDs form a composite foreign key. Workflow decisions use an expected revision.

## Configure a path

Open **Approval paths** with `Permissions.Workflows.ManageDefinitions` for the unit. Provide both an English and an Arabic label for every step. Choose a named reviewer or a unit or role for first response. Adding a distinct second named reviewer requires both votes. A single rejection ends the request. Use a separate supervisor for escalation. Activate the saved revision. The draft keeps its selected version when a new one is published.

A unit step must target the path’s own unit. Saving a version fixes the eligible reviewers for each role or unit. Activation and purchase submission check that every stage is staffed. Joining later requires a new version. Losing membership, a role or scope can remove access to an existing request. A replacement version affects new drafts only.

At submission the server checks named reviewers across all steps. If a reviewer or supervisor is the requester, cancel the draft and select another path. For delegated coverage, the grantor needs both Approve and Delegate in the unit. Coverage starts inclusively and ends exclusively. A group member can claim a task for up to 30 minutes. Revocation releases a delegated claim immediately. The task list returns 25 eligible rows per page in deadline order.

## Decisions and corrections

POST `/api/v1/workflows/requests/act` with `id`, `expectedRevision`, `action`, an optional `delegationId` and `comment`. On conflict reload the request before deciding again. Use `Claim` and `Release` on shared steps. Explain both `Reject` and `Return`. After a return only the requester can save changed values with `Revise` and a `correction` object containing `subject`, `amount`, `currency` and `due`. Check the prior values in history. Submit the revised draft to restart at step one. Cancellation leaves the history intact.

## Deadlines

Set the stage’s IANA time zone, for example `Asia/Muscat`. When Hangfire is available the minute job scans up to 50 due items per active tenant per run. A reminder becomes due at local midnight on the due date. Escalation becomes due the following day. Automatic recipients require active unit membership and scope. If no eligible recipient is available, the job retries later. A supervisor with current approval scope can read the escalated record. Escalation alone grants no vote. Manual and automatic notices share the same step history for deduplication. Timeouts never grant consent.

Check the Hangfire recurring job `flow-deadlines` and the persisted history after a restart. A missing recipient delays another attempt for 15 minutes. A reminder to a group claimant requires a valid lease and current assignment or delegation. The delivery handler rechecks authorization, stage and closure before inserting an alert. If a notice is obsolete, the journal still records the threshold. A journal entry does not confirm external delivery. Check the task list directly, especially when an unclaimed group has no individual reminder recipient.

## Conditional purchase review

Open **Definitions** with management access in the unit and create a new version. Keep the first reviewer mandatory. Add Finance as a later step, select **Require this step only for matching purchases**, set OMR and enter 50 as the minimum. **Preview route** shows a purchase of 49.999 skipping Finance and 50 including Finance. Changing the sample or a rule clears the previous preview. Preview checks branching only. Saving still checks staffing and permission.

Each rule matches its currency exactly. The minimum is inclusive and the optional upper limit is exclusive. If several rules match, every matching step runs in the saved order. A different currency skips the conditional step, so configure any required fallback as unconditional. Conditional paths require separate reviewers and are restricted to purchase requests. A corrected purchase follows the same version with the new amount and currency on resubmission. History retains the original step numbers.

For a connected unit, open an approved or rejected purchase and refresh **Outcome delivery**. A retry shows the failure count and next attempt. A verified receipt confirms a signed response. If delivery stops, ask the operator to reconcile the request ID at the receiver before considering recovery. Never resubmit the purchase to retry a notification.

[Deployment](deployment.md) · [Limits](known-limitations.md) · [Competitor research](../research/competitors.md)

## Purchase preview decisions

Enter a positive amount with up to three decimal places and select the currency. The preview shows stages selected by the server and explains skipped stages. The lower bound is inclusive and the upper bound exclusive. Preview again after changing the amount, currency or rule.

## Order the task inbox

The inbox defaults to due-date order. Choose oldest or newest by the latest submission to change the order and return to page one. Each row continues to show its due date. Assignment and delegation are checked before an item counts towards a page.
