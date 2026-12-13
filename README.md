# Ghayl Flow

[العربية](README.ar.md) · [GitHub](https://github.com/GhaylStack/ghayl-flow) · [Actions](https://github.com/GhaylStack/ghayl-flow/actions)

A requester can submit a purchase and follow decisions in sequence. A reviewer can see the exact path version used.

**Private development build** · Workflow approvals · `/flow`

## Run locally

Use the prepared checkout with the generated solution and migration. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/flow` · Check the assigned port in Aspire.

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path.

`Permissions.Workflows.Request`

## First check

Request a purchase of OMR 12.750. Confirm a reviewer must explain a rejection and that the decision appears in history.

A late request stays open. The stage time zone defaults to Asia/Muscat. Currency codes are validated for shape only. Approval initiates no payment.

## Handbook

[Introduction](docs/en/introduction.md) · [Quick start](docs/en/quickstart.md) · [User guide](docs/en/product.md) · [Architecture](docs/en/architecture.md) · [Development](docs/en/development.md) · [Testing](docs/en/testing.md) · [Deployment](docs/en/deployment.md) · [Known limitations](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

Build the local handbook with `npm install --ignore-scripts` then `npm run docs:build`. Open `site/index.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.

## Review build

Use `codex/flow-release` for the private candidate. Read [progress](PROGRESS.md), the [release checklist](RELEASE-CHECKLIST.md) and [verification record](docs/TEST-EVIDENCE.md). Both migrations are checked in. Test only with synthetic records until deployment gates pass.
