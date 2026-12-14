# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/flow` → `clients/dashboard/src/pages/flow/page.tsx`
2. `GET /api/v1/workflows/flow` · `POST /api/v1/workflows/flow`
3. `src/Modules/Workflows/Modules.Workflows` → `WorkflowsDbContext` → PostgreSQL 18.7

مرّر معرّف الطلب في معامل الاستعلام requestId لقراءة سجل واحد وفق الصلاحيات.

## الصلاحيات والتخزين

`Permissions.Workflows.Request`

استخدم حساب مقدّم طلب يملك صلاحية سارية في الوحدة وحساب مراجع مستقل بصلاحية `Permissions.Workflows.Approve` ضمن مسار موافقات نشط.

يُحفظ السجل وطلب الموافقة ضمن معاملة واحدة بمرجع مقيّد بالمستأجر. يحدّد مفتاح الإرسال المسودة المقصودة، وتعيد المحاولة المطابقة المعرّف نفسه بينما يُرفض تغيير المحتوى بالمفتاح نفسه.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-flow/tree/codex/ghayl-experience/src/Modules/Workflows) · [التطوير](development.md)
