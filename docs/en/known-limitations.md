# Known limitations

A late request stays open. The stage time zone defaults to Asia/Muscat. Currency codes are validated for shape only. Approval initiates no payment.

## Access boundary

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path.

The dashboard shows up to 100 recent personal records. Check authorization for each detail view.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)

## Operational limits

Unanimity supports two named seats. Role and unit queues resolve live membership. A claim can expire while the page is open. Refresh before acting on old details. The assignment display uses identifiers. Set an IANA zone on each stage. If a retired version is unavailable to the personal list, its summary falls back to Muscat. Deadlines never complete purchases. Neither an external mail delivery guarantee nor payment processing is included.
