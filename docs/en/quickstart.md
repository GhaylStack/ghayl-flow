# Quick start

Run the local stack and open the organization dashboard with a test tenant.

## Prerequisites

.NET SDK 11.0.101 · Node.js 26.14.0 · Docker (Linux) · Git

```sh
git clone --branch codex/flow-release https://github.com/GhaylStack/ghayl-flow.git
cd ghayl-flow
dotnet --version
node --version
docker info
```

Check for the generated solution `src/GhaylFlow.slnx` and the migration `ProductFlowRecords`. If absent, use the prepared source revision from the Prepare foundation workflow before starting.

## Start one launcher

- Windows PowerShell · `.\run-local.cmd`
- Linux / macOS · `bash run-local.sh`

Open the Aspire dashboard URL printed in the terminal. Wait for DbMigrator to complete, then open the Dashboard and API links shown in Resources. Assigned ports take precedence over these defaults.

| Resource | Local example |
| --- | --- |
| Dashboard | `http://localhost:5174/flow` |
| Admin | `http://localhost:5173` |
| API (HTTPS) | `https://localhost:7030/api/v1/workflows/flow` |
| API (HTTP) | `http://localhost:5030/api/v1/workflows/flow` |

## Check access

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path.

`Permissions.Workflows.Request`

Open the authenticated dashboard. A direct API browser visit can return 401 without an access token. For 403, review grants in the active tenant. If the schema is missing, check DbMigrator logs. Stop the launcher with Ctrl+C.

[User guide](product.md)
