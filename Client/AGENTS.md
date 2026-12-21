# Client/AGENTS.md

Frontend notes for AI coding agents. General rules are in the root [`AGENTS.md`](../AGENTS.md).

## Stack

Angular 20 (standalone components, signals), Angular Material + Tailwind, MSAL for Entra ID sign-in,
pdfmake for generated PDFs, jsbarcode for barcodes. Prettier: 100 columns, single quotes (see `package.json`).

## Layout

- `src/app/core/` – auth, layout, notifications.
- `src/app/shared/` – shared models, side menu, `export/csv-export.ts` (CSV with BOM and `;` separator; reuse it for exports).
- `src/app/features/<area>/` – one folder per business area. Inside: `data-access/` (HTTP services),
  `models/`, one folder per component/dialog, and `testing/` for shared spec fixtures
  (e.g. `features/packages/testing/package-details.fixture.ts`).

## Conventions

- Prefer `ChangeDetectionStrategy.OnPush` and signals for new components (many existing ones already use them).
- UI text is English. Show backend validation errors to the user (snackbar/dialog), do not swallow them.
- Each component has a `.spec.ts` next to it; keep `ng test` fully green.

## Build and test

```bash
npm ci
npx ng build
npx ng test --watch=false --browsers=ChromeHeadless
```

- Tests run on Karma + Jasmine through the `@angular/build:karma` builder; there is no `karma.conf.js` in the repo.
- When running as root (e.g. in a container), Chrome needs `--no-sandbox`: create a temporary karma config
  *outside* the repo with a custom `ChromeHeadless` launcher using `--no-sandbox`, `frameworks: ['jasmine']`
  only, and plugins required by absolute path (`Client/node_modules/karma-jasmine`,
  `Client/node_modules/karma-chrome-launcher`), then run `npx ng test --watch=false --karma-config <path>`.
  Set `CHROME_BIN` if Chrome is not on the default path.

## Gotchas

- The asset list's default type filter is `PDT` only (`features/assets/asset-list/asset-list.ts`).
  Component tests that expect other asset types must change the filter first.
- Only PDT assets can be rung through MDM (`asset-details.ts`).
