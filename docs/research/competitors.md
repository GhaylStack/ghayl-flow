# Ghayl Flow | مسارات الموافقة

## Requester review · 14 December 2026

[Camunda Tasklist](https://docs.camunda.io/docs/components/tasklist/userguide/using-tasklist/) describes filtering a queue to locate relevant assignments. Flow applies a separate status and overdue filter to a requester’s latest purchases. The matching count and amount per currency help the requester review returned items without combining currencies or changing reviewer queues. No competitor runtime was tested.

توضح وثائق Camunda طريقة ترشيح قائمة المهام للوصول إلى التكليفات المطلوبة. يتيح غيل لمقدّم الطلب ترشيح مشترياته الأخيرة حسب الحالة والتأخير ومراجعة المبالغ بعملات منفصلة دون تغيير صندوق المراجع. اقتصرت المقارنة على الوثائق.

## Product decision

A department coordinator needs to know who can approve a request now, why it stopped and which rules applied when it was submitted. Give requesters, managers and finance staff a shared decision history. Start with an ordered approval chain that survives a restart. External automation depends on reliable completion semantics.

## Competitive evidence

The middle column records documented capabilities, without independent runtime testing. The right column and all priorities below are Ghayl design proposals.

| Official source | Documented behavior | Decision for Flow |
| --- | --- | --- |
| [Microsoft Power Automate approvals](https://learn.microsoft.com/en-us/power-automate/get-started-approvals) | Supports ordered decisions, first response, unanimous approval and custom responses. People can respond through several Microsoft surfaces. | State the completion rule on each step. Ship ordered decisions first. Keep the authoritative decision in an authenticated inbox. |
| [Camunda 8.9 Tasklist](https://docs.camunda.io/docs/8.9/components/tasklist/userguide/using-tasklist/) | Tasks can be assigned or claimed. Users can sort by due date, follow-up date and priority. Follow-up marks when to start work. | Show the current owner and deadline. Enforce authorization separately from queue filtering. Add shared queues once concurrent claims are safe. |
| [n8n Wait](https://docs.n8n.io/integrations/builtin/core-nodes/n8n-nodes-base.wait/) | Can pause for a webhook, use header or JWT authentication and resume on a configured time limit. Short timer waits can stay in process. | Persist every human wait. Timeouts should notify or escalate. A timeout must never count as consent. |

## Feature priorities

| Priority | Workflow | Operations and exit criterion |
| --- | --- | --- |
| P0 | Publish a validated ordered template with bilingual labels and named assignees. Submit, approve, reject with reason and inspect status. | Pin the template revision. Persist pending tasks, deadlines and decision history. One active task per pending request, none after completion. |
| P1 | First-response and unanimous steps, group claims, delegated coverage with end dates, reminders and escalation. | Test simultaneous claims, first rejection under unanimity, expired delegations and duplicate scheduler deliveries. |
| P2 | Conditional branches, preview against sample inputs, authenticated callbacks and outbound connectors. | Require deterministic branch selection, bounded retries, replay protection and operator-visible delivery failures before enabling integrations. |

## Proposed release and acceptance tests

These targets describe the research roadmap. See [the current English scope](../en/product.md) or [النطاق الحالي](../ar/product.md) for implementation and validation status.

An employee submits a purchase request with item and amount. The manager approves before finance can decide. Finance approval completes the request. A rejection at either step ends the run. The product records authorization only. It initiates no payment.

1. Publish revision 1 with distinct managers and finance reviewers. Refuse empty steps, unresolved assignees and cross-organization references. Reject self-approval in this template.
2. Submit twice with the same request key and payload. Return one run and one manager task. A changed payload under that key fails. Finance cannot decide through a direct API call yet.
3. Publish revision 2 with a different reviewer. Restart the service. The original request still uses revision 1. A new request uses revision 2.
4. Submit two competing decisions against the same pending task. Commit the winning decision, history event and next state atomically. A stale decision fails without adding another event. Retrying the winning key reproduces its result.
5. Reject without a reason and verify no state change. Reject with a reason and verify there is no open task. On a separate run, approve both steps and verify the requester sees both actors, timestamps and the final outcome.
6. Advance the clock beyond a due date. Show overdue status without changing the outcome. Another organization cannot read the request, event list or task count.

## Arabic, English and local operation

Use an Arabic-first inbox with طلباتي, بانتظار موافقتي and متأخر alongside English equivalents. Mirror navigation and alignment, isolate references such as PO-142 and preserve chronological order in both locales. Persist instants in UTC and display the organization’s configured time zone. The core approval path should run on premises with local identity and persistence, without external mail or workflow services.

## Dependencies and limits

Directory membership, reassignment after staff departure and audit retention require operator policies. Fail closed on missing assignees and surface the blocked request to an authorized operator. Persist transitions transactionally before enabling background notifications. This scope makes no BPMN interoperability or electronic signature assurance claims.

Use the linked documentation as behavioral evidence only. No third-party engine, connector code, UI assets or templates are proposed for redistribution. Review the exact edition, version and redistribution terms separately before embedding any engine.

## Source review · 2026-12-13

Rechecked Microsoft's approval options and Camunda's distinction between follow-up and due dates at the links above. The hosted n8n page returned HTTP 403 in this environment. The [official Wait node documentation source](https://github.com/n8n-io/n8n-docs/blob/main/docs/integrations/builtin/core-nodes/n8n-nodes-base.wait.md) describes database-backed waits and webhook resumption. Flow persists the human decision separately from reminders and escalation. No vendor runtime was installed or evaluated.
