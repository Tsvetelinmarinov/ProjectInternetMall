# TechMall — E-Commerce Platform For Technology

A layered online electronics store built with **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core 10** and **SQL Server**. The project combines a public category catalog with a full administrative back office for managing products, orders and users, with a strong focus on clean architecture, security and careful data handling.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-10.0-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2025-CC2927?logo=microsoftsqlserver&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-green)

---

## Table of Contents

- [About](#about)
- [Features](#features)
- [Architecture](#architecture)
- [Tech Stack](#tech-stack)
- [Solution Structure](#solution-structure)
- [Data Model](#data-model)
- [Engineering Highlights](#engineering-highlights)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [Limitations & Roadmap](#limitations--roadmap)
- [Author & License](#author--license)

---

## About

**EMall** is a learning project built to industry standards: an online electronics store that walks the full path of a web application — from database modelling and migrations, through data access and business logic layers, to MVC controllers, Razor views and client-side JavaScript.

The main emphases of the implementation:

- **strict layer separation** — every layer owns its models and its AutoMapper profiles, so EF entities never leak into views;
- **an admin panel that actually works on data** — search, sorting, pagination, image uploads and order management;
- **secure by default** — Identity with roles, anti-forgery protection, HSTS, upload validation and path traversal defenses;
- **attention to detail** — constants instead of hardcoded strings, handling of partial failures (for example a file that could not be deleted), and concurrency-safe seeding.

## Features

### Public site

| Feature | Description |
| --- | --- |
| Home page | Store presentation |
| Category catalog | Six categories (laptops, smartphones, gaming, audio, smart home, accessories) with icon, color, description and product count |
| Interactive cards | Lightweight 3D tilt and pointer-follow highlight built with CSS custom properties and vanilla JS, respecting `prefers-reduced-motion` |
| Localization | `bg-BG` and `en-EN` cultures via `UseRequestLocalization` |
| Registration & login | ASP.NET Core Identity with email confirmation, lockout and 2FA |

### Admin panel (`/Administration`)

| Feature | Description |
| --- | --- |
| Dashboard | Total products, orders and users, pending orders, revenue, per-category distribution, latest 5 orders |
| Products | List by category, search across name and description, sort by name/price, 20 per page |
| Add product | Name, description, price, category, eight specification claims and exactly 5 images |
| Edit product | Update fields; existing images are replaced only when a new set of 5 is uploaded |
| Delete product | Removes the record from the database and cleans up the files in `wwwroot` |
| Orders | Sortable list by number, customer, date, total and status; details view; edit status and shipping address |
| AJAX behavior | Search and sorting return a partial view without a page reload, with `AbortController` cancelling stale requests |

### Security & reliability

- `[Authorize(Roles = "Administrator")]` on a base controller, protecting the entire admin area;
- `[ValidateAntiForgeryToken]` on every POST action plus `UseAntiforgery()` in the pipeline;
- `UseHsts()` and `UseHttpsRedirection()` in production, with a dedicated production error page;
- parameterized queries (`ParameterTranslationMode.MultipleParameters`) as a defense against SQL injection;
- upload validation by extension, MIME type and size (max 5 MB), GUID-based file names, and a check that delete paths stay inside `/images/products`;
- on partial failure, saved files are rolled back and the user gets an accurate warning instead of a misleading success message;
- a soft delete flag (`IsDeleted`) on products, paired with a global query filter so removed records disappear from every query automatically.

## Architecture

The solution is split into eight projects across four logical layers. Dependencies only point downwards — WebMVC knows nothing about EF, and Data knows nothing about MVC.

```mermaid
flowchart TD
    subgraph Web["WebMVC"]
        MVC["EMall<br/>Controllers · Razor Views · Areas"]
        VM["EMall.ViewModels"]
        WEX["EMall.Exceptions"]
        WAM["EMall.AutoMapper"]
    end

    subgraph Services["Services"]
        CORE["EMall.Core<br/>Services · Interfaces"]
        SM["EMall.Core.ServiceModels"]
        CAM["EMall.Core.AutoMapper"]
    end

    subgraph Data["Data"]
        DAL["EMall.Data<br/>DbContext · Repositories · Seeders"]
        ENT["EMall.Data.EntityModels"]
    end

    DB[("SQL Server 2025")]

    MVC --> VM
    MVC --> WEX
    MVC --> WAM
    MVC --> CORE
    WAM --> SM
    CAM --> SM
    CORE --> SM
    CORE --> DAL
    DAL --> ENT
    DAL --> DB
```

**The path of a request** is the same on every screen:

```
HTTP → Controller → Service (business rules) → Repository (EF Core) → SQL Server
                  ← ServiceModel ← Entity
     ← ViewModel ← AutoMapper
```

This creates three explicit mapping boundaries — `Entity ↔ ServiceModel ↔ ViewModel` — and allows the data source or the UI technology to be swapped without touching business logic.

## Tech Stack

| Area | Technologies |
| --- | --- |
| Platform | .NET 10, ASP.NET Core MVC, Razor, Areas, Razor Pages (Identity) |
| Data | Entity Framework Core 10, SQL Server 2025 (compatibility level 170), Code-First migrations, Fluent API configurations, `HasData` seeding |
| Security | ASP.NET Core Identity, roles, lockout, 2FA, antiforgery, HSTS |
| Mapping | AutoMapper 17 with a dedicated profile per layer |
| Front end | Bootstrap 5, Bootstrap Icons, custom CSS, vanilla JavaScript (`fetch`, `AbortController`, CSS custom properties) |
| Tooling | Visual Studio / `dotnet` CLI, `.slnx` solution format, EF Core Tools, User Secrets |

## Solution Structure

```
ProjectInternetMall.slnx
├── EMall/                          # Web layer
│   ├── Controllers/                # Home, Catalog, Core (base)
│   ├── Areas/Administration/       # AdminHome, Products, Orders + ViewModels
│   ├── Areas/Identity/             # Scaffolded Identity pages with custom styling
│   ├── PipelineFilters/            # Result filter for the X-Developer header
│   ├── Constants/                  # All user-facing and log message constants
│   ├── Views/ · wwwroot/           # Razor views, CSS, JS
│   └── Program.cs                  # DI, pipeline, migrations and seeding on startup
├── EMall.Core/                     # Business logic
│   ├── Services/                   # ProductService, CategoryService, OrderService
│   ├── Exceptions/                 # ServiceException
│   └── Common/                     # ServiceConstants
├── EMall.Data/                     # Data access
│   ├── DatabaseContext/            # ApplicationDbContext
│   ├── Repositories/               # Base and specialized repositories
│   ├── Configurations/             # Fluent API + seed data
│   ├── SeedData/                   # Products, orders, demo users
│   └── Migrations/                 # 18 migrations
├── EMall.Data.EntityModels/        # Product, Category, Order, OrderProduct, ProductClaim, ProductImage
├── EMall.Core.ServiceModels/       # DTOs between Services and Data
├── EMall.ViewModels/               # View models + custom model binder
├── EMall.Core.AutoMapper/          # Entity ↔ ServiceModel profiles
├── EMall.AutoMapper/               # ServiceModel ↔ ViewModel profiles
└── EMall.Exceptions/               # WebException
```

## Data Model

```mermaid
erDiagram
    CATEGORY ||--o{ PRODUCT : "contains"
    PRODUCT ||--o{ PRODUCT_IMAGE : "has"
    PRODUCT ||--o{ PRODUCT_CLAIM : "described by"
    PRODUCT ||--o{ ORDER_PRODUCT : "appears in"
    ORDER ||--o{ ORDER_PRODUCT : "contains"

    CATEGORY {
        int CategoryId PK
        string CategoryName UK
        string CategoryDescription
        string Icon
        string Color
    }
    PRODUCT {
        int ProductId PK
        string ProductName
        string Description
        double Price
        int CategoryId FK
        bool IsDeleted
        vector Vector "VECTOR(768), reserved"
    }
    PRODUCT_IMAGE {
        int ProductImageId PK
        string ImageUrl
        int DisplayOrder
        int ProductId FK
    }
    PRODUCT_CLAIM {
        string ClaimName
        string ClaimValue
    }
    ORDER {
        int OrderId PK
        string CustomerName
        string CustomerEmail
        string Status
        datetime CreatedOn
        money TotalPrice
        string AddressForShipping
    }
    ORDER_PRODUCT {
        int OrderId PK,FK
        int ProductId PK,FK
    }
```

`ProductClaim` is a complex collection persisted as JSON inside the product row (an EF Core 10 capability). Claims are read with a single SELECT, keep their order, and need no extra table or join. `ProductImage` carries a unique index on `(ProductId, DisplayOrder)` to keep the gallery ordered and free of duplicate positions. `OrderProduct` is an explicit join table with a composite key configured through the Fluent API.

## Engineering Highlights

These are the parts that contain real engineering work rather than scaffolding:

**1. A custom `IModelBinder` for the product form.**
The default ASP.NET Core binder cannot pair up dynamic `Claims[n].ClaimName` / `Claims[n].ClaimValue` fields into claim objects, nor build a `CategoryViewModel` from a name alone. `ProductViewModelModelBinder` reads raw values from the `ValueProvider`, assembles the eight claims, parses the price and returns a ready model, adding errors to `ModelState` when input is invalid.

**2. A result filter with the Options pattern.**
`AsyncResultFilterForAddingXDeveloperHeader` appends an `X-Developer` header to every response. The value comes from configuration through `IOptions<XDeveloperHeaderOptions>`, registered with `builder.Services.Configure<>()` — an example of configuring cross-cutting pipeline behavior without overriding MVC.

**3. The full lifecycle of a product image.**
Upload → validation (count, size, extension, MIME) → save under a GUID name → persist the URL → on edit, capture the old URLs → delete the old files only after the database write succeeds. If anything fails mid-way, already-saved files are removed so no orphans are left on disk.

**4. Concurrency-safe seeding.**
`AdminDashboardDataSeeder` runs inside a transaction and takes an exclusive lock via `sp_getapplock`, preventing duplicate products when several instances start at once. Migrations run automatically at startup, followed by seeding of categories, products, orders and demo users.

**5. Migrations with real data hygiene.**
Beyond the initial schema there are migrations that add color to categories, soft delete and a vector column, switch from a single image to a gallery, and separately deduplicate categories and products while enforcing a unique index on their names.

**6. Server-side search that feels client-side.**
`ShowProducts` filters, sorts and paginates on the server and returns a partial view when the request carries `X-Requested-With: XMLHttpRequest`. The client debounces input, aborts the previous request and manages the `aria-busy` state.

**7. Constants instead of magic strings.**
Validation messages, sorting keys and error messages live in `DbConstants`, `ServiceConstants`, `WebConstants` and `WebValidationConstants`, grouped by domain.

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server 2022 or newer (the project uses compatibility level 170, i.e. SQL Server 2025; lower it in `Program.cs` for older servers)
- Optional: Visual Studio 2022+ or VS Code with the C# extension

### Steps

```bash
# 1. Clone
git clone https://github.com/<username>/ProjectInternetMall.git
cd ProjectInternetMall

# 2. Database connection — via User Secrets (recommended)
cd EMall
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=EMallDatabase;Trusted_Connection=True;TrustServerCertificate=true;Encrypt=false;"

# 3. Admin and demo credentials
dotnet user-secrets set "AdminProfile:Email" "admin@example.com"
dotnet user-secrets set "AdminProfile:Password" "<strong-password>"
dotnet user-secrets set "DemoUsers:InitialPassword" "<strong-password>"

# 4. Run
dotnet run
```

The app is available at `https://localhost:7006` (or `http://localhost:5177`).

On first start, migrations are applied automatically and the database is seeded with six categories, demo products, three orders and twenty demo customer accounts linked to those orders. The `Administrator` role is created and assigned to the email in `AdminProfile:Email`.

> **Important:** passwords and the connection string belong in User Secrets or environment variables, not in `appsettings.json`. If the file has ever been committed with real values, rotate the password and keep sensitive keys out of version control.

## Configuration

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection |
| `AdminProfile:Email` / `AdminProfile:Password` | Account granted the `Administrator` role at startup |
| `DemoUsers:InitialPassword` | Password for the seeded demo accounts |
| `DefinedHeaders:X-Developer` | Value of the `X-Developer` response header |
| `Identity:Password:*` | Password length and complexity rules |
| `Identity:Lockout:*` | Lockout threshold and duration |
| `Identity:SignIn:RequireConfirmedAccount` | Require a confirmed email to sign in |

## Limitations & Roadmap

The project is under active development. The main directions:

- **Cart and checkout** — the public side currently covers a category catalog; next come a product page, a cart and customer-created orders instead of seeded ones;
- **Semantic search** — the `VECTOR(768)` column is prepared but unused, because it requires a local Ollama model; with an embedding provider, SQL Server vector queries could be enabled;
- **Automated tests** — unit tests for the services and integration tests for the controllers are next;
- **Database-level pagination** — product filtering currently happens in memory on the category collection; at scale the query should push down to `IQueryable`;
- **Image processing** — thumbnail generation and WebP conversion on upload.

## Author & License

**Tsvetelin Marinov** — student, Sofia, Bulgaria.

Released under the [MIT License](LICENSE.txt). Free to use with attribution.

If you find the project useful, or want to discuss the architectural decisions, I'm happy to hear from you.
