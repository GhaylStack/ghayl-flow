<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-flow/index.en.html"><img src="branding/showcase/cover.svg" width="100%" alt="Ghayl Flow — Workflow approvals"></a>
</p>

<p align="center"><strong>See where a request is waiting.</strong><br>
Follow a purchase from draft to decision. See the current step, its deadline and who can act during an absence, without chasing an email thread.</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-flow/index.en.html#case"><strong>Try the scenario →</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip"><strong>Download source ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-flow/index.en.html#start"><strong>Run locally →</strong></a>
  · <a href="https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip.sha256">SHA-256</a>
</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-flow/index.en.html#modules">Features</a> ·
  <a href="https://ghaylstack.github.io/ghayl-flow/index.en.html#records">Sample records</a> ·
  <a href="https://ghaylstack.github.io/ghayl-flow/index.en.html#architecture">Architecture</a> ·
  <a href="https://ghaylstack.github.io/ghayl-flow/docs/en/">Developer handbook</a> ·
  <a href="START-HERE.md">Offline setup</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-flow/actions/workflows/ci.yml"><img alt="Product CI" src="https://github.com/GhaylStack/ghayl-flow/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/GhaylStack/ghayl-flow/actions/workflows/compose-acceptance.yml"><img alt="Compose acceptance" src="https://github.com/GhaylStack/ghayl-flow/actions/workflows/compose-acceptance.yml/badge.svg?event=pull_request"></a>
  <a href="https://github.com/GhaylStack/ghayl-flow/actions/workflows/pages/pages-build-deployment"><img alt="Pages deployment" src="https://github.com/GhaylStack/ghayl-flow/actions/workflows/pages/pages-build-deployment/badge.svg?branch=main"></a>
</p>

<p align="center"><strong>English</strong> · <a href="README.ar.md">العربية</a> · <a href="RELEASE-CHECKLIST.md">Release checklist</a></p>

## Explore Ghayl Flow

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-flow/index.en.html#tour">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="site/showcase/desktop-en-dark.png">
      <img src="site/showcase/desktop-en-light.png" width="100%" alt="Ghayl Flow · Workflow approvals">
    </picture>
  </a>
</p>

<p align="center">
  <a href="site/showcase/desktop-en-light.png">English</a> ·
  <a href="site/showcase/desktop-ar-light.png">العربية</a> ·
  <a href="docs/en/architecture.md">Architecture</a>
</p>

Use **Admin** for tenant settings and **Dashboard** for daily work. Open `/flow` after signing in.

### Try it in your browser

**[Maintenance renewal](https://ghaylstack.github.io/ghayl-flow/index.en.html#case)** · A maintenance renewal for OMR 4,800 needs a purchasing decision. See how active delegation changes who can review it and what the path records.

[Additional exercise](https://ghaylstack.github.io/ghayl-flow/index.en.html#example). Change the finance threshold. Watch which purchases need a second review, including a request exactly at the threshold. Reset to start again. The sample uses fictional data and needs no account.

### First task after local setup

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

Download the [2026.12 source](https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip) and its [checksum](https://github.com/GhaylStack/ghayl-flow/releases/download/source-2026.12/ghayl-flow-2026.12-source.zip.sha256). [Verify the ZIP](START-HERE.md) before extraction.

Extract the ZIP into a short path. Open `site/index.en.html` for the offline demo. To start the full application, use an isolated development environment. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers. The bundled guide reflects the release. The [newer scenario](https://ghaylstack.github.io/ghayl-flow/index.en.html#case) is available online.

Start Docker first. Before upgrading, back up persistent data and keys and review the [database ownership instructions](deploy/docker/README.md).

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

The [2026.12 source release](https://github.com/GhaylStack/ghayl-flow/releases/tag/source-2026.12) passed seven isolated checks, including database permissions and a write after restore. Site integrations, physical devices and live infrastructure were outside their scope.

[Application tests](https://github.com/GhaylStack/ghayl-flow/actions/runs/49370322250) · [Deployment and recovery](https://github.com/GhaylStack/ghayl-flow/actions/runs/49370322237)

[GitHub Actions](https://github.com/GhaylStack/ghayl-flow/actions) · [Acceptance criteria](docs/ACCEPTANCE.md) · [Historical test notes](docs/TEST-EVIDENCE.md) · [Release checklist](RELEASE-CHECKLIST.md)

Use synthetic records. Review the deployment checklist before connecting real data.

Before deployment, review the [known limitations](KNOWN-LIMITATIONS.md) and the [HTTPS deployment guide](docs/DEPLOY-HTTPS.md). Validate secrets, backups and recovery on the target system.

## Documentation and community

| I want to… | Go to |
| --- | --- |
| Start or troubleshoot | [Introduction](docs/en/introduction.md) · [Quick start](https://ghaylstack.github.io/ghayl-flow/docs/en/quickstart/) · [Windows guide](docs/WINDOWS-LOCAL.md) |
| Use the app | [User guide](docs/en/product.md) · [Online handbook](https://ghaylstack.github.io/ghayl-flow/docs/en/) |
| Develop and test | [Development](docs/en/development.md) · [Testing](docs/en/testing.md) |
| Deploy and recover | [Deployment](docs/en/deployment.md) · [Progress](PROGRESS.md) |
| Report a problem | [Issues](https://github.com/GhaylStack/ghayl-flow/issues) · [Security](SECURITY.md) |

Build the local handbook with `npm ci --ignore-scripts` then `npm run docs:build`. Open `site/index.en.html`.

[Competitor research](docs/research/competitors.md) · [Historical test notes](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[MIT license](LICENSE) · [NOTICE](NOTICE) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
