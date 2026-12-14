# Development

Build the product in a prepared checkout and keep server rules aligned with both dashboard languages.

## Source baseline

[GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b) · `8de49efb83121816f5842628946ce6a6096fc94b`

Preparation generates the owned solution once, applies the product integration script and records the baseline in `.ghayl-foundation.json`. Work in a branch and preserve the generated source and license notices.

```sh
dotnet restore src/GhaylFlow.slnx
dotnet build src/GhaylFlow.slnx -c Release -warnaserror
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
```

## Make a change

1. Start with a failing example in `src/Tests/Workflows.Tests`.
2. Keep tenant access and validation in the server module `Modules.Workflows`. The product record and workflow request share a transaction and a tenant-scoped reference. A submission key identifies an intended draft. An identical retry reuses its identifier. A modified retry conflicts.
3. Update the page, en-US and ar-OM strings together. Check keyboard navigation at phone width. `clients/dashboard/src/pages/flow/page.tsx`
4. Request a purchase of OMR 12.750. Confirm a reviewer must explain a rejection and that the decision appears in history.

## Build this handbook

```sh
npm install --ignore-scripts
npm run docs:build
```

The first install creates the root lockfile. On a prepared checkout use npm ci --ignore-scripts with that lock. The renderer uses marked 17.0.5 and local assets. It copies Tajawal with its OFL license when present and otherwise uses a system font. Open site/index.html and check search, theme and language switching.

## Verify the product tour

The tour uses `docs/showcase` as its source. The approval preview exercise runs locally in `site/walk.js`. Run `node scripts/build-docs.mjs` from the repository root. Check both locales, switch views and themes by keyboard, test the boundaries and reset the example. Confirm that no input leaves the page. Test the connected feature separately as an authorized user. The example cannot establish server acceptance.
