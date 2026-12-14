# Known limitations

A late request stays open. The stage time zone defaults to Asia/Muscat. Currency codes are validated for shape only. Approval initiates no payment.

## Access boundary

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path.

The dashboard shows up to 100 recent personal records. Check authorization for each detail view.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)

## Operational limits

Unanimity supports two named seats. Role and unit steps require both the saved reviewer list and current eligibility. Before upgrading, back up the database and stop old API and scheduler instances. DbMigrator apply records the currently eligible group for active versions and versions with pending, draft or returned requests. The original roster cannot be reconstructed. Missing staff or a foreign unit stops the backfill. Restore eligible staff or resolve cross-unit requests under the old deployment, then retry. No existing reviewer list is refreshed. Do not roll back to a server that ignores saved lists while those versions are in use. A claim can expire while the page is open. Refresh before acting on old details. The assignment display uses identifiers. Set an IANA zone on each stage. If a retired version is unavailable to the personal list, its summary falls back to Muscat. Deadlines never complete purchases. Neither an external mail delivery guarantee nor payment processing is included.
