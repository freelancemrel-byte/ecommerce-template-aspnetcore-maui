# 🛒 E-Commerce Template — ASP.NET Core 10 + .NET MAUI 10

WordPress jaisa quick store setup, lekin poora .NET stack:
**ASP.NET Core 10 Web API** (backend) + **.NET MAUI** app (Android / iOS / Windows / Mac)
+ shared **Shop.Core** (entities + DTOs).

## Features
- **🚀 5-minute store setup wizard** — pehli baar app kholo: store name, theme, brand color,
  shipping, admin account, demo products — bas, store taiyaar (WordPress style)
- **🛍️ Product listing** — search, category filter, featured, sorting, pagination, reviews/ratings
- **🛒 Cart & checkout** — coupon codes (WELCOME10), tax, shipping fee, free-shipping threshold,
  COD / Online payment option, stock check + automatic stock deduction
- **📦 Order handling** — Pending → Confirmed → Packed → Shipped → Out for Delivery → Delivered,
  cancel par stock wapas, courier + tracking ID
- **🚚 Order tracking** — customer ko poori timeline dikhti hai
- **🖨️ Printing** — invoice (print/PDF) aur shipping label, store branding ke saath
- **📊 Reporting** — sales summary, top products, last-7-days sales, low-stock alert,
  orders CSV export, customer list
- **🛠️ Admin panel** (app ke andar) — orders manage, status advance, product add, report
- **🎨 Store customization** — naam, logo, color, theme, currency, tax, shipping, banners,
  WhatsApp support number — sab settings se, bina code chhuye
- **🔐 Auth** — JWT login/register, Admin/Customer roles, PBKDF2 password hashing

## Quick Start
### 1) API chalao
```bash
cd src/Shop.Api
dotnet run            # http://localhost:5000  (Swagger: /swagger)
```
Database SQLite hai — zero setup, `shop.db` automatic banegi.
SQL Server chahiye toh `appsettings.json` mein `"DatabaseProvider": "SqlServer"` karo.

### 2) MAUI app chalao
```bash
dotnet workload install maui
cd src/Shop.App
dotnet build -t:Run -f net10.0-android
```
App pehli baar khulte hi **Setup Wizard** aayega — store bharo, demo data on rakho,
admin banao. Store taiyaar!

> API URL: `Services/ApiService.cs` mein `BaseUrl` hai. Android emulator ke liye
> `http://10.0.2.2:5000` pehle se set hai. Asli phone/server ke liye apna IP/domain daalo.

### Docker se API deploy
```bash
docker compose up -d --build   # API http://localhost:5000 par
```

## Project structure
```
src/Shop.Core/    Entities + DTOs (API aur App dono share karte hain)
src/Shop.Api/     ASP.NET Core 10 API — Controllers: Store, Auth, Products, Orders, Reports
src/Shop.App/     .NET MAUI app — Home, Shop, Cart, Checkout, Orders, Account, Setup, Admin
```

## API endpoints (main)
| Kaam | Endpoint |
|---|---|
| Store setup/status | `POST /api/store/setup`, `GET /api/store/status` |
| Products | `GET /api/products?search=&categoryId=&featured=` |
| Checkout | `POST /api/orders/checkout` |
| My orders / tracking | `GET /api/orders/my` |
| Order status (admin) | `PATCH /api/orders/{id}/status` |
| Invoice print | `GET /api/orders/{id}/invoice` |
| Shipping label | `GET /api/orders/{id}/label` |
| Sales report | `GET /api/reports/sales`, `GET /api/reports/orders.csv` |

## Production checklist
- [ ] `appsettings.json` / env mein `Jwt:Key` lamba random secret rakho
- [ ] HTTPS lagao (reverse proxy / hosting), app mein `BaseUrl` https karo
- [ ] `EnsureCreated` ki jagah EF Core Migrations use karo
- [x] Online payment: Razorpay + Stripe joda hua hai (neeche dekho)
- [ ] Product images ke liye S3/Azure Blob + ImageUrl field ready hai

## 💳 Payment Gateway setup (Razorpay + Stripe)
Dono gateway jude hue hain — sirf keys daalni hain `src/Shop.Api/appsettings.json` mein:
```json
"Payments": {
  "Razorpay": { "KeyId": "rzp_test_XXXX", "KeySecret": "XXXX" },
  "Stripe":   { "SecretKey": "sk_test_XXXX", "WebhookSecret": "whsec_XXXX" }
}
```
- **Razorpay** (UPI/cards, India): razorpay.com par account banao, test keys daalo.
  App checkout mein "Razorpay" chune par checkout page khulta hai, payment ke baad
  signature verify hokar order automatic Paid ho jata hai.
- **Stripe** (international cards): stripe.com se secret key daalo. Stripe dashboard mein
  webhook URL `https://aapka-domain/api/payments/stripe/webhook` add karo aur webhook
  secret daalo — payment confirm hote hi order Paid ho jayega.
- Test mode mein Razorpay test UPI/card aur Stripe test card `4242 4242 4242 4242` chalta hai.
- Live jaane se pehle test keys ko live keys se badal dein. Keys kabhi app mein mat daalo —
  sirf server (appsettings / environment variables) mein rakho.

## Screenshots

_Screenshots / demo video coming soon._

## Author

**Abhishek Kumar** — Web Developer (Next.js, React, TypeScript; ASP.NET Core & AWS developing)
[LinkedIn](https://www.linkedin.com/in/abhishek-kumar-web-developer/) · [GitHub](https://github.com/freelancemrel-byte)
