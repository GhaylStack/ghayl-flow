# Ghayl Flow · 2026-12-13

[دورة التحقق الثانية](docs/QA-CYCLE-2.md) توثق إصلاح الحجز والمهل والتباين. نقطة الاستئناف هي التحقق المستقل من النسخة المجمّعة بعد `943c18e`.

## نقطة الاستئناف

العمل على `codex/flow-release` فقط، انطلاقًا من `915ccdb`. [المسودة ٢](https://github.com/GhaylStack/ghayl-flow/pull/2) تستهدف `build/initial-foundation`. تبقى [المصفوفة](https://github.com/GhaylStack/ghayl-flow/pull/1) لدى المنسق. لم يحصل دمج أو نشر. لم يُغيّر إعداد الفوترة أو الخصوصية أو البوابات.

نُفذت الإضافات ونجح اختبار حي بحسابين. نجحت استعادة قاعدة تجريبية وتحقّقنا من فقدان الجاهزية وعودتها. بقي قبول ويندوز لأحدث نسخة، وتجربة تشغيل نظيفة بلا تعديلات محلية، واختبارات البوابات لدى المنسق. راجع [الأدلة](docs/TEST-EVIDENCE.md) و[القائمة](RELEASE-CHECKLIST.md).

## Review checkpoints

| Commit | Review focus |
| --- | --- |
| 5d8abee | 2,995 generated files, upstream notices, dashboard and module integration |
| 413f060 | Purchases, shared approval state, claims, notice controls and first migration |
| 1d0e896 | Second migration, correction snapshots, paged queue and per-tenant Hangfire scan |
| 425a2f4 | Requester exclusion, escalation read policy, revocation and duplicate alert regressions |
| 2120832 | Live smoke script, path filtering and notification translations |

Read the scope from `origin/codex/release-scope:FEATURE-MATRIX.md`. Do not regenerate the foundation over owned code. The marker and the checked-in migrations make preparation repeatable. The model requested in product.json is available in the model catalog with medium as default. This does not attest to the active session model.

## Resume on a fresh runner

```sh
git fetch origin codex/flow-release
git switch codex/flow-release
git pull --ff-only origin codex/flow-release
git rev-parse HEAD
python3 scripts/validate-repository.py
python3 .github/scripts/check-product.py
dotnet restore src/GhaylFlow.slnx
dotnet build src/GhaylFlow.slnx -c Release --no-restore -warnaserror
```

Continue with the exact test commands in the evidence file. On a clean Windows Docker host use `run-local.cmd`. On Linux use `bash run-local.sh`. Supply trusted network access inside Docker builds. Keep the signed package updates, pinned image digests and TLS checks intact. Verify `/health/ready`, run the live smoke in a disposable environment and attach results to the coordinator's review. Product CI must run against the candidate after runner allocation is available. No release or deployment is authorized by this checkpoint.


## Windows checkpoint · 567aa92

Release build, 11/11 unit, 64/64 architecture, 11/11 product HTTP and 106/106 additional HTTP tests passed. Chromium mocked suite, 14 passed. Connected login passed in both languages. See [test evidence](docs/TEST-EVIDENCE.md). Resume with clean Windows startup, data-preserving recovery, paired off-host recovery and remaining scope scenarios. Keep the draft open.

## Flow review checkpoint

Implementation `12df1e2` is ready for serialized verification. Follow [acceptance](docs/ACCEPTANCE.md). Next run the Release solution build with warnings as errors, Workflows.Tests, Architecture.Tests and integration filter `FullyQualifiedName~Tests.Workflows.` including the product filter. Verify both clients, regenerate the handbook, and run the disposable purchase, restart and keyboard journeys. Keep existing historical evidence separate. No new pass claimed.
