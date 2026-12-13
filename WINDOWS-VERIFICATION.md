# Ghayl Flow · Windows verification

2026-12-13 · Windows, .NET SDK 11.0.101, Python 3.13.16, Docker Engine 29.10.1. Independent checkouts from the private implementation branch. Each result below applies only to its linked revision.

تخص النتائج الالتزام المحدد في كل قسم. لا تثبت هذه الفحوص نجاح GitHub Actions أو اكتمال متطلبات الإصدار.

## Commands

Run from a clean repository root with Python UTF-8 mode enabled. The HTTP step requires the source gate and a successful unit suite.

```powershell
$env:PYTHONUTF8=1
$env:DOTNET_PROCESSOR_COUNT=4
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet test src/Tests/Workflows.Tests/Workflows.Tests.csproj -c Release --logger 'trx;LogFileName=unit.trx'
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter 'FullyQualifiedName~WorkflowTests.Flow_' --blame-hang-timeout 8min --blame-hang-dump-type none --logger 'trx;LogFileName=http.trx'
```

## [413f06014526](https://github.com/GhaylStack/ghayl-flow/commit/413f06014526f9263f7d846226745a051c1232fc)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylFlow source, migration and test selection.

**unit** · 5/5 passed. Exit code 0.

- Passed · `Workflows.Tests.WorkflowValidationTests.Path_requires_an_ordered_step_with_a_supported_assignee`
- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Skip", revision: 1)`
- Passed · `Workflows.Tests.WorkflowValidationTests.Two_person_review_requires_distinct_named_users`
- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Approve", revision: 0)`
- Passed · `Workflows.Tests.PurchaseTests.Validate_required_identity_and_product_fields`

**http** · 5/5 passed. Exit code 0.

- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Flow_reviewer_can_read_and_approve_only_after_submission`
- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Flow_two_distinct_reviewers_and_deadline_events(decision: "Approve", status: "Approved")`
- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Flow_group_claim_has_one_winner_and_can_be_released`
- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Flow_two_distinct_reviewers_and_deadline_events(decision: "Reject", status: "Rejected")`
- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Flow_draft_retries_are_atomic_and_foreign_tenants_cannot_access_the_record`

## Remaining checks

Re-run on the integrated head. Complete architecture, both web builds, live bilingual browser journeys, backup and restore, load tests and release verification. See [release scope](FEATURE-MATRIX.md).
