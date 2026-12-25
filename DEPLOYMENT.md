# Ashkan Nabz v4.5.0 — Deployment Guide

## Historical upgrade from v3.5.0 to v3.6.0
1. Take a verified SQL Server backup and test restore capability.
2. Put the application in maintenance mode / stop API writes.
3. Execute `backend/sql/upgrade-v3.6.sql` against `NabzDb`.
4. Deploy the new API and frontend images.
5. Verify `/api/health`, `/api/polls`, `/polls`, admin sign-in and a test poll vote.
6. Re-enable traffic and monitor API logs, SQL errors and HTTP 429 responses.

## Docker Compose
- Copy `.env.example` to `.env`.
- Generate independent high-entropy values for `MSSQL_SA_PASSWORD`, `NABZ_JWT_KEY` (at least 32 random bytes) and `NABZ_VISITOR_SALT`.
- Set `NABZ_PUBLIC_ORIGIN` to the public HTTPS origin.
- Run `docker compose up --build -d`.
- Configure TLS at a trusted reverse proxy/load balancer in front of port 8088. The API trusts forwarded headers from the standard Docker private bridge range; if your deployment uses a different proxy subnet, configure that subnet explicitly in `Program.cs`. Do not expose SQL Server publicly.
- Persist `nabz_sql_data` and `nabz_uploads`; include both in backup/restore procedures.

## Backup / restore
Backup the database using SQL Server native full backups and store encrypted copies off-host. Back up the `nabz_uploads` volume separately. A recovery test must restore both the database and uploaded files to a clean environment and verify representative article images and media references.

## Automated tests
Run `dotnet test backend/src/Nabz.sln` to execute poll input-validation tests. The project currently includes focused API validation unit tests; broader end-to-end coverage should be expanded before a high-traffic production launch.

## Smoke tests
Run `scripts/smoke-test.ps1`. The script checks API health, the public polls endpoint and the frontend HTTP response. Also perform a manual admin poll create/vote/results/delete cycle after deployment.

## Security checklist
- Replace all sample secrets; keep `.env` out of source control.
- Terminate HTTPS at the edge and forward the original scheme/IP to Nginx/API.
- Restrict SQL Server network access and rotate the SA password.
- Use a production-grade secret store, database backups, monitoring and log retention.
- Visitor-based poll uniqueness is a friction mechanism, not strong identity verification.
- Apply SQL upgrade scripts only after backup; `EnsureCreated` does not evolve an existing database schema.


## Upgrade to v3.7.0
1. Back up `NabzDb`.
2. Run `backend/sql/upgrade-v3.7.sql` in SQL Server Management Studio.
3. Deploy the API and frontend using the existing v3.6 deployment process.
4. Verify reader registration, login, profile update, follow/unfollow, notification read-state and recommendation endpoints.
5. Payment gateway credentials are not included. Subscription orders remain pending until a real provider integration and verified server-side callback are implemented.


## Upgrade from v3.6.0 to v3.7.0
1. Take and verify a SQL Server backup.
2. Stop API writes or enable maintenance mode.
3. Run `backend/sql/upgrade-v3.7.sql` against `NabzDb`.
4. Deploy the updated API and frontend.
5. Verify reader registration/login, profile editing, follow/unfollow, notification read-state and recommendation responses.
6. Create a test premium-only article and verify its body is hidden for anonymous/non-paid users.
7. Do not treat pending subscription orders as payments. Configure a real payment provider and validate signed server-side callbacks before enabling paid access.


## v3.8 payment and AI environment
Configure `ZARINPAL_MERCHANT_ID`, `ZARINPAL_SANDBOX`, `ZARINPAL_CALLBACK_URL`, `NABZ_FRONTEND_RETURN_URL`, `OPENAI_API_KEY`, and `OPENAI_MODEL` in the deployment secret store or `.env` (do not commit secrets). The API callback must be reachable over HTTPS. Run `backend/sql/upgrade-v3.8.sql` after taking a database backup. AI is optional; leaving its key blank disables AI features without affecting core functionality.


## Upgrade from v3.7.0 to v3.8.0
1. Take and verify a full SQL Server backup.
2. Stop API writes or enable maintenance mode.
3. Run `backend/sql/upgrade-v3.8.sql` against `NabzDb`.
4. Configure Zarinpal credentials and public HTTPS callback URL in the deployment secret store. Keep sandbox enabled until a complete test payment has been verified.
5. Optionally configure the AI provider key and model; keep it blank to disable AI.
6. Deploy API and frontend, then verify registration, coupon creation, payment request, server-side payment verification, subscription expiry and premium article gating.
7. Verify payment reconciliation against provider reference IDs before opening payments to all members.


## v3.9 semantic assistant

1. Back up SQL Server and run `backend/sql/upgrade-v3.9.sql`.
2. Set the API secret `AI__ApiKey` and the chat-completions settings. For Docker Compose, set `OPENAI_EMBEDDINGS_URL` (default `https://api.openai.com/v1/embeddings`) and `OPENAI_EMBEDDING_MODEL` (default `text-embedding-3-small`) in `.env`; Compose maps them to the API configuration.
3. Sign in as Admin or Editor, open `/admin`, and run article indexing. Indexing processes up to 10 unindexed or updated published articles per request; repeat until all published content is indexed.
4. Verify `/assistant` semantic search and Q&A using published test articles. Re-index after article edits; schedule incremental indexing before a production launch.
5. Keep provider keys server-side. Article text is sent to the configured AI provider for embedding and, when asking questions, for answer generation. Update the privacy notice and obtain any required consent before enabling this in production.

The current vector index stores JSON vectors in SQL Server and computes cosine similarity in the API. It does not use a native SQL vector index and should be load-tested before indexing a large archive.


## Ashkan Nabz v4.0.0 upgrade

1. Back up the SQL Server database `NabzDb`.
2. Run `backend/sql/upgrade-v4.0.sql` in SQL Server Management Studio.
3. Deploy the new API and frontend. JWT issuer/audience have changed to `AshkanNabz.Api` and `AshkanNabz.Web`; users must sign in again after deployment.
4. A user with an active individual subscription can create one family group (5 people including owner) or organization group (20 people including owner). Add existing members by account email in `/account` → `اشتراک گروهی`.
5. Verify premium article access as owner, group member, expired group member and removed member.

The group feature shares the owner's current premium entitlement; it does not create separate group billing or prorated refunds. Existing accounts must already be registered.


## v4.1.0 — Wallet, group plans, referrals and campaigns

1. Back up the SQL Server database before upgrading.
2. Run `backend/sql/upgrade-v4.1.sql` once. The migration adds the wallet ledger, wallet top-up orders, referral redemptions, campaign storage and referral-code index. It also treats addresses submitted through the explicit newsletter opt-in form as opted-in.
3. Configure the Zarinpal callback base URL as `https://api.your-domain.tld/api/payments/zarinpal/callback`; wallet top-ups use the sibling `/wallet-callback` route. Both routes must be publicly reachable over HTTPS in production.
4. Configure SMTP (`EMAIL_SMTP_HOST`, `EMAIL_SMTP_PORT`, `EMAIL_SMTP_ENABLE_SSL`, `EMAIL_SMTP_FROM`, `EMAIL_SMTP_USERNAME`, `EMAIL_SMTP_PASSWORD`) before sending campaigns. In v4.1.0 campaigns were sent synchronously; v4.2.0 moves delivery to a durable background queue. Campaigns remain plain-text and are limited to confirmed newsletter opt-ins.
5. Review the six subscription prices in `SubscriptionPlans` / `.env` before launch. The included amounts are examples in IRR, not a pricing recommendation.

Wallet balances are derived from append-only `WalletTransactions`; never update or delete ledger rows manually. Corrections must be represented by a compensating transaction. Referral rewards are issued after the referred account's first successfully paid subscription order.

Newsletter campaign emails are plain-text and include a unique unsubscribe link. The public API base URL must be configured over HTTPS; unsubscribed contacts are excluded from later campaigns. Existing newsletter records are treated as opted-in based on the prior explicit subscribe form, unless already marked unsubscribed.

Admin wallet refund credits are compensating ledger entries only. The external payment-provider refund must be performed and verified separately before recording the corresponding wallet credit.


## Ashkan Nabz v4.1.0 — deployment checklist

1. Back up `NabzDb`, deploy the v4.1.0 binaries/source, then run `backend/sql/upgrade-v4.1.sql` once. The script is designed to be re-runnable for the objects it creates and installs a SQL trigger that blocks UPDATE/DELETE on wallet ledger rows.
2. Set `NABZ_PUBLIC_API_BASE_URL` to the public HTTPS API origin. Newsletter campaign emails contain a unique unsubscribe link.
3. Configure SMTP credentials through secret environment variables; never commit them. Campaigns are plain-text and queued for background processing in v4.2.0.
4. Configure all six `SUBSCRIPTION_*_RIAL` prices after commercial review. These values are sample defaults.
5. Wallet top-ups require Zarinpal sandbox/production credentials and the public wallet callback endpoint. Test top-up, duplicate callback, insufficient wallet balance, wallet-paid subscription, and callback replay before launch.
6. For a refund, process the actual provider refund first. The admin finance form only records the matching credit to the member wallet; it does not call a provider refund API.


## Ashkan Nabz 4.2.0 — Operations Worker

1. Take a full SQL Server backup.
2. Execute `backend/sql/upgrade-v4.2.sql` against the existing `NabzDb` database.
3. Deploy the API and web containers from the same release. `OperationsWorker` runs inside the API process; do not run a separate worker executable.
4. Configure SMTP host, port, TLS, sender, credentials and a public HTTPS `Email:PublicApiBaseUrl`. Campaign requests now enqueue durable database jobs; monitor them at `/admin/operations`.
5. The readiness probe is `GET /api/health/ready`. The response includes database connectivity only; it is not a full external dependency probe.
6. Mobile clients can use authenticated `/api/v1/mobile/me` and `/api/v1/mobile/notifications`.

Subscription reminders are in-app notifications only. No recurring payment is initiated: the current payment provider integration does not retain a mandate/payment token for off-session charging. SMTP delivery is best-effort; per-recipient delivery records reduce duplicate sends after restarts, but SMTP cannot provide strict exactly-once delivery if the remote server accepts a message and the API process crashes before persisting the success record.


## Ashkan Nabz v4.3.0 — Organization & Mobile API

1. Take and verify a full SQL Server backup before deployment.
2. Run `backend/sql/upgrade-v4.3.sql` once. Existing organization members receive the default `Member` role.
3. Deploy the API and frontend together. The organization workspace is available at `/organization`.
4. Owners and managers can create invitations. The API returns a one-time invitation token; only its SHA-256 hash is stored. Share the generated link with the intended email recipient using a trusted channel. The recipient must sign in with the same email address to accept. Automatic invitation email delivery is not included in this release.
5. Only the organization owner can promote or demote managers and view invoices. Managers can invite ordinary members and remove ordinary members, but cannot manage other managers.
6. Organization invoices are created when a paid organization subscription order is fulfilled by the verified payment callback. Free/coupon-zero orders may not receive an invoice automatically.
7. Mobile v1 endpoints now include paginated stories, categories, story details and subscription status. Verify premium article content is withheld for unauthenticated or non-entitled readers.
8. Run `dotnet test backend/src/Nabz.sln`, exercise invite acceptance with matching and mismatched emails, test capacity limits under concurrent requests, and verify invoices after a sandbox payment before production.

The organization invitation link contains a bearer-like secret and should be treated as confidential. It expires after seven days and can only be accepted by a signed-in account whose email matches the invitation.


## Ashkan Nabz v4.4.0 — Support & Organization Analytics

1. Back up `NabzDb`.
2. Execute `backend/sql/upgrade-v4.4.sql` against the existing v4.3.0 database.
3. Deploy the v4.4.0 API and frontend together.
4. Verify authenticated member ticket flows at `/support`.
5. Verify the admin ticket workspace at `/admin/support` and API under `/api/admin/support/tickets` with an Admin JWT.
6. Verify organization analytics and owner-only invoice print access at `/organization`.

The invoice print page is HTML and relies on the browser's Print / Save as PDF function. The support API supports text-only ticket messages; file attachments are added in v4.5.0. Organization invitation emails are added in v4.5.0 when SMTP is configured.


## Ashkan Nabz v4.5.0 — Secure Support Files & Transactional Email

1. Take and verify a full SQL Server backup.
2. Execute `backend/sql/upgrade-v4.5.sql` against the v4.4.0 `NabzDb` database.
3. Configure `EMAIL_SMTP_HOST`, `EMAIL_SMTP_PORT`, `EMAIL_SMTP_ENABLE_SSL`, `EMAIL_SMTP_FROM`, `EMAIL_SMTP_USERNAME`, `EMAIL_SMTP_PASSWORD`, `EMAIL_SUPPORT_ADDRESS`, and `PDF_CHROMIUM_PATH` in the API environment. Set `NABZ_PUBLIC_ORIGIN` to the public frontend origin; it is used to construct organization invitation links.
4. Deploy the API and frontend together. The API queues transactional messages for new support tickets, customer replies, support replies, and organization invitations. Jobs use the existing SQL-backed worker and retry with exponential backoff. An email job is queued only when SMTP host/from and a valid recipient are configured.
5. Persist and back up the `nabz_support_attachments` Docker volume alongside `nabz_uploads` and SQL Server. For non-Docker deployments, back up `backend/src/Nabz.Api/App_Data/support-attachments` (relative to the API content root). Files are stored outside `wwwroot` and are only served through authenticated owner/admin endpoints.
6. Allowed attachment types: PDF, PNG, JPG/JPEG, TXT, DOCX and XLSX; maximum size 10 MB. File extension and basic file signatures are checked. This is not a malware scanning service; production deployments should add antivirus scanning and storage quotas.
7. Organization analytics can be exported as UTF-8 CSV with BOM for Excel. Invoice PDFs are generated server-side with headless Chromium; the API Docker image installs Chromium and Noto Arabic fonts. For Windows development, set `Pdf:ChromiumPath` to the local Chrome/Chromium executable path.
8. Test SMTP delivery, retry behavior, invite link acceptance, unauthorized attachment download, oversized/invalid uploads, and recovery of both SQL data and the private attachment volume before production.
