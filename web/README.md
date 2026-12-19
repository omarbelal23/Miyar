# Miyar web client

The React frontend for Miyar (معيار), the calibration and inspection system. It talks to the
ASP.NET Core API in `../src/Miyar.Api`.

## Build

```bash
npm ci
npm run build      # type-checks with tsc, then bundles with Vite into dist/
npm run dev        # local dev server on http://localhost:5173
```

`dist/` is what gets deployed: `index.html` plus `assets/`. Nothing else is needed at runtime.

## Where the API is

There is no API base URL to configure, and that is deliberate. `client.ts` calls `/api/...` as a
relative path, so the app must be served from the same origin as the API. The API has no CORS
policy, so a copy on another host would be blocked by the browser; serving it under a path of the
same site (it lives at `/app/` in production) is what makes the token, the device photos and the
QR image work without a proxy.

Two consequences worth knowing before moving it:

- `vite.config.ts` sets `base: '/app/'`. Change that if the app moves to a different path.
- Routing is hash-based (`#/equipment/1`) because the API host serves static files only and does
  not rewrite unknown paths to `index.html`. With a server that does, `BrowserRouter` would work.

## Layout

One flat folder, on purpose: the app is small enough that every file is one screen away, and it
keeps the repository readable without a directory tree to navigate.

| File | What it holds |
| --- | --- |
| `main.tsx` | entry point: providers, router, stylesheet |
| `App.tsx` | routes and the two guards (signed-in, admin-only) |
| `auth.tsx` | session: sign in, sign out, token check against `/api/auth/me` |
| `i18n.tsx` | the Arabic/English dictionary and the direction switch |
| `client.ts` | typed API client: token, `Accept-Language`, 401 handling, errors |
| `types.ts` | the API's shapes, written from `/openapi/v1.json` |
| `format.ts` | dates and numbers, with the API's zone-less UTC timestamps handled |
| `ui.tsx` | shared pieces: card, chip, pager, modal, field, notices |
| `Layout.tsx` | header, navigation, language toggle, user menu |
| `Due.tsx` | "12 days left" / "6 days overdue" |
| `Login.tsx`, `Dashboard.tsx`, `EquipmentList.tsx`, `EquipmentDetail.tsx`, `EquipmentForm.tsx`, `Departments.tsx`, `Users.tsx`, `Account.tsx` | the screens |
| `styles.css` | the whole design: one accent colour, logical properties for RTL/LTR |

## Language

Arabic is the default and the whole document flips direction, not only the labels: the language
choice sets `<html dir>` and is sent as `Accept-Language` on every request, so the API's own
messages come back in the same language.

## What the UI does not cover

Inspections, certificates, alerts and reports have no screens because the API has no endpoints for
them yet. The screens that exist map to endpoints that exist.
