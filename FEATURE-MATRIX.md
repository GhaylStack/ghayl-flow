# Ghayl Flow | Release scope and acceptance

يحتاج مقدم طلب الشراء إلى معرفة صاحب القرار الحالي وسبب التأخير. يشمل نطاق الإطلاق الإرجاع والتفويض والتصعيد، وتبقى المدفوعات خارج النطاق. لم تثبت اختبارات القبول بعد.

## Evidence and user needs

A requester needs to see who owns the next decision. A finance reviewer needs a reliable sequence and a reason for every refusal. The baseline Purchase handler checks an active path and blocks paths allowing self-approval. Personal filtering covers 100 records. The browser computes lateness locally. Approval never moves funds.

The following vendor documentation was consulted on 2026-12-13. Capabilities are documented by vendors. The last column is our design judgment. No competitor runtime was evaluated or component adopted.

| Official source | Task and interaction | Setup, operation and integration | Ghayl decision |
| --- | --- | --- | --- |
| [Power Automate approvals](https://learn.microsoft.com/en-us/power-automate/get-started-approvals) | Reviewers can decide in order, by first response or unanimously | The approval action uses Dataverse and supports Outlook and Teams responses | Label the rule at each stage and record decisions in an authenticated local inbox |
| [Camunda Tasklist](https://docs.camunda.io/docs/components/tasklist/userguide/using-tasklist/) | Staff sort assigned work by priority, follow-up or due date | Process tasks surface in Tasklist with separate start and completion targets | Keep reminders separate from hard deadlines |
| [n8n Wait](https://docs.n8n.io/integrations/builtin/core-nodes/n8n-nodes-base.wait/) | Designers choose when an execution resumes | Configure a timer or an authenticated per-execution callback | Persist human waits and make timeout an escalation event |

## First release

P0 and P1 are required for launch. P2 is deferred. This extends the [research scenarios](docs/research/competitors.md). Partial means related source exists at `915ccdb` and the criterion still needs proof. Planned means additional work is required. Test status refers to the complete acceptance scenario at that baseline.

| Feature | Problem | Priority | Decision | Implementation target | Acceptance scenario | Source / test status |
| --- | --- | --- | --- | --- | --- | --- |
| Procedure revisions | Edits reroute active purchases | P0 | Adopt | Publish bilingual ordered stages with eligible unit reviewers and pin the revision on submission | Reject empty or foreign stages. Publish v2 and restart. Only new submissions use v2 | Partial / unverified |
| Purchase drafts | Retries duplicate requests | P0 | Adopt | Persist Purchase and workflow atomically with actor, tenant, submission key and payload comparison | Concurrent OMR 12.750 retries yield one ID. Reusing the key for 12.751 conflicts. Reject zero and four decimal places | Partial / unverified |
| Ordered decisions | Wrong actor or stale tab changes result | P0 | Adopt | Check current stage, scope, separation of duties and revision inside a transaction | Deny requester, foreign unit and early finance approval. Race approval and reasoned rejection. Commit one decision. Blank rejection changes nothing | Partial / unverified |
| Status and audit | Disputed outcome | P0 | Adopt | Append actor, stage, version, reason, UTC instant and outcome on each transition | After restart reconstruct both reviewers and final outcome. No open task after completion. Foreign users see no history or counts | Partial / unverified |
| Return for correction | Rejection forces a new file | P1 | Adopt | Require a comment, suspend approvals and resubmit a revised snapshot from step one | Finance returns a request. Only its requester edits it. Old tasks fail and original values remain visible in history | Planned / unverified |
| Work queue and delegation | Absent reviewer stalls work | P1 | Adopt | Page authorized tasks by deadline. Bind coverage to unit, interval and named delegate. Record both identities | Concurrent group claims yield one owner. Deny expired, revoked and self-approving delegates, including direct calls | Partial / unverified |
| First response and unanimity | Teams need explicit completion rules | P1 | Adopt | Freeze reviewer set for each stage and serialize votes | First valid response wins a race. Unanimity requires every approval and terminates on first rejection. No repeated vote | Planned / unverified |
| Reminders and escalation | Overdue requests go unnoticed | P1 | Adopt | Schedule by organization time zone, deduplicate outbox events per task and notify assigned supervisor after commit | Advance time across midnight, replay jobs and restart. One alert per threshold, no automatic consent, no notice after closure or rollback | Planned / unverified |
| Branching and callbacks | External automation | P2 | Defer | Preview deterministic routes and authorize signed callbacks | Replayed callbacks cannot advance twice. Failed deliveries remain visible after bounded retries | Deferred / untested |
| Installation and recovery | Unrecoverable writes | P0 | Adopt | DbMigrator, private backups, readiness check and tenant-safe logs | Install on clean Linux and Windows hosts, migrate twice, restore to an isolated host, compare records and audit events, fail readiness on lost database | Pending / unverified |
| Arabic and English journey | Direction changes and narrow layouts hide actions | P1 | Adopt | Dashboard, localized errors, licensed Tajawal, logical focus order and reduced motion | Complete the core journey with keyboard at 360, 768 and 1440 px, RTL and LTR, light and dark. Verify visible focus, contrast, empty, loading and failure states | Partial / unverified |

## Evidence required

Start with [PurchaseTests](src/Tests/Workflows.Tests/PurchaseTests.cs) and [FlowRecordTests](src/Tests/Integration.Tests/Tests/Workflows/FlowRecordTests.cs). Confirm nonzero executed tests for `WorkflowTests.Flow_` using real HTTP and PostgreSQL. The baseline browser spec uses mocked HTTP. Repeat the journey against live services with separate users, units, organizations and tenants. Include session refresh, expiry, logout and direct API denial. Record the candidate SHA, environment, commands, counts, failures and artifacts in [TEST-EVIDENCE](docs/TEST-EVIDENCE.md).

[Current behavior](docs/en/product.md) · [النطاق الحالي](docs/ar/product.md) · [Limits](KNOWN-LIMITATIONS.md)

## Initial validation · 2026-12-13

Baseline commit 915ccdbf766b607b17a0a70835d33368c16049e5

GitHub blocked runner allocation due to account payment or spending limits. No tests ran. Review billing before retrying.

- [Prepare foundation](https://github.com/GhaylStack/ghayl-flow/actions/runs/49101420338) · attempt 1 · failure
- [Product CI](https://github.com/GhaylStack/ghayl-flow/actions/runs/49101420247) · attempt 2 · failure

تعذّر بدء المهام بسبب الفوترة. لم تُنفَّذ اختبارات التطبيق في هذه التشغيلات. راجع [معايير القبول](FEATURE-MATRIX.md) قبل اعتماد الإصدار.

[Independent Windows checks by commit](WINDOWS-VERIFICATION.md) · [Implementation review](https://github.com/GhaylStack/ghayl-flow/pull/2)
