# Release checklist · قائمة قبول الإصدار

- [x] [Cycle 2](docs/QA-CYCLE-2.md) covered revoked membership, claim and decision races, local midnight, rollback, 24 accessibility samples and 12 keyboard journeys.

Private review only. هذه نسخة مراجعة خاصة ولا تُعد موافقة على الإصدار.

- [x] Detached source, pinned commit, notices, fonts and lockfiles present.
- [x] Two additive Workflows migrations reviewed and applied with DbMigrator. Repeat apply and EF model check completed.
- [x] Linux Release build, architecture, unit, focused HTTP, PostgreSQL and RustFS fixtures. Local results in [TEST-EVIDENCE](docs/TEST-EVIDENCE.md).
- [x] Arabic and English UI, dark and light mocked tests, live requester and reviewer, database outage and recovery.
- [x] Rehearsed logical database restore and compared ordered synthetic records.
- [x] Regenerated bilingual handbook and tested local search.
- [ ] Latest revision on clean Windows Docker Desktop. The older Windows report covers 413f060 alone.
- [ ] Repeat stock Linux startup without local image wiring. Verify organization-specific time zones, large queues, expired claims and job throughput under realistic load.
- [ ] Complete assistive technology and contrast audit. Verify off-host recovery with object storage, per-tenant backup policy, operational logs, secret rotation and rollback.
- [ ] Coordinator to verify all P0/P1 scenarios in [scope PR](https://github.com/GhaylStack/ghayl-flow/pull/1), runner availability, Product CI on the exact reviewed commit, release authorization and deployment separately.

تبقى تجربة النسخة الأخيرة على ويندوز ولينكس دون تعديلات، واختبارات الحمل والإتاحة واستعادة مخزن الملفات، واعتماد المنسق لنتائج CI والإصدار والنشر. لا تعني علامة النجاح المحلية اجتياز بوابات الإصدار.


## Windows review · 567aa92

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Confirm clean-host startup, full P0/P1 journeys, production recovery, off-host recovery, accessibility, performance and CI at the final candidate.

## Review candidate

- [x] Record the tested versions for F01–F08 and F10 in [acceptance](docs/ACCEPTANCE.md).
- [ ] F09 requires clean hosts and independent restore verification.
- [x] Verify DbMigrator pins legacy active and in-progress groups once and preserves existing claims and decisions before restarting services.
- [x] Confirm delayed notices, expiry, scanner replay across restarts and queue timings with synthetic data. [Windows evidence](docs/TEST-EVIDENCE.md#http-and-postgresql-results)
- [ ] Repeat rapid keyboard navigation after the coordinated tenant-theme fix and inspect sanitized server logs. A successful workflow did not exclude errors in the shared endpoint.
- [ ] Exercise legacy role-only and cross-unit remediation on an isolated copy before any operational upgrade.

- [x] Theme lifetime review · 83e07ee. Release compiled with zero warnings. Passed the scoped product, tenant, permissions and cache-lifetime tests. [Evidence](docs/TEST-EVIDENCE.md)

- [x] Populated rollback impact and same-host database and object-store restore with tenant denials at 83e07ee. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Verify independent-host recovery and the exact reviewed commit in CI.

- [x] Both client builds and lint exited 0 at d2bcd6b. All 40 primary button color and focus states passed. [Details](docs/TEST-EVIDENCE.md)

- [x] PostgreSQL restore comparison at `10300e5` passed ten isolated checks, including equal-count tenant drift and missing history. [Evidence](docs/TEST-EVIDENCE.md#restore-comparison-at-10300e5)
- [ ] Run the [comparison](docs/en/deployment.md) on independent hosts before reopening writes. Verify stored files and tenant access separately. F09 stays open.
