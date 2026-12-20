# Ybee & DP Shop Manager (MAUI)

A Windows desktop app for managing the Ybee & DP Repairs shop through the site's admin API.

## What it does

- Sign in against `POST /shop/api/admin/login`
- Branded desktop shell with tabs: **Overview, Items, Prices, Jobs, Orders, Sellers, Visitors, Server, Settings**
- Dashboard with live counts, recent orders/jobs and quick-action buttons
- Searchable, card-based lists with colour-coded status/stock badges
- Add / edit / delete panels with entity-specific fields (numbers, booleans, choices, notes)
- **Product photo upload** — in an Items editor, click **Upload photo…**, choose a JPG/PNG/WebP/GIF/AVIF under 5 MB, then click **Save**. The URL is filled in automatically and the image appears on the public site as soon as the item is saved.
- Read-only views for Orders and Sellers
- Status feedback line on every page

All API calls go through `/shop/api/admin/*` using the session cookie returned by the login endpoint.

## Requirements

- Visual Studio 2022 with the **.NET Multi-platform App UI development** workload, **or**
- .NET 8 SDK with the MAUI workload:

```powershell
winget install Microsoft.DotNet.SDK.8
dotnet workload install maui-windows
```

## Build

```powershell
cd "C:\Users\Polymath\Documents\Default Project\YbeeShopManager"
dotnet build -f net8.0-windows10.0.19041.0
dotnet run -f net8.0-windows10.0.19041.0
```

## Signing in

Enter:

- **Server URL:** `https://ybndp.com` — use HTTPS. The session cookie is marked
  `Secure`, so signing in over plain `http://192.168.1.130` will not keep you signed in.
- **Admin username / password:** the shop admin account credentials

The server URL is remembered locally; the password is **not** stored.

## Notes

- The API contract was taken from the real admin dashboard JavaScript
  (`/admin/items`, `/admin/prices`, `/admin/jobs`, `/admin/orders`, `/admin/sellers`,
  `/admin/summary`, `/admin/session`, `/admin/logout`).
- The app uses a `CookieContainer`, matching how the web dashboard keeps its session.
- If the server ever rejects a session with `401`, the app returns you to the sign-in page.
