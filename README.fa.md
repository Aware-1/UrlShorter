# سرویس کوتاه‌کننده لینک ShorterUrl

این پروژه یک وب‌سرویس مینیمال بر پایه .NET 9 است که آدرس‌های اینترنتی را کوتاه می‌کند، امکان تعیین تاریخ انقضا یا TTL دارد و اطلاعات را در پایگاه داده SQL Server نگه می‌دارد تا بعد از راه‌اندازی مجدد سرور نیز باقی بمانند.

## پیش‌نیازها

- نصب .NET 9 SDK (نسخه پیش‌نمایش)
- دسترسی به یک سرور SQL Server (LocalDB، نسخه Developer یا Azure SQL)

## پیکربندی اتصال به پایگاه داده

در فایل `src/ShorterUrl.Api/appsettings.json` یک Connection String پیش‌فرض برای LocalDB قرار داده شده است. برای محیط‌های دیگر مقدار زیر را با اطلاعات سرور خود جایگزین کنید:

```pwsh
$env:ConnectionStrings__ShorterUrl = "Server=.;Database=ShorterUrl;User Id=<user>;Password=<pass>;TrustServerCertificate=True;"
```

برنامه هنگام اجرا مایگریشن‌ها را به صورت خودکار اعمال می‌کند، اما می‌توانید دستی هم این کار را انجام دهید:

```pwsh
cd g:\Project\ShorterUrl
pwsh -NoLogo -Command "dotnet ef database update --project src/ShorterUrl.Api/ShorterUrl.Api.csproj"
```

## نحوه اجرا

```pwsh
cd g:\Project\ShorterUrl
pwsh -NoLogo -Command "dotnet build src/ShorterUrl.sln"
pwsh -NoLogo -Command "dotnet run --project src/ShorterUrl.Api/ShorterUrl.Api.csproj"
```

یا از میانبر VS Code استفاده کنید: `Terminal → Run Task → run api`.

به صورت پیش‌فرض سرویس روی آدرس‌های زیر بالا می‌آید:

- http://localhost:5000
- https://localhost:5001

در محیط توسعه (Development) رابط Swagger در آدرس ریشه (`/`) در دسترس است و می‌توانید تمام متدها را در مرورگر تست کنید.

## تست با Postman

فایل `postman-create-short-url.json` را در Postman ایمپورت کنید. این کالکشن چهار درخواست آماده دارد:

1. ایجاد لینک کوتاه (POST)
2. دریافت جزییات لینک (GET)
3. غیرفعال کردن لینک (DELETE)
4. ریدایرکت به لینک اصلی (GET)

بعد از اجرای درخواست ایجاد، مقدار `sampleCode` را با کدی که در پاسخ می‌گیرید جایگزین کنید.

برای راحتی، در اولین اجرای سرویس (فقط در Development) اگر جدول خالی باشد یک رکورد نمونه با کد `sample-code` ایجاد می‌شود تا بتوانید سریعاً درخواست‌های GET/DELETE/Redirect را امتحان کنید.

## مستندات API

### ۱. ایجاد لینک کوتاه
- **آدرس**: `POST /api/short-urls`
- **کاربرد**: ثبت یک آدرس جدید و دریافت کد کوتاه.
- **بدنه نمونه**:

  ```json
  {
    "url": "https://example.com/articles/123",
    "ttlHours": 48,
    "expiresAt": "2025-12-31T23:59:59",
    "customCode": "my-custom-code"
  }
  ```
- **ورودی‌ها**:
  - `url` (الزامی): آدرس کامل با پروتکل http/https.
  - `ttlHours` (اختیاری): مدت زمان اعتبار بر حسب ساعت (>0). در صورت عدم ارسال، پیش‌فرض ۲۴ ساعت است.
  - `expiresAt` (اختیاری): تاریخ انقضا بر اساس زمان محلی سرور؛ اگر به صورت UTC ارسال شود به وقت محلی تبدیل خواهد شد و کمترین مقدار بین TTL و این زمان اعمال می‌شود.
  - `customCode` (اختیاری): کد دلخواه با الگوی `^[A-Za-z0-9_-]{4,32}$`.
- **پاسخ موفق** (`201 Created`): شامل `code`, `shortUrl`, `originalUrl`, `createdAt`, `expiresAt`, `isExpired`.
- **خطاهای رایج**: `400 Bad Request` برای خطای اعتبارسنجی، `409 Conflict` برای کد تکراری.

### ۲. دریافت اطلاعات لینک
- **آدرس**: `GET /api/short-urls/{code}?includeExpired=false`
- **کاربرد**: مشاهده مقصد، تاریخ ایجاد و وضعیت انقضا.
- **خروجی**: همان ساختار پاسخ ایجاد.
- **وضعیت‌ها**: `200 OK`, `404 Not Found`, `410 Gone` (وقتی منقضی شده ولی includeExpired=false است).

### ۳. غیرفعال کردن لینک
- **آدرس**: `DELETE /api/short-urls/{code}`
- **کاربرد**: خاتمه دادن فوری به اعتبار لینک (عملیات idempotent).
- **وضعیت‌ها**: `204 No Content` در صورت موفقیت، `404 Not Found` اگر لینک وجود نداشته باشد.

### ۴. ریدایرکت به آدرس اصلی
- **آدرس**: `GET /r/{code}`
- **کاربرد**: هدایت کاربر به مقصد اصلی.
- **وضعیت‌ها**: `302 Found`، `404 Not Found`, `410 Gone` برای لینک منقضی.

## اجرای تست‌های واحد

```pwsh
pwsh -NoLogo -Command "dotnet test src/ShorterUrl.sln"
```

تست‌ها سناریوهای مهمی مثل تولید کد، تشخیص کد تکراری، مدیریت انقضا و غیرفعال‌سازی را پوشش می‌دهند.

## نکات عیب‌یابی

- اگر برای یک URL تکراری درخواست ارسال کنید، سرویس همان کد فعال قبلی را برمی‌گرداند و در صورت درخواست طول عمر بیشتر، تاریخ انقضا را به‌روز می‌کند.
- تمام داده‌ها در SQL Server ذخیره می‌شوند؛ بنابراین با ریستارت سرویس یا پاک شدن کش، اطلاعات از بین نمی‌رود.
- اگر اتصال به پایگاه داده برقرار نشد، مقدار Connection String را بررسی کرده و در صورت نیاز گزینه `TrustServerCertificate=True` را اضافه کنید.
