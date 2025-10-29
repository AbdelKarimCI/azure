# تاريخ المستودع

هذا المستند يلخص المحطات الرئيسية لحل `azure` ليسهل تتبع التحديثات.

## 2025-10-28 | HEAD

### Azure Functions مع .NET 8 معزول وحزم Track 2
- ترقية مشروع `Facturation.Worker` إلى Azure Functions v4 بالوضع المعزول (.NET 8) مع نقطة دخول `Program.cs` والاستغناء عن `FunctionsStartup`.
- استبدال مكتبات Azure القديمة بحزم Track 2 (`Azure.Storage.Blobs`, `Azure.Storage.Queues`, `Azure.Messaging.ServiceBus`) مع الحفاظ على تهيئة الموارد المشتركة عبر `IAzureInitializable`.
- إضافة واجهة `IFactureProvider` وإطلاق مشروع الاختبارات `Facturation.Worker.IntegrationTests` للتحقق من رحلة الرسالة (طابور -> بحث -> تدقيق -> أحداث).
- إنشاء سير عمل GitHub Actions يستهدف .NET 8 لتنفيذ restore/build/test وإرفاق ملفات TRX.

## 2020-02-06 | 03d9c6b

### ترقية Azure Functions 3.0 (NET Core 3.1) ومواءمة مسار DevOps
- تحويل العامل `BackgroundService` إلى تطبيق Azure Functions v3 بمشغل قائمة انتظار مع الحفاظ على منطق الأعمال (فهرسة Azure Search، تدقيق Cosmos، النشر عبر Service Bus وEvent Grid) وإعادة توصيل الاعتماد على DI.
- إضافة ملفات Functions (`host.json`, `local.settings.json`) وتفعيل القيم الافتراضية لـ `AzureWebJobsStorage` و`FacturationQueueName` إضافة إلى تهيئة موارد Azure المشتركة عبر `IAzureInitializable`.
- تحديث الحاويات، مخطط Helm وخط Azure DevOps (تثبيت .NET Core SDK 3.1.101، نشر حزمة Functions، استخدام صورة `mcr.microsoft.com/azure-functions/dotnet:3.0`).

## 2018-09-25 | 7c86c62

### Azure DevOps، الحاويات وAKS
- إضافة ملفات Docker متعددة المراحل (`deploy/docker`) ومخطط Helm (`deploy/helm/facturation`) لنشر التطبيق على Azure Kubernetes Service.
- تقديم خط أنابيب Azure DevOps YAML (`azure-pipelines.yml`) يتضمن الاستعادة/البناء/الاختبارات، نشر القطع، بناء/دفع صور Docker إلى ACR و `helm upgrade`.
- تحديث الوثائق (README، architecture) لشرح Azure DevOps (Repos، Boards، Pipelines، Artifacts)، حوكمة CI/CD وتشغيل الحاويات.

## 2018-09-04 | 4b1f23c

### الترقية الى .NET Core 2.1 وخدمات Azure لسنة 2018
- تحويل المشاريع الى `netcoreapp2.1` / `netstandard2.0` (واجهات، عامل، طبقة النطاق، البيانات، البنية التحتية) مع EF Core 2.1.
- اعتماد حزمة Azure SDK الحديثة: عميل `Microsoft.Azure.ServiceBus`، ناشر Event Grid، Azure Search SDK 5.x، Key Vault بالهوية المدارة، Storage 9.x، StackExchange.Redis 2.x.
- سجل تدقيق اختياري في Cosmos DB عبر `CosmosAuditWriter` وتوحيد الاحداث باستخدام `CompositeEventPublisher` (Service Bus + Event Grid).
- واجهة ASP.NET Core 2.1 مع health checks، ضغط الاستجابة، Application Insights، مصادقة Azure AD وتسجيل الى Cosmos.
- العامل اعيد كتابته كخدمة خلفية `BackgroundService` تعتمد .NET Generic Host وتستهلك Azure Storage Queue عبر DI ذات مدى محدود.

## 2016-12-01 | 1e49d0a

### اول اصدار على ASP.NET Core 1.1
- انشاء الحل متعدد المشاريع (النطاق، بيانات EF Core، البنية التحتية، واجهة الويب، عامل الكونسول).
- توفير CRUD للفوترة (العملاء، المنتجات، الفواتير، التفاصيل) بواسطة ASP.NET Core 1.1 مع Storage Queue/WebJobs.
- تهيئة موارد Azure من خلال `appsettings.json` (SQL، Storage، Service Bus) وفاكتوري للمستودعات EF Core 1.1.
