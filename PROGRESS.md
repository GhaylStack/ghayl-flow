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

الفرع الخاص `codex/flow-release` دون دمج أو نشر. عند `6243319` نجح بناء Release بلا تحذيرات، واختبارات الوحدات ١١/١١ والمعمارية ٦٤/٦٤ والتكامل ٣٨/٣٨. بقي حجز طلب قديم وسجله بعد تطبيق تهيئة الترقية مرتين. استغرق عرض ٥١ طلبًا في ثلاث صفحات ٥١٨٢ مللي ثانية وثلاث جولات للمجدول ٩٧٩٨ مللي ثانية. هذا قياس واحد على الجهاز المشترك.

عند `17ac0d2` نجحت ١٢ رحلة شراء بلوحة المفاتيح، وتجربة مستقلة بثلاث جلسات وإعادتين لتشغيل الخادم والمجدول. بقي الإصدار الأصلي محفوظًا مع قراري المدير والمالية. سجّل الخادم تذكيرًا واحدًا لمستلمين مختلفين وتصعيدًا واحدًا للمشرف دون موافقة تلقائية. راجع [معايير القبول](docs/ACCEPTANCE.md) و[التفاصيل](docs/TEST-EVIDENCE.md#live-purchase-and-restart).

Next verify shared tenant-theme changes during rapid navigation, inspect logs and repeat clean-host installation and independent restore with the coordinator. Keep the original application and backup paired. Existing group rosters are frozen once during upgrade. Resolve unstaffed and cross-unit legacy versions before cutover.

عند `13f2395` نجحت ٢٠ حالة متصفح بالمحاكاة و١٢ عينة إتاحة حية في بوابة المؤسسة. بقيت بوابة F09 الخاصة بالتركيب والاستعادة المستقلة مفتوحة، وكذلك إعادة التحقق من أخطاء مظهر المستأجر بعد الإصلاح المشترك.

## Theme lifetime review · 83e07ee

Workflows.Tests 11 · Architecture.Tests 64 · Integration.Tests 45. Verified both theme loaders after request disposal and checked tenant boundaries. See [test evidence](docs/TEST-EVIDENCE.md) for reproduction. Keep the remaining operational gates open.

## Paired recovery at 83e07ee

Two actual browser sessions completed the live request with four persisted events. After that workflow, each session reloaded 12 times, starting the next reload after its tenant theme request was observed. Across login, application interaction and 24 reloads the listeners saw 16 theme responses including 16 HTTP 200, and no HTTP 5xx on any route. Both sessions also completed an authenticated theme lookup. This exercises the earlier failure with real requests in addition to the deterministic disposal regression.

72 tables and 1 private objects matched on the same host. See [rollback impact](docs/TEST-EVIDENCE.md). Next verify independent-host recovery and hosted checks at the final commit.

## Primary button accessibility · d2bcd6b

Rebuilt both clients after the contrast correction. The focused 40-state Chromium check passed. [Evidence](docs/TEST-EVIDENCE.md)

## التحقق من الاستعادة · 2026-12-14

نجحت عشر حالات للمقارنة عند `10300e5`، منها كشف تغيير المستأجر في سجل التدقيق دون تغيّر عدد الصفوف. استُخدمت قاعدتان في حاوية PostgreSQL واحدة. تبقى F09 مفتوحة حتى تجربة التثبيت على أنظمة نظيفة والاستعادة على مضيف مستقل مع التحقق من الملفات والصلاحيات. [دليل التشغيل](docs/ar/deployment.md) · [أدلة التحقق](docs/TEST-EVIDENCE.md#restore-comparison-at-10300e5)
