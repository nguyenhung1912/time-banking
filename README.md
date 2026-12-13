![Time Banking. Give an hour. Get an hour. Lan earns an hour by teaching Minh guitar.](docs/images/time-banking.png)

<p align="center">
  <img src="docs/badges/csharp.svg" alt="C#" />
  <img src="docs/badges/dotnet.svg" alt=".NET 10" />
  <img src="docs/badges/razor.svg" alt="Razor Pages" />
  <img src="docs/badges/entityframeworkcore.svg" alt="EF Core" />
  <img src="docs/badges/microsoftsqlserver.svg" alt="SQL Server" />
  <img src="docs/badges/tailwindcss.svg" alt="Tailwind CSS" />
</p>

**Time Banking** connects neighbors who want to exchange skills and everyday help. An hour of guitar lessons is worth an hour of gardening, language practice, or bike repair. You can earn time from one person and spend it with someone else.

## Project overview

| | |
| :--- | :--- |
| **Developer** | [Nguyen Hung](https://github.com/nguyenhung1912) · Full-stack development |
| **Scope** | Member experience, request management, time credits, and administration |
| **Built with** | C#, ASP.NET Core Razor Pages, Entity Framework Core, and SQL Server |

## Core features

| Find help | Share a skill | Manage your hours |
| :--- | :--- | :--- |
| Post a request with a category, a description, and a time budget. | Search open requests by keyword or category and choose a task that fits your schedule. | Check your balance before posting. Hours stay reserved until confirmation or cancellation. |
| **Personal activity** | **Community reviews** | **Administration** |
| Follow the requests you posted and the work you accepted. | Rate each other and leave feedback after a completed exchange. | Manage members and categories, moderate requests, and review transactions. |

## Product showcase

![Desktop landing page and mobile request form showing a one-hour guitar lesson and a ten-hour balance.](docs/images/product-preview.png)

<p align="center"><em>English preview adapted from the Vietnamese landing page and request form.</em></p>

### How one hour changes hands

Minh signs up by email and receives **10 hours**. He asks for a one-hour guitar lesson. Lan, who also has 10 hours, accepts.

| Exchange | Minh's balance | Lan's balance |
| :--- | :--- | :--- |
| Minh posts the request. | 9 available, 1 reserved | 10 available |
| Lan teaches the lesson and reports it complete. | 9 available, 1 reserved | 10 available |
| Minh confirms the lesson. | **9 available** | **11 available** |

Lan can now spend her extra hour learning to grow herbs from another neighbor. If Minh had canceled while the request was still open, the reserved hour would have returned to his available balance.

## Technology stack

| Layer | Technologies |
| :--- | :--- |
| Application | C#, .NET 10, ASP.NET Core Razor Pages |
| Interface | Tailwind CSS, Alpine.js, JavaScript |
| Data | Entity Framework Core, Microsoft SQL Server |
| Identity | ASP.NET Core Identity, Google OAuth 2.0 |
| Validation and media | FluentValidation, Cloudinary |
| Frontend tooling | pnpm, PostCSS, Autoprefixer |

## Engineering highlights

- **Time credits.** The [transaction service](Services/Transactions/TransactionService.cs) separates reserved hours from spendable hours and records the available balance before and after each change.
- **Concurrent requests.** If two members try to accept the same task, the [request service](Services/Requests/RequestService.cs) checks the original SQL Server row version so a stale submission cannot overwrite the first acceptance.
- **Transaction integrity.** When the requester confirms completion, the hour transfer and request status update commit together in one database transaction.
- **Review eligibility.** The [rating service](Services/Ratings/RatingService.cs) checks that the exchange is complete, the reviewer participated, and they have not already reviewed that request.

## Access control

| Role | Permissions |
| :--- | :--- |
| **Member** | Post and accept requests, manage personal activity, and review completed exchanges. Only the assigned helper can report completion. Only the requester can confirm it. |
| **Administrator** | Manage accounts and categories, moderate requests, inspect transactions, and adjust member balances. |

The [authorization policy](Program.cs) restricts the entire [administration area](Pages/Admin) to accounts with the `Admin` role.

## Copyright and permissions

Copyright © 2026 [Nguyen Hung](https://github.com/nguyenhung1912). **All Rights Reserved** for original content and changes introduced in this version.

Earlier releases and third-party components retain their respective terms. The [previous README](https://github.com/nguyenhung1912/time-banking/blob/fb6818ad645bf18477983494c3b8f5a6238222bd/README.md) identifies that version of the source code as MIT-licensed.
