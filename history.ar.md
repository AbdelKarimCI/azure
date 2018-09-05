# تاريخ المستودع

هذا الملف يلخص ابرز المحطات لمشروع `azure`.

## 2018-09-04 | HEAD

### الترقية الى ‎.NET Core 2.1‎ وخدمات Azure لسنة 2018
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

