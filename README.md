# TechMall (EMall)

**A layered electronics store built with ASP.NET Core MVC**

TechMall is a full-stack e-commerce learning project: customers can browse products, manage a cart, check out, and review their orders; administrators manage the catalogue, orders, and store dashboard.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white)
![Entity Framework Core](https://img.shields.io/badge/EF%20Core-10-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2025-CC2927?logo=microsoftsqlserver&logoColor=white)
![Tests](https://img.shields.io/badge/tests-NUnit-25A162?logo=nunit&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-2ea44f)

> **Project status:** Core storefront, customer cart and checkout, Identity account pages, administration features, and automated tests are implemented. Payment methods are recorded with an order; the application does not connect to live payment gateways.

---

## Contents

- [Overview](#overview)
- [Live demo](#live-demo)
- [Screenshots](#screenshots)
- [Features](#features)
- [Architecture](#architecture)
- [Technology](#technology)
- [Solution structure](#solution-structure)
- [Data model](#data-model)
- [Selected implementation details](#selected-implementation-details)
- [Run locally](#run-locally)
- [Configuration reference](#configuration-reference)
- [Tests and coverage](#tests-and-coverage)
- [Known limitations](#known-limitations)
- [License and author](#license-and-author)

---

## Overview

**TechMall** (the `EMall` solution) is a Bulgarian-language online store for consumer electronics. It demonstrates a complete request path from a responsive Razor interface through MVC controllers and application services to repositories and SQL Server.

The solution is organized into focused projects rather than a single web application. Entity models, service contracts, view models, and mapping profiles form explicit boundaries between persistence, business logic, and presentation. The web application uses ASP.NET Core Identity for customer accounts and role-protected administration.

## Live demo

- **Application:** [TechMall on Azure](https://techmall-cwc2duhpeehmc2fs.italynorth-01.azurewebsites.net)
- **Video walkthrough:** [Watch the TechMall demo on YouTube](https://youtu.be/tWimEqj5d3I)

[![Watch the TechMall video demo](https://img.youtube.com/vi/tWimEqj5d3I/hqdefault.jpg)](https://youtu.be/tWimEqj5d3I)

## Screenshots

![TechMall screenshot 1](readme_docs/2026-12-23-21-44-30.png)
![TechMall screenshot 2](readme_docs/2026-12-23-21-44-39.png)
![TechMall screenshot 3](readme_docs/2026-12-23-21-44-46.png)
![TechMall screenshot 4](readme_docs/2026-12-23-21-44-53.png)
![TechMall screenshot 5](readme_docs/2026-12-23-21-45-08.png)
![TechMall screenshot 6](readme_docs/2026-12-23-21-45-20.png)
![TechMall screenshot 7](readme_docs/2026-12-23-21-45-28.png)
![TechMall screenshot 8](readme_docs/2026-12-23-21-45-37.png)

## Features

### 🛍️ Storefront

| Capability | What it does |
| --- | --- |
| Home and category catalogue | Browse six seeded categories: laptops, smartphones, gaming, audio, smart home, and accessories. |
| Product listing | Search product names and descriptions, sort by name or price, navigate paginated results, and view live stock availability. |
| Product details | View product descriptions, an ordered image gallery, and specification claims. |
| Responsive product cards | Modern cards with subtle pointer interaction and reduced-motion support. |
| Localization | Supports Bulgarian (`bg-BG`) and English (`en-EN`) request cultures. |

### 🛒 Cart and checkout

| Capability | What it does |
| --- | --- |
| Guest and signed-in carts | Cart ownership is associated with a guest cookie or the authenticated Identity user. |
| Cart continuity | On sign-in, a guest cart is merged into the user's cart; duplicate product quantities are combined. |
| Cart updates | Add, remove, and change item quantities; AJAX updates return refreshed line and cart totals. |
| Checkout | Validate customer and shipping details, choose a recorded payment method, and create an order from the cart. |
| Order confirmation | Show the created order reference and a payment-specific informational message. |

Supported payment selections are cash on delivery, bank transfer, ePay, and PayPal. **They are selection/recording options only; no payment is charged by an external provider.**

### 👤 Customer account

- Register and sign in with ASP.NET Core Identity.
- Manage profile information, email, password, and personal data.
- View an account's order history and open order details.
- Identity configuration includes password rules, confirmed-account sign-in, and lockout settings.

### 🛠️ Administration (`/Administration`)

| Area | Capabilities |
| --- | --- |
| Dashboard | Product, order, and user totals; pending order count; revenue summed from order totals; category distribution; latest orders. |
| Products | Browse by category, search by product name or description, sort by name or price, and paginate results. |
| Product editor | Create and update products with a category, stock quantity, eight specification claims, and a five-image gallery. |
| Image lifecycle | Validate uploads, store generated file names, replace galleries on edit, and clean up files when appropriate. |
| Orders | Sort and inspect orders; update order status and shipping address. |
| AJAX catalogue | Search/sort results update without a full page reload; stale requests are cancelled by the browser client. |

### 🔐 Security and reliability

- Role-based authorization protects the administration area.
- Cart mutations, checkout, and product edit/delete operations validate antiforgery tokens; authentication and authorization use ASP.NET Core Identity middleware.
- Production uses HTTPS redirection, HSTS, and a user-facing error route.
- Product image uploads are limited by file type and size, use generated names, and are stored under the product-image directory.
- Product deletion uses a soft-delete flag and an EF Core query filter.
- Repository and service boundaries keep database operations and business rules out of the UI.
- Seed operations are transactional and designed to avoid duplicate demo products and order links.

## Architecture

The solution contains ten projects grouped into web, application, and data concerns. Web projects consume services and view models; persistence-specific entities and EF Core repositories remain in the data layer.

```mermaid
flowchart LR
    subgraph Web["Presentation · ASP.NET Core MVC"]
        APP["EMall<br/>Controllers · Razor · Identity"]
        VM["EMall.ViewModels"]
        WMAP["EMall.AutoMapper"]
        WERR["EMall.Exceptions"]
    end

    subgraph Application["Application · business logic"]
        CORE["EMall.Core<br/>Services · interfaces"]
        DTO["EMall.Core.ServiceModels"]
        CMAP["EMall.Core.AutoMapper"]
    end

    subgraph Persistence["Persistence · EF Core"]
        DATA["EMall.Data<br/>DbContext · repositories · seeders"]
        ENTITY["EMall.Data.EntityModels"]
        SQL[("SQL Server")]
    end

    TESTS["EMall.Tests<br/>NUnit"]
    TESTDB[("SQLite in-memory")]

    APP --> VM
    APP --> CORE
    APP --> WMAP
    APP --> WERR
    WMAP --> DTO
    CMAP --> DTO
    CORE --> DTO
    CORE --> DATA
    DATA --> ENTITY
    DATA --> SQL
    TESTS --> APP
    TESTS --> CORE
    TESTS --> TESTDB
```

### Request lifecycle

```text
Browser → MVC controller → application service → repository → EF Core → SQL Server
        ← Razor view   ← view model       ← service model ← entity
```

AutoMapper profiles translate between the persistence, service, and presentation models. Controllers coordinate HTTP concerns; services own application behavior; repositories encapsulate database access.

## Technology

| Concern | Technologies |
| --- | --- |
| Web | .NET 10, ASP.NET Core MVC, Razor Views, Areas, Identity Razor Pages |
| Data | Entity Framework Core 10, SQL Server, migrations, Fluent API configurations |
| Identity | ASP.NET Core Identity, user/administrator roles, password policy and lockout |
| Mapping | AutoMapper 17 with profiles at application boundaries |
| UI | Bootstrap 5, Bootstrap Icons, custom CSS, vanilla JavaScript and `fetch` |
| Tests | NUnit 4, Microsoft.NET.Test.Sdk, Coverlet, SQLite in-memory repository tests |
| Tooling | Visual Studio, .NET CLI, `.slnx`, EF Core Tools, User Secrets |

The web application targets `net10.0`. The test project currently targets `net11.0`; therefore use a .NET 11 SDK to build and run the complete solution and a .NET 10 runtime to host the application.

## Solution structure

```text
ProjectInternetMall.slnx
├── EMall/                         # ASP.NET Core MVC application
│   ├── Controllers/               # Storefront, cart, and customer orders
│   ├── Areas/Administration/       # Dashboard, product/order management
│   ├── Areas/Identity/             # Identity pages and account order history
│   ├── Views/                      # Razor UI
│   ├── wwwroot/                    # CSS, JavaScript, and static assets
│   └── Program.cs                  # DI, middleware, migrations, startup seeding
├── EMall.Core/                    # Application services and interfaces
├── EMall.Core.ServiceModels/      # Service-layer models
├── EMall.Core.AutoMapper/         # Entity-to-service mappings
├── EMall.Data/                    # DbContext, repositories, configurations, seeders
├── EMall.Data.EntityModels/       # EF Core entities
├── EMall.ViewModels/              # UI models and product form model binder
├── EMall.AutoMapper/              # Service-to-view mappings
├── EMall.Exceptions/              # Web/application-facing exceptions
└── EMall.Tests/                   # NUnit unit and SQLite-backed repository tests
```

## Data model

```mermaid
erDiagram
    CATEGORY ||--o{ PRODUCT : contains
    PRODUCT ||--o{ PRODUCT_IMAGE : has
    PRODUCT ||--o{ ORDER_PRODUCT : included_in
    ORDER ||--o{ ORDER_PRODUCT : contains
    PRODUCT ||--o{ CART_ITEM : selected_in

    CATEGORY {
        int CategoryId PK
        string CategoryName UK
        string CategoryDescription
        string Icon
        string Color
    }
    PRODUCT {
        int ProductId PK
        string ProductName UK
        string Description
        double Price
        int CategoryId FK
        bool IsDeleted
    }
    PRODUCT_IMAGE {
        int ProductImageId PK
        string ImageUrl
        int DisplayOrder
        int ProductId FK
    }
    ORDER {
        int OrderId PK
        string CustomerName
        string CustomerEmail
        string PaymentMethod
        string Status
        datetime CreatedOn
        decimal TotalPrice
        string AddressForShipping
    }
    ORDER_PRODUCT {
        int OrderId PK,FK
        int ProductId PK,FK
        int Quantity
    }
    CART_ITEM {
        int Id PK
        string OwnerId
        int ProductId FK
        int Quantity
        datetime UpdatedAt
    }
```

`Product.Claims` is an EF Core complex collection stored as JSON with the product. Product images are separate rows with a unique `(ProductId, DisplayOrder)` index. `OrderProduct` is the order/product join entity. A cart owner is either an Identity user ID or a guest identifier held in a cookie; orders are associated with the customer email rather than an Identity foreign key. Identity's own user and role tables are omitted from this commerce-focused diagram. The product vector property is reserved for future semantic-search work and is not used by the current storefront.

### Customer journey

```mermaid
flowchart LR
    C["Browse catalogue"] --> P["View product"]
    P --> G["Add to guest or account cart"]
    G --> L["Sign in / merge cart"]
    L --> CO["Checkout"]
    CO --> O["Order created"]
    O --> H["Review order in profile"]
```

## Selected implementation details

- **Custom product form binding:** `ProductViewModelModelBinder` assembles eight posted specification pairs, parses the product price, resolves the category model, and adds validation errors for malformed or missing input.
- **Layered mapping:** entity, service, and view models are separated by AutoMapper profiles; EF entities are not used as MVC form models.
- **Image safety:** product upload validates exactly five files, accepted image extensions/content types, and a 5 MB per-file limit. Names are generated rather than derived from user input. When replacing images, old files are removed only after the product update succeeds.
- **Guest-cart merge:** when a signed-in request arrives with a guest-cart cookie, the guest and account carts are merged and the guest cookie is cleared.
- **Resilient seed data:** startup applies EF migrations and seeds categories, products, orders, and demo users. The dashboard seeder wraps writes in a transaction and acquires a SQL Server application lock when running against SQL Server.
- **AJAX product search:** catalogue pages call `Products/LoadProducts` with search, sort, and page parameters. An XMLHttpRequest header selects an HTML partial response instead of a full page.
- **Dashboard totals:** revenue is calculated from the total values of orders, rather than a fixed sample number.
- **Cross-cutting configuration:** an MVC result filter adds the configured `X-Developer` response header using the Options pattern.

### AJAX search example

```http
GET /Products/LoadProducts?categoryId=1&searchTerm=ThinkPad&sortBy=price&sortDirectory=asc&page=1
X-Requested-With: XMLHttpRequest
```

The endpoint returns the matching product-results partial. The JavaScript client debounces input and aborts an outdated request when a newer search is made.

## Run locally

### Prerequisites

- SQL Server 2025, or a SQL Server version that supports the configured compatibility level 170.
- .NET 10 runtime to run the web application.
- .NET 11 SDK to build the full solution and run `EMall.Tests` (the test project targets `net11.0`).
- Optional: Visual Studio 2026 or VS Code with the C# extension.

### 1. Clone the repository

```bash
git clone https://github.com/Tsvetelinmarinov/ProjectInternetMall.git
cd ProjectInternetMall
```

### 2. Configure local secrets

The web project already has a User Secrets ID. Set a SQL Server connection string, an administrator account, and the password used for seeded demo accounts. Replace the sample values with your own local values:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=EMallDatabase;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False;" --project EMall/EMall.csproj
dotnet user-secrets set "AdminProfile:Email" "admin@example.com" --project EMall/EMall.csproj
dotnet user-secrets set "AdminProfile:Password" "Replace-with-a-strong-local-password" --project EMall/EMall.csproj
dotnet user-secrets set "DemoUsers:InitialPassword" "Replace-with-a-strong-local-password" --project EMall/EMall.csproj
```

Use a SQL Server connection string that matches your local setup. Keep passwords and connection strings out of committed configuration files; use User Secrets locally and an approved secret store for deployed environments.

### 3. Start the application

```bash
dotnet run --project EMall/EMall.csproj --launch-profile https
```

The HTTPS launch profile uses `https://localhost:7006` and `http://localhost:5177`. At startup, the app applies migrations, seeds six categories, demo products and orders, creates demo customer accounts when a demo password is configured, and assigns the configured admin account to the `Administrator` role.

### 4. Build and test

```bash
dotnet build ProjectInternetMall.slnx
dotnet test EMall.Tests/EMall.Tests.csproj
```

Repository tests use an in-memory SQLite database; a running SQL Server is not needed to execute those tests. To collect a Cobertura coverage file:

```bash
dotnet test EMall.Tests/EMall.Tests.csproj --collect:"XPlat Code Coverage"
```

## Configuration reference

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection used by the application. |
| `AdminProfile:Email` | Email for the account assigned the `Administrator` role at startup. |
| `AdminProfile:Password` | Password used only when the configured administrator account must be created. |
| `DemoUsers:InitialPassword` | Password for newly created demo customer accounts. |
| `DefinedHeaders:X-Developer` | Value of the `X-Developer` response header. |
| `Identity:Password:*` | Password length and complexity settings. |
| `Identity:Lockout:*` | Failed sign-in threshold and lockout duration. |
| `Identity:SignIn:RequireConfirmedAccount` | Whether confirmed accounts are required to sign in. |

## Tests and coverage

The current NUnit suite contains **153 tests**, covering service behavior, mapping, controllers, the product model binder, and repository behavior against SQLite in-memory. The latest local coverage collection reported:

- **13.75% line coverage** across all instrumented lines, including generated EF migration code and Razor-generated artifacts.
- **75.38% line coverage** for application C# source after excluding EF migrations and generated Razor view artifacts (**2,070 / 2,746 lines** in that filtered report).

The latter is an analytical scope only: the repository does not currently configure those exclusions as an official coverage policy. Use the same scope as the evaluator when assessing a coverage threshold; the two percentages describe different line sets.

## Known limitations

- Payment methods are stored on orders, but there is no live integration with PayPal, ePay, or a bank/payment processor.
- Cart items do not reserve stock; inventory is checked and deducted when an order is placed. Cancelled orders require inventory to be adjusted by an administrator.
- Catalogue filtering and pagination currently happen after the category's products are loaded; moving the query to the database would be preferable for a large catalogue.
- The product vector field is reserved for a future semantic-search feature and is not used by the application.
- Image thumbnails and automatic WebP conversion are not generated on upload.

## License and author

**Tsvetelin Marinov** — Sofia, Bulgaria.

Released under the [MIT License](LICENSE.txt). See the license file for the applicable terms.
