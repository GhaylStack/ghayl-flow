# غيل فلو

[English](README.md) · [GitHub](https://github.com/GhaylStack/ghayl-flow) · [Actions](https://github.com/GhaylStack/ghayl-flow/actions)

يستطيع مقدم الطلب رفع طلب شراء ومتابعة القرارات بالترتيب، ويطّلع المراجع على نسخة مسار الموافقة المستخدمة.

**نسخة تطوير خاصة** · أتمتة الإجراءات والموافقات · `/flow`

## التشغيل المحلي

استخدم نسخة المصدر المجهزة التي تتضمن الحل والترحيل. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/flow` · راجع المنفذ المخصص في Aspire.

استخدم حساب مقدّم طلب يملك صلاحية سارية في الوحدة وحساب مراجع مستقل بصلاحية `Permissions.Workflows.Approve` ضمن مسار موافقات نشط.

`Permissions.Workflows.Request`

## أول تجربة

اطلب شراءً بقيمة 12.750 ريال عُماني وتحقّق من اشتراط سبب للرفض وظهور القرار في السجل.

يبقى الطلب المتأخر مفتوحًا. المنطقة الزمنية الافتراضية للمرحلة هي Asia/Muscat. يُفحص شكل رمز العملة فقط ولا ينتج عن الموافقة أي دفع.

## الدليل

[مقدمة](docs/ar/introduction.md) · [التشغيل السريع](docs/ar/quickstart.md) · [دليل الاستخدام](docs/ar/product.md) · [المعمارية](docs/ar/architecture.md) · [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) · [النشر](docs/ar/deployment.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

لبناء الدليل المحلي استخدم `npm install --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.

## نسخة المراجعة

استخدم الفرع الخاص `codex/flow-release` وراجع [التقدم](PROGRESS.md) و[قائمة الإصدار](RELEASE-CHECKLIST.md) و[أدلة التحقق](docs/TEST-EVIDENCE.md). الترحيلان ضمن المصدر. استخدم بيانات تجريبية حتى اجتياز بوابات النشر.
