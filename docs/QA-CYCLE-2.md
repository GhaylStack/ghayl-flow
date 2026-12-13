# Ghayl Flow · دورة التحقق الثانية · 2026-12-13

بدأت الدورة من `f85390a` في [المسودة ٢](https://github.com/GhaylStack/ghayl-flow/pull/2). نجح على لينكس بناء الخادم و١٠ اختبارات وحدة و٢٠ اختبار تكامل. كشف الاختبار أن انتهاء عضوية المراجع كان يبقي الحجز ظاهراً، وأن تكرار منتصف الليل كان يؤخر التذكير ساعة في هافانا. بعد الإصلاح يستطيع المراجع المؤهل الحجز فوراً ويبدأ الموعد عند أول لحظة صالحة محلياً.

اجتازت الواجهتان ٢٤ حالة لفحص التباين والتركيز، واكتملت ١٢ رحلة طلب بلوحة المفاتيح. شغّل المتصفح الواجهات المعدلة مع خادم بداية الدورة. اختُبر الخادم المعدل بصورة منفصلة. يظل التحقق على ويندوز خاصاً بالنسخة `413f060` وحدها. يلزم التحقق المستقل من النسخة المجمّعة قبل الإصدار.

## Revision boundary

Private branch `codex/flow-release`, base `build/initial-foundation`. Started at `f85390a0d7bae95291d17ed8ae0ec21fb7c078d6`. Reviewed [scope PR #1](https://github.com/GhaylStack/ghayl-flow/pull/1) at `3e5aab08941aa684f0f55941d01a224f06e9fa2a`. [Prior evidence](TEST-EVIDENCE.md) covers generation, migrations, recovery, session and file suites. No new Windows run. The reviewer's 5/5 unit and 5/5 HTTP results with SDK 11.0.101, PostgreSQL 18.7 and RustFS 1.0.7 apply only to `413f060`.

- Server, tests, client code and accessibility script at `ac735651026aaffe0dec079483e19725d2457c3d`. The next commit adds only keyboard test scripts.
- Keyboard scripts match `943c18e4d241ced6913cfc9c178282429e5a1cb9`. Compared the changed scripts and clients byte for byte with the running workspace. Browser runs used the already running Aspire API from `f85390a` with local resource image wiring. Server regression tests ran against the changed server in Testcontainers.

## Server results

Linux, .NET 11.0.101, Docker PostgreSQL 18.7 and RustFS 1.0.7. Commands from the repository root after restore.

```sh
dotnet build src/Tests/Integration.Tests -c Release --no-restore -warnaserror
dotnet test src/Tests/Workflows.Tests -c Release --no-restore
dotnet test src/Tests/Integration.Tests -c Release --no-build --filter 'FullyQualifiedName~Tests.Workflows.'
```

| Check | Observed |
| --- | --- |
| Integration Release build | 0 warnings, 0 errors, 42.41 s |
| Workflows.Tests | 10 passed, 0 failed, 0 skipped, 207 ms |
| Workflow integration | 20 passed, 0 failed, 0 skipped, 38 s |

These are runner durations. No throughput or percentile benchmark was performed.

- Before the fixes the new Havana November test failed at 05:00 UTC instead of 04:00. The membership test returned a stale holder. The final runs include both regressions.
- Simultaneous claims yielded one winner. Both explicit release and ending membership let another reviewer proceed. The former member received 403 on approval and 404 on detail. An approve/reject race persisted one terminal decision and returned one conflict. The existing suite also covered delegation expiry, revocation, removed role, moved unit, self-approval, tenant isolation, supervisor read access, duplicate notices and two distinct votes.
- Current eligibility controls the effective claim in reads and writes. Ending membership does not delete the historical claim or append a fabricated release. If eligibility returns before expiry and no replacement has claimed, the original lease can be effective again.
- Havana covers skipped and repeated midnight. A controlled scanner clock crossed New York midnight on 9 March 2031 at 05:00 UTC and the next midnight at 04:00 UTC. An injected failure after enqueue left no notice or revision change. Concurrent retries produced one reviewer reminder and one supervisor escalation. Approval ended notices. This exercised fresh service scopes, without restarting the scheduler process.

## Browser results

Node 26.14.0, Chromium, axe-core 4.14.1. Use a disposable local demo stack with a trusted development certificate. The cloud runner used a temporary external Playwright launcher pinned to the local certificate public key. No certificate settings were committed. Local equivalent with a trusted certificate follows.

```sh
bash run-local.sh
# In another terminal after readiness
node scripts/check-flow-accessibility.mjs
node scripts/check-live-flow.mjs --keyboard-matrix
for app in admin dashboard; do
  npm run build --prefix clients/$app
  npm run lint --prefix clients/$app
done
```

- Both clients built. ESLint reported zero errors, 8 admin warnings and 12 dashboard warnings.
- 24/24 checks passed across the admin landing page and purchase page, Arabic RTL and English LTR, light and dark, widths 360, 768 and 1440 px. Tab, Shift+Tab and return focus reached the tenant link or subject field. No horizontal overflow. Zero violations or incomplete results for color contrast, labels, button names, link names, select names and tabindex. Earlier readings included 3.24:1 on the dark chat counter and 3.08:1 on the light sidebar caption. Changes cover the shared navigation, initials, counter, warning statistic and admin link focus.
- 12/12 two-session keyboard journeys passed across the same language, theme and width combinations. Login and API fixtures prepared accounts, grants and a definition. Direct navigation opened the pages. Keyboard input selected the definition, entered fields, saved, submitted and approved. Reload confirmed the four persisted actions and reviewer identity. The original mixed-language smoke journey also passed once.
- The checks sample key controls and pages. Full screen-reader coverage, visual focus quality throughout the application, a scheduler process restart at threshold, sustained queue load and a clean integrated run on stock Linux and Windows remain open. The coordinator owns Windows, independent checks and release gates. No CI override, merge or publication.
