# Testing

Run these checks against a single commit with Docker available for the integration fixture.

## Focused checks

```sh
dotnet build src/GhaylFlow.slnx -c Release -warnaserror
dotnet test src/Tests/Workflows.Tests/Workflows.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~WorkflowTests.Flow_"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/workflows/
```

The final two commands run inside the dashboard directory. The Playwright suite intercepts HTTP calls. To test real persistence, run the integration suite and repeat the workflow in [the local application](quickstart.md).

## Manual acceptance

1. Request a purchase of OMR 12.750. Confirm a reviewer must explain a rejection and that the decision appears in history.
2. Sign in as another tenant. Confirm the first record cannot be read. Repeat the write without the required grant and check for denial.
3. Reload after server restart. Check Arabic RTL and English, light and dark themes, narrow screens and keyboard focus.

For evidence record the commit, run URL, test output and any skipped checks. This guide specifies commands and expected behavior. Verify outcomes in [GitHub Actions](https://github.com/GhaylStack/ghayl-flow/actions).

## Two live browser sessions

On a disposable local Aspire installation with demo seed data and a trusted localhost development certificate, run `node scripts/check-live-flow.mjs` from the repository root. Install Chromium first. This writes a synthetic Acme unit, grant, path and purchase. The test uses the dashboard client for setup, signs in two separate sessions, saves and submits in Arabic, checks the disabled blank rejection, approves in English and reloads the Arabic history. Expect four events. Do not run it against business data.
