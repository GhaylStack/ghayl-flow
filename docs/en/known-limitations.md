# Known limitations

The date follows the browser calendar. A late request stays open. The currency code is checked for shape only. Approval initiates no payment.

## Access boundary

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path.

The dashboard shows up to 100 recent personal records. Check authorization for each detail view.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)
