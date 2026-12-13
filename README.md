<p align="center">
  <a href="http://localhost:21423/?lang=en"><img src="branding/showcase/cover.svg" width="100%" alt="Ghayl Flow — Workflow approvals"></a>
</p>

<p align="center"><strong>Follow a purchase through every decision.</strong><br>
A requester can submit a purchase and follow decisions in sequence. A reviewer can see the exact path version used.</p>

<p align="center">
  <a href="http://localhost:21420/login?culture=en-US"><strong>Open the local trial →</strong></a> ·
  <a href="docs/en/quickstart.md"><strong>Run locally →</strong></a>
</p>

<p align="center">
  <a href="http://localhost:21423/?lang=en">Product site</a> ·
  <a href="docs/en/product.md">Product tour</a> ·
  <a href="http://localhost:21423/docs/en/">Local handbook</a> ·
  <a href="DEVELOPMENT.md">Developer guide</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-flow/actions/workflows/ci.yml"><img alt="Product CI" src="https://github.com/GhaylStack/ghayl-flow/actions/workflows/ci.yml/badge.svg?branch=codex%2Fflow-release"></a>
</p>

<p align="center"><strong>English</strong> · <a href="README.ar.md">العربية</a> · <a href="RELEASE-CHECKLIST.md">Private development build</a></p>

## Explore Ghayl Flow

[![Ghayl Flow · Workflow approvals](site/showcase/en.webp)](site/showcase/en.webp)

<p align="center">
  <a href="site/showcase/en.webp">English</a> ·
  <a href="site/showcase/ar.webp">العربية</a> ·
  <a href="docs/en/architecture.md">Architecture</a>
</p>

Use **Admin** for tenant settings and **Dashboard** for daily work. Open [`/flow`](http://localhost:21420/flow) after signing in.

### Try it in your browser

The local trial links work while the trial services are running on this computer. Sign in with a test account and use synthetic data only.

Request a purchase of OMR 12.750. Confirm a reviewer must explain a rejection and that the decision appears in history.

## What you can do

| Capability | What to try |
| --- | --- |
| Approval paths | See the version that governs a purchase |
| Review queue | Find eligible requests in deadline order |
| Delegation | Limit reviewer coverage to a date range |
| Group work | Claim a task for up to 30 minutes |
| Decisions | Check who acted, when and on which revision |

[User guide](docs/en/product.md) · [Current limits](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

### From purchase request to decision

A late request stays open. The stage time zone defaults to Asia/Muscat. Currency codes are validated for shape only. Approval initiates no payment.

![From purchase request to decision · Path · Draft · Submission · Decision · History](branding/showcase/request.svg)

## Architecture

![Admin, Dashboard and optional Mobile connect to the ASP.NET Core API](branding/showcase/system.svg)

Both web applications use an ASP.NET Core 11 API with tenant isolation and permission checks. PostgreSQL stores application data, Valkey provides caching, and RustFS stores files. Aspire coordinates local development.

[Explore the architecture](docs/en/architecture.md)

## Get started · Ghayl Flow

### 1. Prepare your workspace

Use the prepared checkout with the generated solution and migration. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

Start Docker first. Back up persistent data and keys before upgrading.

### 2. Check and run the source checkout

From the repository root in PowerShell, run the preflight, then start Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/flow` · Check the assigned port in Aspire.

### 3. Set up access

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path.

`Permissions.Workflows.Request`

## Release quality

[GitHub Actions](https://github.com/GhaylStack/ghayl-flow/actions) · [Acceptance criteria](docs/ACCEPTANCE.md) · [Test evidence](docs/TEST-EVIDENCE.md) · [Release checklist](RELEASE-CHECKLIST.md)

Use `codex/flow-release` for the private candidate. Read [progress](PROGRESS.md), the [release checklist](RELEASE-CHECKLIST.md) and [verification record](docs/TEST-EVIDENCE.md). Both migrations are checked in. Test only with synthetic records until deployment gates pass.

Before deployment, review the [known limitations](KNOWN-LIMITATIONS.md) and the [HTTPS deployment guide](docs/DEPLOY-HTTPS.md). Validate secrets, backups and recovery on the target system.

## Documentation and community

| I want to… | Go to |
| --- | --- |
| Start or troubleshoot | [Introduction](docs/en/introduction.md) · [Quick start](docs/en/quickstart.md) · [Windows guide](docs/WINDOWS-LOCAL.md) |
| Use the app | [User guide](docs/en/product.md) · [Local handbook](http://localhost:21423/docs/en/) |
| Develop and test | [Development](docs/en/development.md) · [Testing](docs/en/testing.md) |
| Deploy and recover | [Deployment](docs/en/deployment.md) · [Progress](PROGRESS.md) |
| Report a problem | [Issues](https://github.com/GhaylStack/ghayl-flow/issues) · [Security](SECURITY.md) |

Build the local handbook with `npm install --ignore-scripts` then `npm run docs:build`. Open `site/index.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[MIT license](LICENSE) · [NOTICE](NOTICE) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
