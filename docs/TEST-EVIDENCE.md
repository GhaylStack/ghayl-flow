# Ghayl Flow verification record

[Actions](https://github.com/GhaylStack/ghayl-flow/actions) · [English procedure](en/testing.md) · [إجراءات التحقق](ar/testing.md)

This file lists the evidence required for a candidate commit. No CI outcome is asserted here. Check the run for that exact commit and record failed or skipped jobs separately.

لا يثبت وجود أوامر الاختبار نجاحها. طابق معرّف النسخة مع تشغيل GitHub Actions وأرفق النتائج الفعلية وسجّل أي إخفاق أو تخطٍّ.

| Check | Evidence to retain |
| --- | --- |
| Foundation | Pinned commit `8de49efb83121816f5842628946ce6a6096fc94b`, prepared solution and reviewed `ProductFlowRecords` migration |
| Domain | Release build, architecture report and `Workflows.Tests` results |
| Persistence | Docker-backed integration report with `FullyQualifiedName~WorkflowTests.Flow_` and tenant isolation results |
| Browser | Chromium report and screenshots for `tests/workflows/flow.spec.ts`. HTTP is mocked. |
| Deployment | PostgreSQL upgrade, restart, second migration and backup restoration with synthetic records |

## Live acceptance

Request a purchase of OMR 12.750. Confirm a reviewer must explain a rejection and that the decision appears in history.

اطلب شراءً بقيمة 12.750 ريال عُماني وتحقّق من اشتراط سبب للرفض وظهور القرار في السجل.

```sh
dotnet build src/GhaylFlow.slnx -c Release -warnaserror
dotnet test src/Tests/Workflows.Tests/Workflows.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~WorkflowTests.Flow_"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/workflows/flow.spec.ts
```
