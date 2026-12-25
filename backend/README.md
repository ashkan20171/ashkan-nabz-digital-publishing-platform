Backend documentation: see the project root README.md. Open `Nabz.sln` in Visual Studio 2022.


### Upgrade to v3.3
Run `sql/upgrade-v3.3.sql` once against the existing v3.2 database after taking a backup. This creates workflow, notification and editorial audit columns/tables. The app uses `EnsureCreated` only for fresh development databases; it does not upgrade existing databases automatically.

### Editorial workflow API
- `GET /api/editorial/mine` — current user's articles (Admin/Editor see all)
- `GET /api/editorial/queue` — pending articles (Admin/Editor)
- `POST /api/editorial/stories` — create a draft (Admin/Author/Reporter)
- `PUT /api/editorial/stories/{id}` — update owned Draft/ChangesRequested story
- `POST /api/editorial/stories/{id}/submit` — submit for review
- `POST /api/editorial/stories/{id}/review` — approve, request changes or reject (Admin/Editor)
- `GET /api/editorial/notifications` and `PATCH /api/editorial/notifications/{id}/read`
- `GET /api/editorial/reports` and `GET /api/editorial/stories/{id}/history` (Admin/Editor)


### Ashkan Nabz v4.1.0
Run `sql/upgrade-v4.1.sql` against the existing database after a backup. It adds wallet ledger/top-up tables, referral redemptions, campaign storage, referral and unsubscribe tokens, and a trigger protecting wallet transactions from UPDATE/DELETE. Configure SMTP, public API URL, subscription prices and Zarinpal secrets outside source control.


## v4.2.0 Operations

Run `../sql/upgrade-v4.2.sql` after taking a database backup. Email campaign sending is queued in SQL Server and processed by the hosted `OperationsWorker` in the API process. Monitor `/api/admin/operations/jobs` (Admin role required). Subscription expiry reminders are in-app notifications; automatic charging is intentionally not enabled. The versioned mobile API starts at `/api/v1/mobile`.


## v4.3.0 Organization and Mobile API

Run `../sql/upgrade-v4.3.sql` against the existing database after a verified backup. Organization invitations are accepted by matching signed-in email; only token hashes are persisted. Organization invoices are created during successful paid order fulfillment. Mobile v1 exposes paginated stories, categories, story detail and subscription status.

- Invoice PDF downloads use `/api/organization/invoices/{id}/pdf`; verify Chromium can launch in the API container and keep its executable path configured.


### Ashkan Nabz v4.5.0
- Run `sql/upgrade-v4.5.sql` against the v4.4.0 database after a full backup.
- Private support attachments are stored in `App_Data/support-attachments`, outside `wwwroot`; use the `nabz_support_attachments` Docker volume and include it in backups.
- Allowed file types: PDF, PNG, JPG/JPEG, TXT, DOCX and XLSX, maximum 10 MB. Basic signature checks are applied; malware scanning is not included.
- Configure SMTP plus `Email:Support:Address` and `App:FrontendBaseUrl` to enable queued ticket and organization invitation emails.
- Organization invoice PDF downloads use `/api/organization/invoices/{id}/pdf` and headless Chromium. The API Dockerfile installs Chromium and Noto Arabic fonts; Windows development should configure `Pdf:ChromiumPath` to Chrome/Chromium.
- Organization report export is available at `/api/organization/analytics/export.csv` (owner/manager).
