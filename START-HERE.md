# Ghayl Flow · غيل فلو

[جرّب في المتصفّح](https://ghaylstack.github.io/ghayl-flow/#case) · [Try in browser](https://ghaylstack.github.io/ghayl-flow/index.en.html#case) · [المصدر · Source ZIP](https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip) · [SHA-256](https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip.sha256) · [2026.12](https://github.com/GhaylStack/ghayl-flow/releases/tag/source-2026.12)

نفّذ أحد الأوامر التالية في مجلد التنزيل، ثم قارن الناتج بمحتوى [ملف التحقق](https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip.sha256) قبل فكّ الضغط. توقّف إذا اختلفت البصمة.

Run one command in the download folder. Compare its output with the [checksum file](https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip.sha256) before extracting. Stop if the hashes differ.

**PowerShell**

~~~powershell
(Get-FileHash -Algorithm SHA256 .\ghayl-flow-2026.12-source.zip).Hash.ToLowerInvariant()
~~~

**Linux** · `sha256sum ghayl-flow-2026.12-source.zip`

**macOS** · `shasum -a 256 ghayl-flow-2026.12-source.zip`

**SHA-256**

~~~text
6f8237072d318a96b639ec3c439b65bfec069e75c14a3912fff66a643e3488da
~~~

## العربية

[تجديد عقد الصيانة](https://ghaylstack.github.io/ghayl-flow/#case) · [التشغيل المحلي](https://ghaylstack.github.io/ghayl-flow/#start)

1. للتجربة دون اتصال، فكّ الملف وافتح `site/index.html`. يعمل المثال ببيانات تجريبية دون حساب. يعكس الدليل المضمّن في الملف نسخة الإصدار. يتوفّر [المثال الأحدث](https://ghaylstack.github.io/ghayl-flow/#case) على الموقع.
2. لتشغيل التطبيق كاملًا، جهّز Docker بحاويات لينكس و‎.NET SDK 11.0.101 وNode.js 26.14.0 في بيئة تطوير منفصلة. راجع [دليل التشغيل](docs/ar/quickstart.md) قبل البدء.
3. بعد تشغيل الخدمات، افتح لوحة المؤسسة من Aspire وسجّل الدخول بحساب تجريبي ثم انتقل إلى `/flow`. راجع [الدليل](docs/ar/product.md) و[القيود](docs/ar/known-limitations.md).

نجحت الفحوص السبعة في بيئات معزولة. يلزم اختبار بيئة النشر الفعلية. [اختبارات التطبيق](https://github.com/GhaylStack/ghayl-flow/actions/runs/49370322250) · [النشر والاستعادة](https://github.com/GhaylStack/ghayl-flow/actions/runs/49370322237)

## English

[Maintenance renewal](https://ghaylstack.github.io/ghayl-flow/index.en.html#case) · [Local setup](https://ghaylstack.github.io/ghayl-flow/index.en.html#start)

1. For an offline sample, extract the ZIP and open `site/index.en.html`. No account needed. The bundled guide reflects the release. The [newer scenario](https://ghaylstack.github.io/ghayl-flow/index.en.html#case) is available online.
2. For the full development build, prepare Docker with Linux containers, .NET SDK 11.0.101 and Node.js 26.14.0 in an isolated workspace. Follow the [setup instructions](docs/en/quickstart.md).
3. Open Dashboard from Aspire, sign in with a test account and open `/flow`. Check the [user guide](docs/en/product.md) and [limitations](docs/en/known-limitations.md).

Seven isolated checks passed. Verify your deployment environment separately. [Application tests](https://github.com/GhaylStack/ghayl-flow/actions/runs/49370322250) · [Deployment and recovery](https://github.com/GhaylStack/ghayl-flow/actions/runs/49370322237)

[Security](SECURITY.md) · [License](LICENSE) · [Notice](NOTICE) · [Attributions](THIRD-PARTY-NOTICES.md)
