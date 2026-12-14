# الاختبارات

نفّذ الفحوص على نسخة مصدر واحدة مع تشغيل Docker لاختبارات التكامل.

## الفحوص المحددة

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
npm run test:e2e -- --project=chromium tests/workflows/
```

يُنفذ الأمران الأخيران داخل مجلد لوحة المؤسسة. تحاكي اختبارات Playwright استجابات الخادم. للتحقق من الحفظ الفعلي شغّل اختبارات التكامل وكرّر الخطوات في [التطبيق المحلي](quickstart.md).

## فحص الترحيل إلى قاعدة جديدة

اتبع دليل `src/Host/GhaylFlow.DbMigrator/README.md` واستخدم قاعدة مؤقتة فارغة وبيانات دخول خاصة بالاختبار. قبل تشغيل واجهة الخدمة شغّل أداة الترحيل بالخيار `apply --seed` ثم أعد التشغيل على قاعدة الاختبار نفسها. يُفترض أن تنجح المحاولتان دون خادم ويب أو مجلد للصور الشخصية أو مخزن للكائنات. تجنّب تدوين سلاسل الاتصال وكلمات المرور في التقرير.

عند ترحيل خطوات المجموعات القديمة، تستعلم الأداة عن معرّفات المستخدمين النشطين داخل المؤسسة. تتحقّق من شروط الوحدة والدور قبل تثبيت قائمة المراجعين المؤهلين. تشمل اختبارات HTTP السابقة التحقق من تبعيات أداة الترحيل ومن بقاء المهمة لدى من تسلّمها واستبعاد من انضمّ إلى المجموعة لاحقًا.

## القبول اليدوي

1. اطلب شراءً بقيمة 12.750 ريال عُماني وتحقّق من اشتراط سبب للرفض وظهور القرار في السجل.
2. سجّل الدخول بمستأجر آخر وتأكد من تعذر قراءة السجل الأول. كرّر الكتابة دون الصلاحية اللازمة وتحقق من الرفض.
3. أعد التحميل بعد إعادة تشغيل الخادم. اختبر اتجاه العربية والإنجليزية والمظهرين وعرض الهاتف ومؤشر التركيز بلوحة المفاتيح.

وثّق معرّف النسخة ورابط التشغيل والنتائج والفحوص المتجاوزة. يعرض الدليل أوامر الاختبار والسلوك المتوقع. تحقّق من النتائج في [GitHub Actions](https://github.com/GhaylStack/ghayl-flow/actions).

## جلستان حيتان في المتصفح

بعد تثبيت Chromium شغّل `node scripts/check-live-flow.mjs` من جذر المستودع على بيئة Aspire محلية مؤقتة ببيانات تجريبية وشهادة تطوير موثوقة. ينشئ الفحص وحدة وصلاحية ومسارًا وطلبًا تجريبيًا في Acme. يستخدم عميل اللوحة للإعداد ثم جلستين منفصلتين للتقديم بالعربية، ويتحقق من منع الرفض بلا سبب، ثم يعتمد بالإنجليزية ويعيد تحميل السجل العربي. توقّع أربعة أحداث. لا تشغّله على بيانات العمل.
