# Ghayl Flow · Verification record · 2026-12-13

[Cycle 2](QA-CYCLE-2.md) records separate server and live client revisions, regressions, commands and remaining checks.

[Review PR #2](https://github.com/GhaylStack/ghayl-flow/pull/2) · [Progress](../PROGRESS.md) · [Release checklist](../RELEASE-CHECKLIST.md)

## نطاق النتائج

نسخة التطبيق المختبرة على لينكس هي [2120832](https://github.com/GhaylStack/ghayl-flow/commit/2120832f946590c5b87d7042c919dff704e641c5). يقتصر التحديث اللاحق على الأدلة والتوثيق ومولّد الموقع وملفاته. نجح البناء بلا أخطاء أو تحذيرات ونجح ٨ اختبارات وحدة و٦٤ اختبار معمارية و١٠ اختبارات HTTP مركّزة. لا تُجمع المجموعة المركّزة مع الاختبارات الموسعة المتداخلة. اختبارات Chromium الثمانية عشر تحاكي الشبكة. نجحت رحلة حية منفصلة بجلستين، إحداهما عربية والأخرى إنجليزية.

أبلغ المراجع المستقل عن نجاح ٥ من ٥ للوحدة و٥ من ٥ للتكامل الفعلي على ويندوز **للنسخة 413f060 فقط**. يلزم إعادة التحقق من النسخة الحالية. تعذّر تخصيص مشغلات GitHub بسبب الفوترة بحسب المنسق. لم يحصل دمج أو نشر.

## Baselines and provenance

- Base `915ccdb`. Both [Prepare foundation](https://github.com/GhaylStack/ghayl-flow/actions/runs/49101420338) and [Product CI](https://github.com/GhaylStack/ghayl-flow/actions/runs/49101420247) reported failure. The coordinator confirmed a billing or spending limit before runner allocation. No success inferred. The current workflow listens for PRs to main and pushes to main or build/initial-foundation. This draft targets build/initial-foundation from codex/flow-release.
- Linux, .NET SDK 11.0.101, Node 26.14.0, Docker 29.9.2, PostgreSQL 18.7 Alpine and RustFS 1.0.7. Source [8de49ef](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b), template 1.1.0. The local pack and generation copied 2,995 files without replacing overlays. LICENSE and NOTICE matched the upstream checkout byte for byte.
- Independent Windows QA at [413f060](https://github.com/GhaylStack/ghayl-flow/commit/413f06014526f9263f7d846226745a051c1232fc) only, reported by the reviewer. SDK 11.0.101 with Docker PostgreSQL 18.7 and RustFS 1.0.7. Workflows.Tests 5/5, filtered live HTTP 5/5. No later Windows run confirmed.

## Linux commands and observed outcomes

```sh
python3 scripts/bootstrap-foundation.py ../starter
python3 scripts/integrate-product.py
python3 scripts/validate-repository.py
python3 scripts/prepare-migrations.py
python3 .github/scripts/check-product.py
dotnet restore src/GhaylFlow.slnx
dotnet build src/GhaylFlow.slnx -c Release --no-restore -warnaserror
for p in Workflows.Tests Architecture.Tests; do
  dotnet test "src/Tests/$p/$p.csproj" -c Release --no-build --results-directory "$PWD/TestResults" --logger "trx;LogFileName=$p.trx"
done
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~WorkflowTests.Flow_' --results-directory "$PWD/TestResults" --logger 'trx;LogFileName=Integration.Tests.trx'
python3 .github/scripts/check-product.py --results
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~Tests.Workflows.|FullyQualifiedName~Tests.Sessions.|FullyQualifiedName~Tests.Files.|FullyQualifiedName~Tests.Health.'
```

The generator and migration preparation skipped existing owned source on repeat. Initial EF metadata failed with NETSDK1004. Preparation now restores the solution first. The new partial classes use the project naming convention, retaining the timestamped migration IDs. After resolving an overlapping build file lock, the serial Release build reported 0 warnings and 0 errors.

| Suite | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Workflows.Tests | 8 | 0 | 0 |
| Architecture.Tests | 64 | 0 | 0 |
| Focused HTTP, database and worker | 10 | 0 | 0 |
| Extended workflows, sessions, files, health (includes focused tests) | 119 | 0 | 0 |

The focused tests cover submission retries, tenant and unit denial, early decisions, correction history, group races, expiry caps, revocation, two-person decisions and repeated scans. They reject a requester in either named seat, verify the supervisor has read-only access after escalation and deny repeated alerts. The extended session includes file upload, visibility and private workflow attachments. Local TRX files passed the repository checker. No hosted artifact is claimed.

## Browser and dependencies

```sh
for app in admin dashboard; do
  npm ci --prefix clients/$app --no-audit
  npm run build --prefix clients/$app
  npm run lint --prefix clients/$app
  npm audit --prefix clients/$app --json
done
npm audit --json
dotnet list src/GhaylFlow.slnx package --vulnerable --include-transitive --no-restore
(cd clients/dashboard && npx --no-install playwright install chromium)
(cd clients/dashboard && npm run test:e2e -- --workers=2 --project=chromium tests/workflows/)
```

Both clients built. ESLint recorded zero errors, 8 admin warnings and 12 dashboard warnings. The admin checks ran during initial preparation, with no subsequent admin changes. npm reported zero known vulnerabilities at the root and in each client. The NuGet check during preparation reported no vulnerable packages across 62 projects. These are point-in-time dependency results.

Chromium passed 18/18 mocked tests including 12 combinations of language, light/dark and width (360, 768, 1440 pixels), two notice checks and four shared workflow tests. A label collision was fixed using the exact accessible name. Checked keyboard submission, direction and horizontal fit. SignalR negotiation warnings occurred in the mocked shell. Visual spot checks used mobile Arabic dark and English light screenshots. A full accessibility audit remains open.

## Live services and recovery

- A separate checkout of 1d0e896 ran `bash run-local.sh`. Both npm installs and Aspire started. Stock Docker builds could not reach Alpine and Go repositories from inside this cloud network. Rebuilt the pinned Dockerfile stages using temporary BuildKit CA mounts, the configured proxy and its host mapping. All four images built with package updates and certificate checks. A scratch AppHost at 425a2f4 referenced these local images. No change to the committed launch configuration. The unmodified clean start remains unverified.
- DbMigrator and demo seeding finished. The live stack returned 200 and 16 healthy checks at `/health/ready`. An unauthenticated Flow GET returned 401. Chromium used a test-only exception scoped to the localhost development certificate's public key. Two Acme sessions, a basic requester and an administrator, created an OMR 12.750 purchase in the RTL dashboard and approved it in English. The saved `node scripts/check-live-flow.mjs` passed again at 2120832 with this local browser configuration. It uses the real API for setup and the browser for both decisions and verification. On a machine with a trusted development certificate use the command directly.
- During the earlier live journey, stopping only the synthetic Aspire PostgreSQL container returned HTTP 503 on readiness and 200 on liveness. Starting it again returned readiness to 200. A new requester session read amount 12.75, Approved, and Create → Submit → Queue → Approve. This tested the database restart, not an independent Windows or multi-host deployment.
- In a separate disposable database, an older migrator binary initially lacked the product table. After rebuilding, ran `dotnet run --project src/Host/GhaylFlow.DbMigrator -c Release --no-build -- apply` twice for each upgrade. Confirmed both `20261213111533_ProductFlowRecords` and `20261213112137_FlowCorrectionsAndDeadlines` in migration history. Repeat apply completed without additional changes. EF tool 11.0.0 warned about runtime 11.0.1. The following check found no pending model changes.

```sh
dotnet ef migrations has-pending-model-changes --project src/Host/GhaylFlow.Migrations.PostgreSQL --startup-project src/Host/GhaylFlow.Api --context WorkflowsDbContext --configuration Release --no-build
docker exec flowpg pg_dump -U postgres -Fc flowtest > ../flow.dump
docker exec flowpg createdb -U postgres restored
docker exec -i flowpg pg_restore -U postgres --exit-on-error -d restored < ../flow.dump
```

Restored into an isolated database on the same PostgreSQL server. Matching counts and MD5 of ordered row JSON for 1 synthetic definition, 10,000 requests, 10,000 purchases and 10,000 decisions. A single EXPLAIN ANALYZE purchase lookup using tenant and request ID selected IX_Purchases_TenantId_RequestId and executed in 0.039 ms on warm data. This is a lookup measurement only. No capacity or latency percentile claim.

## Handbook

`npm ci --ignore-scripts --no-audit --no-fund`, `node scripts/build-docs.mjs` and `python3 scripts/validate-repository.py` passed. There are 18 articles, 22 HTML pages including indexes, and 488 local references resolved. Ctrl+K searches for escalation and التصعيد opened results at 360 px with no horizontal overflow. Tajawal fonts, OFL and source notices are present.

نجح ١١٩ اختبار تكامل موسعًا، تشمل المجموعة المركّزة. سجّل الفحص ١٨ حالة متصفح بالمحاكاة. أُعيدت قاعدة تجريبية على الخادم نفسه وتطابقت القيم لعشرة آلاف طلب ومشترياتها وقراراتها. نجح تشغيل الخدمات محليًا بصور مبنية بإعدادات الثقة الخاصة ببيئة الاختبار. ما زالت تجربة التشغيل الافتراضية دون تعديل واستعادة المرفقات خارج الخادم واختبارات الحمل واعتماد البوابات مطلوبة.


## Windows laptop verification · 567aa92

Existing Windows 11 Pro, SDK 11.0.101, Docker Linux 29.10.1, PostgreSQL 18.7, RustFS 1.0.7, Node 26.13.1, Playwright 1.65.2. Tested source **567aa92**. A repeat launcher preflight passed once the shared Aspire ports were available.

- Source and test selection passed with Python 3.13.16 using the default Windows encoding environment. Release solution build passed with -warnaserror. Workflows.Tests 11/11, Architecture.Tests 64/64, HTTP filter FullyQualifiedName~WorkflowTests.Flow_ 11/11. Separate session, file, health and organization HTTP filter 106/106. Counts are passed/total.
- Both web clients built. npm audit reported zero known vulnerabilities per client. The transitive NuGet scan returned no vulnerable packages across 62 projects.
- Chromium, one worker, tests/workflows/flow.spec.ts with mocked routes, 14 passed. The original long Windows PATH prevented command resolution. Retried with a process-local PATH and an isolated Vite port. Mocked SignalR warnings do not establish a live connection.
- Separate disposable services used random loopback ports. DbMigrator apply passed twice. pg_dump and pg_restore into another database on the same instance produced identical sorted schema/table inventories (60 tables). This checks the inventory only.
- A separate seeded run reached /health/ready HTTP 200. Chromium signed in with two independent Acme tenant administrator sessions at 360 px Arabic RTL and 1440 px English LTR, read the authenticated profile and opened /flow without horizontal overflow. On a separate empty PostgreSQL fixture, EF generated the reverse SQL and psql executed it with ON_ERROR_STOP. DbMigrator then restored the original schema, table, column name, type and nullability inventory. Result: reversed 20261213112137_FlowCorrectionsAndDeadlines to 20261213111533_ProductFlowRecords reapplied 657 columns. No operational data was downgraded. A repeat build hit MSB3021/MSB3026/MSB3027 while integration tests held DLLs. Rebuilding after the tests exited passed with no warnings. The initial isolated API harness used a two-character Hangfire username. It passed startup validation after the harness supplied a valid username. Keyboard script 37aa7d6 detects the native date order after Windows interpreted April 3 as March 4. The two-session purchase and approval journey passed with the keyboard matrix and four persisted history events.

Reproduce from the solution root using the project and filters in product.json. Use dotnet build src/GhaylFlow.slnx -c Release -warnaserror -m:2, dotnet test for each project with -c Release --no-build and the indicated filters, npm run build per client and the Chromium product spec with --workers=1. The live probe ran the Release API and Vite directly with test-only PostgreSQL, Valkey, RustFS and Mailpit. No stock Aspire startup, clean OS install, production data rollback, off-host object recovery or final CI pass is inferred.

## Review candidate

Implementation `12df1e2` adds immutable reviewer lists, bilingual stage validation, strict decimal scale and dispatch-time checks. The new HTTP cases in `src/Tests/Integration.Tests/Tests/Workflows/FlowAcceptanceTests.cs` include 51 purchases, three pages, three scans, claim expiry, late membership and delayed delivery. The clock fixture also replays alerts after closure. See [acceptance](ACCEPTANCE.md).

### Windows verification and cutover

Candidate `6243319` includes the tenant permission cache change `6185137` and the legacy reviewer upgrade. Windows laptop, two logical processors for .NET, 13 December 2026. Initial Release build at `6185137` passed. Rebuilding with the migration and regression case passed with zero warnings and errors. Tests ran from those Release binaries.

```powershell
$env:DOTNET_PROCESSOR_COUNT = '2'
dotnet build src/GhaylFlow.slnx -c Release -warnaserror -m:2
dotnet test src/Tests/Workflows.Tests -c Release --no-build -m:2
dotnet test src/Tests/Architecture.Tests -c Release --no-build -m:2
dotnet test src/Tests/Integration.Tests -c Release --no-build -m:2 --filter 'FullyQualifiedName~Tests.Workflows.|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests' --logger trx
```

Workflows.Tests passed 11/11 and Architecture.Tests 64/64. Dashboard and admin production builds passed. The first dashboard command could not find tsc with the long Windows PATH. A process-local PATH containing Node, Windows, Git and Python resolved it. The handbook initially lacked marked. Running `npm ci --ignore-scripts --no-audit --no-fund` followed by `npm run docs:build` generated 18 articles. Commit `17ac0d2` normalizes CRLF input and includes the refreshed bilingual handbook. Repository validation and test discovery passed.

The first Chromium run passed 18/18 mocked workflows cases with a single worker and the Vite port changed to 16711. Arabic dark and English light captures at 360 px showed readable values, mirrored labels and the keyboard focus ring on Save draft. The matrix also exercised 768 and 1440 px, both themes and both locales, and confirmed that 12.7500 is invalid while 12.750 is valid. The shell’s simulated SignalR connection printed warnings. This run does not prove live delivery or screen-reader accessibility.

#### HTTP and PostgreSQL results

38 passed, 0 failed and 0 skipped in the combined integration run (4 min 11 s reported by the runner). The TRX contains 17 `WorkflowTests.Flow_` cases, eight other workflow cases, eight tenant-header override cases and five permission cache invalidation cases. The disposable fixtures used PostgreSQL 18.7 and RustFS 1.0.7.

- Concurrent drafts with equal OMR 12.750 payloads returned one ID. A change to 12.751 conflicted. Zero and 12.7500 were rejected. Corrections reject excess precision and preserve prior values for replay.
- A late member could neither see the old group task nor decide it. Concurrent approval and reasoned rejection produced one final decision. The suite exercised early finance, requester, foreign-unit and foreign-tenant denial, two-seat approval and rejection, duplicate votes, return for correction and resubmission from the first stage.
- A synthetic active version had its saved reviewer list removed to recreate the old JSON shape. The production Workflows initializer ran twice with a late member joining between calls. Request, revision, claim and complete decision history remained equal. After release, the late member received 403 while the original reviewer approved. The test covers a same-unit group. A role-only legacy path and foreign-unit remediation still require operator rehearsal on a restored copy.
- A delegate with independent unit scope but no original seat lost alert eligibility when the grantor lost membership. The same delivery path succeeded before that change and suppressed a new notification afterwards. The automatic scanner also skipped an ineligible claim. Deferred escalation and reminder events replayed after approval were suppressed. Separate checks covered expired and revoked coverage, grantor identity, stale claims, outbox rollback, duplicate concurrent scans and a 23-hour local day.
- 51 purchases submitted with descending due dates produced three eligible pages of 25, 25 and 1 in ascending order. Combined read time was 5,182 ms. Two concurrent scanner attempts and one replay took 9,798 ms combined. There were 51 unique reminder decisions and 51 still-pending requests. These are single-run elapsed times on a shared laptop. They do not measure sustained throughput or latency percentiles.

#### Live purchase and restart

Checkout `17ac0d2` used the same compiled server and client source as `6243319`. Windows, local Release API on 16710 and Vite on 16711. The disposable PostgreSQL, Valkey, RustFS and Mailpit services used random loopback ports. DbMigrator ran apply with seed and seed-demo before readiness returned 200. The probe used only synthetic demo tenants and sessions.

`node scripts/check-live-flow.mjs --keyboard-matrix` ran with the local dashboard origin substituted by the harness. All twelve combinations of Arabic and English, light and dark, and widths 360, 768 and 1440 passed. Each requester entered OMR 12.750 and 2031-04-03, selected a path and submitted with the keyboard. A separate reviewer approved. Reloading showed the expected version, reviewer and four persisted actions. The additional Arabic requester and English reviewer case passed, including the disabled rejection control before entering a reason.

Reproduce the restart probe on an isolated demo installation only. Use a new unit with three active members. Give the requester Request, the manager Approve and the finance reviewer approval authority in that unit. Keep all three in separate sessions. Use the following sequence.

1. Make manager and finance the two reviewers of a unanimous stage. Have the manager reject before any approval. Confirm rejection and removal from finance’s queue.
2. Publish a different path with manager then finance, with finance as escalation recipient for stage one. Post two concurrent copies of each draft with its own shared submission key and verify matching IDs. Submit one future-dated and one overdue purchase. Approve the future-dated purchase as manager.
3. Save and activate a finance-only version two in the same family. Stop the API process including Hangfire, preserve the data services, restart, check readiness and sign in again. Confirm the original request still uses version one. Complete it as finance. Create a purchase under version two and reject it as finance.
4. Wait for the recurring job to process the overdue purchase. Check persisted decisions and count notifications by action and distinct recipient for that request and tenant. Restart the API and scheduler again. Confirm the completed request has both reviewers and timestamps and no remaining tasks. Confirm the overdue request is still pending with one reminder and one escalation, then cancel it as requester.

All four steps passed. The process was stopped twice. The earlier version and both decisions survived, a new version-two purchase was rejected by the sole finance stage, and the first refusal in the unanimous stage ended its separate purchase. One scheduled reminder yielded two rows for distinct recipients. One escalation yielded one row for one supervisor. The second restart preserved one decision per threshold and the overdue request remained pending until cancellation.

During rapid navigation the server also logged two HTTP 500 errors from the shared tenant theme endpoint (`InvalidOperationException` while closing a connecting database connection), plus tenant resolution errors. The workflow assertions passed. These findings are reported separately to the shared infrastructure owner and require another check on the coordinated fix. No release approval is inferred.

#### Dashboard accessibility and recovery

A new disposable service set at `13f2395` ran the same Release binaries built from `6243319`. The only intervening changes were the handbook and browser tests. Two authenticated admin sessions read the Acme profile and opened the dashboard with Arabic RTL at 360 px and English LTR at 1440 px. Readiness was 200. The dashboard portion of `scripts/check-flow-accessibility.mjs` ran on port 16711 with one local browser. All twelve portal samples passed (Arabic/English, light/dark and 360/768/1440 px). Keyboard focus reached the subject field, moved back and returned visibly. The six axe rules covering color contrast, labels, button names, link names, select names and tabindex had no violations or incomplete checks. No horizontal overflow was detected. This check excluded the operator portal. Tajawal attribution and the SIL Open Font License remain in [the third-party notices](../THIRD-PARTY-NOTICES.md) and [the font license](../licenses/Tajawal-OFL.txt).

The final Chromium workflow run at `13f2395` passed 20/20 in one minute with one worker. Reproduce with `npx playwright test tests/workflows --workers=1` inside `clients/dashboard`. The local harness used a temporary config for port 16711. Two added tests held the response until the localized loading message appeared, returned 503, then activated Retry with Enter and verified an empty list and disabled form in each language. The mocked routes still emitted SignalR negotiation warnings. The non-mocked keyboard and scheduler results are recorded separately above.

## Theme lifetime review · 83e07ee

Rapid navigation in the related Flow application exposed two tenant-theme HTTP 500 responses while a pooled connection was still opening. Inspection found that the shared theme loader held a request-scoped context. A cache fill can continue after the initiating request disconnects. Tenant and default theme lookups now resolve an independent context per fill. Tenant-store queries without cancellation support finish before their scope is disposed. Cancellation is observed on both sides of that await.

At 83e07ee95a98db6e15f44d918efe23bf5b973794, dotnet build -c Release --no-restore -warnaserror -m:2 produced zero warnings and errors. The API binary contained the tested revision. Release test counts were Workflows.Tests 11 · Architecture.Tests 64 · Integration.Tests 45. Parsed the TRX files and required all selected tests to pass. HTTP and integration selection by class was WorkflowTests 17, TenantThemeTests 12, PermissionCacheInvalidationTests 5, TenantThemeCacheTests 1, TenantHeaderOverrideTests 8, SessionTenantIsolationTests 2. SharedThemeFillCompletesAfterRequestScopeDisposal delays both factories until the request has been disposed, then checks that both complete. Existing invalidation and tenant-header checks ran in the same selection.

Reproduction filter for Integration.Tests with dotnet test -c Release --no-build

    --filter "FullyQualifiedName~WorkflowTests.Flow_|FullyQualifiedName~TenantThemeCacheTests|FullyQualifiedName~TenantThemeTests|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests|FullyQualifiedName~SessionTenantIsolationTests"

These results supersede prior checks for this cache path only. They do not replace clean-system installation, independent-host recovery, assistive technology or required hosted checks.

The separate pre-fix review stack verify-flow-fa5e59e9 on Docker Desktop used all ten Linux Compose services. The first build command reached the harness timeout during the mail service build. BuildKit completed the images and an isolated compose up --no-build passed migration, readiness and both /config.json API base checks. This pre-fix exercise provides no clean native installation evidence.

## Populated recovery rehearsal · 83e07ee

Two actual browser sessions completed the live request with four persisted events. After that workflow, each session reloaded 12 times, starting the next reload after its tenant theme request was observed. Across login, application interaction and 24 reloads the listeners saw 16 theme responses including 16 HTTP 200, and no HTTP 5xx on any route. Both sessions also completed an authenticated theme lookup. This exercises the earlier failure with real requests in addition to the deterministic disposal regression.

Used isolated Windows Release binaries, PostgreSQL 18.7, Valkey and RustFS with synthetic data. Signed in, finalized a private file, checked its downloaded SHA-256 and denied metadata and download to another tenant. Stopped the writer, captured the database with pg_dump -Fc and read the object inventory. Restored the dump to a populated rehearsal copy before executing reverse SQL only on that copy. The reverse migration from 20261213112137_FlowCorrectionsAndDeadlines to 20261213111533_ProductFlowRecords changed or removed workflows.Decisions, workflows.Requests.

Used pg_restore --exit-on-error with a fresh empty target and a separate object store. Compared deterministic row SHA-256 values for all 72 application and infrastructure tables, 1145 rows including 338 audit entries. Manifest SHA-256 was 0c0f15c44efdb8892771bd465564aa089f34ac6178e8f165c09f4e99643de06b. All 1 object digests matched. Reapplied migrations and restarted with fresh Valkey. Owner read and digest passed again, both cross-tenant access attempts were denied. Stopping the restored database yielded 503 on readiness and 200 on liveness. The source snapshot was unchanged.

For rollback, suspend writes and jobs. Preserve the failed state and reconcile subsequent writes before reopening. Restore the matching binaries, databases and object versions to a fresh environment and compare row digests, audit history and permission checks. Do not run destructive reverse SQL on operational data. An independent recovery host is still required.

## Button contrast and focus at d2bcd6b

The default button inherited bright preset fills and a translucent focus ring. The shared component now limits background lightness and chroma while retaining the hue, uses white text and offsets the solid foreground outline by 3 px. This includes the admin signal alias.

Both clients built with npm run build. Both lint processes exited 0. The existing Fast Refresh warnings remain (dashboard 12, admin 8). With production CSS and classes read from the actual Button component, a Chromium keyboard fixture used Tab and checked focus-visible with a solid 3 px outline and 3 px gap on a card. Covered 6 dashboard accents in both themes and 7 admin accents in both themes for the default and signal variants. All 40 states passed. Minimum computed text contrast 5.78 to 1, modeled at 1.05 hover brightness 5.35 to 1 and focus outline against card 15.67 to 1. This focused fixture complements connected browser evidence. It does not certify every screen, custom palette or assistive technology.

## Restore comparison at 10300e5

2026-12-14 · Windows, Python 3.13, PostgreSQL 18.7 Alpine. Run `python -X utf8 scripts/test-flow-restore.py` from the repository root with the PostgreSQL image already cached. The harness uses one disposable container with no network, published ports or host mounts. It limits PostgreSQL to one CPU and 384 MB. The new [English](en/deployment.md) and [Arabic](ar/deployment.md) operator instructions use the same read-only SQL and comparator.

Ten checks passed. The fixture had seven small synthetic tables, including Arabic text, NULL, two identical purchase rows and a JSON audit payload. A custom-format pg_dump restored with pg_restore into a second database matched. Reversing physical row order still matched. The checker detected a tenant change in an audit row at equal count, nullability drift on an empty table and loss of one duplicate purchase. It refused an unpopulated source, a truncated file, one file used for both inputs and a missing Decisions table. A new source snapshot remained byte-for-byte identical.

The handbook rebuilt with 18 articles. Both `python scripts/validate-repository.py` and `python .github/scripts/check-product.py` passed. No application source changed or product HTTP suite was rerun in this tooling check. The small fixture does not exercise the full application schema, object storage, independent hosts, native installation or production scale. The separate populated application rehearsal at `83e07ee` remains the evidence for those same-host application and file checks.

## Conditional purchase review and signed delivery

Source `2e9bc72` plus the keyboard adjustment at `22d125e`. The unit suite used the implementation working tree before commit. Release build of `src/Tests/Workflows.Tests` with warnings as errors succeeded. All 20 cases passed. The new cases exercise amount boundaries, original stage indices, currency mismatch, invalid ranges and first-step conditions, operator host and address restrictions, tenant and unit isolation and an invalid retry budget. An in-process HTTP handler recomputed the request HMAC with a test-only random key. The response succeeded once, then the identical receipt on a fresh attempt failed. Neither test nor demo configuration used a live receiver.

At `22d125e`, targeted dashboard ESLint and `npm run build` passed. Chromium ran the production dashboard through Vite preview on loopback port 19321 with one worker and mocked HTTP routes. All 21 tests under `clients/dashboard/tests/workflows` passed, including the 12.750 and 50 simulation, invalidating the previous preview on edit, both locales, two themes and the requester layouts at 360, 768 and 1440 pixels. The first sandbox launch could not find Chromium. The repeat used the installed browser. The preview test checks the posted unsaved rules and rendered steps. Server-side rule evaluation is covered separately.

The bilingual handbook and search indexes rebuilt with `node scripts/build-docs.mjs`. Both `python scripts/validate-repository.py` and `python .github/scripts/check-product.py` passed. The operator procedure is in [English](en/deployment.md) and [Arabic](ar/deployment.md).

The optional connection handles one configured tenant, unit and endpoint per deployment. Replies authenticate delivery only. The receiver must enforce timestamp, nonce and idempotency rules described in the handbook. A live TLS handshake, remote receiver persistence and network failover remain unverified. Keep the connector off until an operator has verified these controls in the target environment.

### Follow-up on the dispatcher lease

The first HTTP run with the `a550021` test correction passed all 18 cases selected by `FullyQualifiedName~WorkflowTests.Flow_` (10 min 28 s reported). The 49.999 OMR and 50 OMR previews matched the executed review history. A non-manager could not preview, the generic draft route rejected the conditional path and finance could not decide before the manager. That run inserted a synthetic event to check the journal.

The shared dispatcher's default claim of 100 items could spend 500 seconds in consecutive five-second HTTP waits against a 300-second lease. At `42ffce8`, enabled bindings are fixed at startup and require one item per claim, at least 300 seconds of lease and inbox protection. No public-address restrictions were relaxed. Reviewers should account for lower shared throughput and keep deduplication in the receiver even under this bound.

The final Release unit suite with the additional retry tests passed 27/27. Two dispatcher tests used a substituted event bus returning the error from an actual rejected receipt in memory. With a two-attempt budget the first failure scheduled a retry and the second instructed the store to stop. A failed message never took the success path.

After the initial full build, targeted Release builds with `--no-dependencies --no-restore -warnaserror -m:2` rebuilt the changed workflow module and both hosts. Both `dotnet publish --no-build` outputs reported `1.1.0+42ffce8c1080bc0ebff4d2d948334f9466cbad21` for the host and workflow module DLLs. Unchanged dependencies used the preceding Release build. No migration was added.

The final `dotnet test src/Tests/Integration.Tests -c Release --no-build -m:2 --filter 'FullyQualifiedName~WorkflowTests.Flow_'` run passed 18/18 in 3 min 52 s reported. Test source in this evidence commit includes the indexer correction and two unit cases described above. A third 51 OMR purchase reached Finance through the HTTP API. The final approval ran the production command handler in an isolated reviewer scope with its own operator binding. The test read back the approving actor, matching tenant, unit, outcome and revision from the committed PostgreSQL records and verified the queued state over HTTP. The host-wide binding stayed disabled, so explicit dispatch failed without using a socket. Applying the failure transitions through the real store exposed the retry count, next attempt and terminal failure on the request. The integration test did not wait for a timed dispatcher wake-up. No external service was contacted.

## Preview endpoint naming correction

GitHub job `151331351946` reported 63 of 64 architecture tests passing. At `530c56e904917fec99a740a6de307ffef7818a31`, the endpoint class and mapping method use the accepted Get prefix. The public operation remains `PreviewPurchaseRoute` on `POST /api/v1/workflows/flow/preview` with the ManageDefinitions permission. No checks or tests changed.

On the local Windows host with `DOTNET_PROCESSOR_COUNT=2`, each project below built in sequence with `dotnet build <project> -c Release --no-restore --no-dependencies -m:2 -warnaserror` using existing Release dependencies. All three builds reported zero warnings and zero errors.

- `src/Modules/Workflows/Modules.Workflows`
- `src/Host/GhaylFlow.Api`
- `src/Tests/Architecture.Tests`

The workflow module in the test output reported ProductVersion `1.1.0+530c56e904917fec99a740a6de307ffef7818a31`. The command `dotnet test src/Tests/Architecture.Tests -c Release --no-build --no-restore -m:2 -warnaserror --logger "console;verbosity=normal"` passed 64/64 in 35.4445 seconds, including `EndpointConventionTests.Endpoint_Names_Should_Follow_Convention`. This targeted check did not rerun HTTP, deployment or hosted CI.
