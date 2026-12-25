# Changelog — Ashkan Nabz

## 4.5.0
- Added private support-ticket attachment storage with 10 MB limit, extension allowlist and basic file-signature checks.
- Added owner-only and admin-only authenticated attachment download endpoints; files are stored outside the public web root.
- Added queued transactional email delivery for new tickets, customer replies, support replies and organization invitations.
- Added exponential retry scheduling for transactional email jobs using the existing durable background-job table.
- Added SQL Server upgrade script `upgrade-v4.5.sql` and persistent Docker volume for private attachments.
- Added SMTP/support inbox and public frontend URL configuration examples.
- Added server-generated PDF invoice downloads using headless Chromium with Noto Arabic fonts for Persian rendering; browser print view remains available as a fallback.


## 4.4.0
- Added authenticated customer support tickets and threaded replies.
- Added admin support-ticket endpoints for triage, replies and status updates.
- Added in-app notifications for customer replies from support staff.
- Added organization usage analytics and print-friendly invoice pages.
- Added SQL Server upgrade script `upgrade-v4.4.sql`.

## 4.3.0
- Added organization dashboard, invitation acceptance, member roles and owner invoices.
- Added organization invitation token hashing and expiry.
- Added mobile v1 story listing, categories, story detail and subscription status.
- Added SQL Server upgrade script `upgrade-v4.3.sql`.

# Changelog

## 4.2.0 — Operations & Scale
- Added durable database-backed background job queue.
- Moved email campaign sending to a hosted worker.
- Added per-recipient delivery records and idempotent skip for already-sent recipients.
- Added subscription expiry reminder notifications (7-day, 1-day, expired).
- Added versioned mobile API endpoints for profile and notifications.
- Added admin operations monitoring page and API.
- Added readiness endpoint and request correlation ID.
- Added SQL upgrade script `backend/sql/upgrade-v4.2.sql`.
