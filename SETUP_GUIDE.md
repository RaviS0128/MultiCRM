# Agency CRM (ASP.NET Web Forms + C# + MSSQL) - multi-company (SaaS) version 8

## Requirements
Windows, Visual Studio (ASP.NET and web development workload), .NET Framework 4.8, SQL Server (Express is fine), SSMS.

## Steps to run
1. In SSMS run the whole of `Database.sql` (only once), then `Upgrade-v2.sql`, `Upgrade-v3.sql`, `Upgrade-v4.sql`, `Upgrade-v5.sql`, `Upgrade-v6-English.sql`, `Upgrade-v6.sql`, `Upgrade-v7-saas.sql` and finally `Upgrade-v8.sql`, in that order.
   **If you already run v7:** run only `Upgrade-v8.sql` (adds inventory, payroll, saved reports and the AI switch; safe to run again).
   **If you already run v6:** do not run `Database.sql` again. Run only `Upgrade-v7-saas.sql`. It moves all your existing data into the first company and prints that company's code (note it down).
   Keep your own `Web.config` and add `SuperAdminEmail`, `SuperAdminPassword` and `SiteUrl` (see Version 7 below). Facebook/Instagram/WhatsApp tokens move from Web.config to each company's Settings > Integrations.
2. Visual Studio > File > Open > **Web Site** > choose this folder. (This is a Web Site project; there is no .csproj.)
3. `Web.config`: set your server name in the connection string, then `SuperAdminEmail`, `SuperAdminPassword` (8+), `AppSecret` (any long word while testing) and `DemoMode=true`.
4. Right-click `SuperLogin.aspx` > Set As Start Page > F5. Log in with SuperAdminEmail / SuperAdminPassword, create your first company, and use the code, email and temporary password shown to sign in at `Login.aspx`.
5. In that company: Settings > Integrations > enter a Facebook Page ID (any number while testing). Then test from PowerShell: `.\test-webhook.ps1 -Url http://localhost:PORT/Webhook.ashx -Secret <AppSecret> -PageId <that Page ID> -Type facebook` (then `instagram`, `leadad`). Refresh the Leads page.

## Main menus
- **Settings**: business / GSTIN / bank details, auto refresh seconds (0 = off)
- **Services**: the admin adds services and rates; pick them from the dropdown in quotations and invoices
- **Invoices**: create from a lead page or a quotation
- **Payments**: open an invoice to record a payment
- Auto refresh works on the Leads list and the lead chat

## Conversion report and bulk WhatsApp
1. Add the number to the WhatsApp Business Platform (Cloud API). In the company's Settings > Integrations enter the WhatsApp phone number ID and the permanent token.
2. Webhook: the same `Webhook.ashx`; subscribe to the WhatsApp **messages** field. The App Secret must match `AppSecret`.
3. Create a template in WhatsApp Manager and get it approved. Include a line such as "Reply STOP to unsubscribe". Enter the same language code as the template (for example `en`, `en_US`).
4. If you need a variable, use only one, `{{1}}` in the body (lead name). Templates with header or button variables are not supported.
5. In the CRM: Conversion > select leads > record opt-in if needed > send. Record opt-in only for people who really agreed.
6. Keep the Campaign page open while sending. "Accepted" means Meta took the message; Delivered / Read / Failed arrive through the webhook. A row stuck on "Sending" is not sent again.
7. With DemoMode=true no message leaves the system (status "Demo").
- If a customer replies "STOP", "UNSUBSCRIBE" or "BAND", opt-out is applied automatically.

## v4 features
- Dashboard (after login), Pipeline board, Customers, Import (admin), Quick replies
- On the lead page: priority, tags, lost reason, files, history and duplicate warning
- History does not record who made the change
- Files are stored in `App_Data/uploads`: give the IIS user write permission there and back it up along with the database

## Email setup
Set `SmtpHost`, `SmtpPort` (587), `SmtpUser`, `SmtpPassword`, `SmtpFrom`. Gmail / Google Workspace need an App Password, not your normal password.
SSL on port 465 is not supported by this code; use 587 (STARTTLS). Email is send-only; incoming email does not appear in the CRM.

## SMS setup (India)
1. Choose an SMS provider. Register your business, sender header and every template on DLT.
2. `Web.config`: put the provider's API address in `SmsUrl`. For POST also set `SmsBody`; for GET leave it empty.
   Placeholders: `{phone}` (91XXXXXXXXXX), `{message}`, `{templateid}`. If the API key goes in a header, use `SmsHeaderName` / `SmsHeaderValue`.
   In Web.config write `&` as `&amp;` and `"` as `&quot;`.
3. CRM > SMS templates: enter the same approved text and DLT ID.
4. "Sent to API" does not guarantee delivery; check the provider's response in the record. Send the first SMS to your own number.

## Targets and tickets
The admin sets each member's monthly target under Targets. Create support tickets from the Tickets menu or a lead page.
For leads won before v5, the Won date was estimated from their last update.

## Version 6 additions
1. **Permissions.** Team > Edit. Admins can do everything. For an agent, tick what they may use: *See all leads*, *Customers*, *Quotations/invoices/payments/services*, *Reports/conversion/targets*, *WhatsApp campaigns*, *Import and export*. Without *See all leads* an agent sees only their own leads. Existing agents keep Customers, Billing and Reports. Settings, Team, SMS templates, quick-reply management, targets and cancelling invoices stay admin-only.
2. **Notifications.** The bell shows unread items: new lead assigned to you, a lead reassigned to you, and follow-ups that are due. Tick *Also email members* in Settings to send the same alerts by email (needs the SMTP keys and `DemoMode=false`).
3. **Audit log.** Admin > Audit log shows who did what (logins, stage and owner changes, quotations, invoices, payments, PDF downloads and emails, settings, team changes, imports, exports, campaigns) with filters.
4. **PDF and email.** Open an invoice or quotation: *Download PDF* or *Email PDF to client*. Emails are recorded in the lead's communication history.
5. **Password reset.** Set `SiteUrl` in Web.config (for example `https://crm.example.com`, no trailing slash). Then *Forgot password?* on the login page emails a one-hour, single-use link. Without `SiteUrl`, or with `DemoMode=true`, no email goes out; an admin can set a new password from Team > Edit.

## Version 7: many companies on one system (SaaS)
**How it works**
- You are the platform owner (Super Admin). Each client company gets its own **company code**, its own admin login, its own team, leads, invoices, settings and files.
- Separation is enforced by SQL Server itself (row-level security): every table has a `TenantId`, and each database connection is locked to one company, so a bug or a missing filter in a page cannot show another company's rows. If no company is selected, nothing is visible.
- Facebook / Instagram / WhatsApp: you run **one** Meta app (its `VerifyToken` and `AppSecret` stay in Web.config). Each company connects its own Page / Instagram account / WhatsApp number in Settings > Integrations; the webhook sends every event to the company that owns that Page ID, Instagram ID or phone number ID. A Page can belong to only one company.

**Adding a client**
1. Open `/SuperLogin.aspx` and sign in.
2. Companies > Add company: company name, contact person, the client admin's email, phone, and an optional "access until" date.
3. The screen shows the **company code, login page, admin email and a temporary password once**. Print it or copy it and give it to the client.
4. The client opens `Login.aspx`, enters company code + email + password, and must choose their own password first.
5. Edit a company to suspend it (nobody can log in; enquiries are ignored), change the end date, or issue a new temporary admin password.

**Good to know**
- Company code + email + password are all required to log in. Wrong codes get the same message as wrong passwords.
- Email (SMTP) and SMS gateway settings are shared by the whole platform (Web.config). Password reset mails and alerts are sent from your SMTP address.
- Set `SiteUrl` so the login page address appears on the credential slip and in reset emails; the reset link includes the company code.
- Take regular SQL Server backups: one database holds every client. Restoring it restores all companies together.
- SQL Server 2016 or newer is required (row-level security).
- Quotation numbers (Q-n) come from one counter shared by all companies, so a company sees gaps. Invoice numbers are separate per company.
- Test before selling: create two companies, add a lead in each, and confirm each login sees only its own data.

**Three ways for a company to connect Facebook / Instagram** (Settings > Integrations, admin only)
1. **Connect with Facebook (recommended).** One platform Meta app. The client clicks *Connect with Facebook*, approves, picks the Page; the CRM saves the Page token, subscribes the app to the Page and also links the Page's Instagram professional account. Nothing is typed by hand. Setup once by you:
   - Put the Meta app's ID in Web.config `MetaAppId`, its secret in `AppSecret`, and the site address in `SiteUrl` (https).
   - In the Meta app: Facebook Login > Valid OAuth Redirect URI = `SiteUrl/MetaCallback.aspx`; Webhooks callback = `SiteUrl/Webhook.ashx` with your `VerifyToken`.
   - Permissions requested: `pages_show_list`, `pages_read_engagement`, `pages_manage_metadata`, `pages_messaging`, `leads_retrieval`, `instagram_basic`, `instagram_manage_messages`. For clients that are not admins/testers of your app these need **Business Verification and App Review**, and the app must be Live. Until then only people with a role on your app can connect.
   - Use *Check connection* to test the saved token and *Disconnect* to remove the Page (it also unsubscribes the app).
2. **Client's own Meta app.** The client creates their own app and uses the company-specific webhook URL shown in Settings (`Webhook.ashx?c=COMPANYCODE`), the verify token generated there, and pastes their own App Secret (and Instagram App Secret if different). Events are signed with that company's secret and go only to that company. No App Review is needed on your side, but each client does the Meta setup (including their own token) themselves.
3. **Manual IDs and tokens.** Paste the Page ID, tokens and WhatsApp phone number ID by hand; events are matched by ID on your platform app. Use this as a fallback.

Settings also lists the **last 15 events** Meta sent to the company (messages, lead forms). Send a test message and check that it appears there: if it does not, the webhook is not reaching the CRM. Events for Page IDs that no company owns are written to the platform log (`PlatformLog`, action `unknown-id`).

A Page can belong to only one company; trying to connect it to a second company is refused.

**Lead sources: IndiaMART, JustDial and other portals** (Settings > Lead sources, admin only)
- Each company gets a private address per portal: `SiteUrl/LeadHook.ashx/COMPANYCODE/PLATFORM/KEY`. Paste it into the portal; every enquiry it sends becomes a new lead with that portal as its source (filter by source in Leads and the conversion report). The same person enquiring again lands on the same lead (matched by mobile, then email). Use *Create a new address* if an address leaks.
- **IndiaMART Push (real time):** Lead Manager > Import/Export Leads > Push API (a paid IndiaMART add-on) > choose Other > paste the address. The site must be on public HTTPS. IndiaMART switches the API off if the address keeps failing for 48 hours.
- **IndiaMART Pull (fallback):** save the Pull API key in Settings. The CRM fetches new enquiries about every 12 minutes (IndiaMART allows one request per 5 minutes) while the site is running, and *Fetch now* does it on demand. It also brings enquiries from before Push was on.
- **JustDial:** JustDial has no self-service lead API that I could verify. Give the address to your JustDial account manager; the address accepts GET or POST with form or JSON fields. Common field names (name, mobile, email, message, product/category) are recognised, and every other field is added to the lead's first message, so nothing is lost. Send one test lead and check how it looks.
- Other portals: any portal that can call a webhook URL with the lead details works the same way. Portals that only send email are not supported yet.
- The last events received are listed in Settings > Recent events.

**Auto reply to new leads** (menu: Auto reply, admin only)
- Replies once, when a brand-new lead is created (a repeat enquiry from the same person does not get another). You choose which sources get a reply.
- **Email:** sent when the lead has an email address, using the platform SMTP settings in Web.config. Texts support `{name}`, `{company}`, `{phone}`.
- **Chat reply:** for Messenger, Instagram and WhatsApp leads, a free-text reply in the same chat (allowed because the person just messaged you). It appears in the lead's chat as "[Auto reply]".
- **WhatsApp template:** leads from portals and lead ads have not messaged your number, so WhatsApp only allows a Meta-approved template. Create the template in your WhatsApp Business account, enter its exact name and language code, and tick the option if it has one variable `{{1}}` for the name. Meta may charge per template message. The company needs its WhatsApp token and phone number ID in Settings > Integrations.
- **Working hours:** optional separate texts for leads that arrive outside your hours (time zone as minutes ahead of UTC; India = 330).
- Every attempt, including failures with the reason, is listed on the Auto reply page and in the lead's message log.
- Replies are sent by the running website. If SMTP or the WhatsApp token is missing, the lead is still created and the failure is logged.

## Version 8: performance, reports, import, inventory, payroll, AI agent
New menu items appear according to each member's permissions (Team > edit member). Two new permissions exist: **Inventory and stock** and **Payroll and attendance**.

**Team performance** (Reports permission): per member for a period: leads received, deals and revenue won, lost, conversion %, target achieved (when the period is inside one month), open and overdue follow-ups, average first response time and absent days. Ranked by revenue, with CSV export. Members without "See all leads" see only themselves.

**Report builder** (Reports / Billing / Inventory permission, per data set): choose a data set (Leads, Invoices, Payments received, Support tickets, Stock), the columns, a date range, up to three filters and an optional grouping (rows, total and average per group). Run it, export CSV (up to 20,000 rows) or save it by name and open it again later. Saved reports are shared inside the company.

**Data import** (Import permission): upload a CSV, then match your columns to the CRM fields (the CRM guesses from the headings of common exports). Import Leads (with owner, stage, source, value, notes), Services or Products (with opening stock). Existing rows (same phone/email, name or SKU) are skipped and every problem row is listed. Up to 5,000 rows per file. Customers need no import: they are leads that have been invoiced or won. Invoices and payments from another system cannot be imported yet.

**Inventory** (Inventory permission): products with SKU, unit, HSN, prices, reorder level and stock tracking. Stock is the sum of movements: opening stock, purchases, returns, adjustments, and sales. In a quotation or invoice, the item picker lists products ("Product: ... (n in stock)"); an invoice item whose description is exactly a tracked product's name reduces its stock, and cancelling the invoice gives it back. Low and out-of-stock items are flagged, and the Stock report shows stock value at cost. Stock may go negative if you sell more than recorded; the product then shows "Out of stock".

**Payroll** (Payroll permission): set each employee's salary structure (basic, HRA, other allowance, PF % of basic, professional tax, other deduction, bank account, joining date), mark Attendance (unmarked days count as present; Absent is unpaid, Half day is half unpaid; Present and Paid leave are paid), then "Calculate payroll" for a month. Unpaid days reduce the earnings in proportion to the days in the month, and days before the joining date are unpaid. Payslips can be downloaded as PDF; "Mark paid" locks a payslip. Every member can open Payroll to see and download only their own payslips. This is a simple calculator: it does not file PF/ESI/TDS, handle arrears, overtime or leave balances. Have your accountant check the structure and rules.

**AI agent** (admin): AI agent page. Switch it on, choose the channels (Messenger, Instagram, WhatsApp), enter a Claude API key (or set `AnthropicApiKey` once in Web.config for all companies), and write what the AI should know about the business. It also reads the company's Services and Products with prices and stock. It answers new customer chat messages in the customer's language, and replies with a handover when it is unsure, when the customer wants a person, a discount or has a complaint: it then stops for that lead, notifies the lead's owner, and sends your handover message. It also stays quiet for 30 minutes after a team member replied, and stops after 8 AI replies to one lead in an hour. Use the Test box before switching on, and Pause/Resume AI on the lead page. Customer messages go to Anthropic's API (usage is charged to the API key); AI replies are saved in the chat as "[AI]". If you also use Auto reply for chat, a first-message acknowledgement is sent as well, so switch one off if you do not want both.

Not an AI model decision: prices come only from the Services and Products lists and your text, so keep them current.

## Going live
- IIS (Application Pool: .NET v4.0) + domain + valid HTTPS certificate. Give the SQL login access to the database.
- `DemoMode=false`, `requireSSL="true"`, replace the test AppSecret with the real one, use strong passwords.
- Back up the database daily.

## Connecting Facebook
1. Create an app on developers.facebook.com and link your Facebook Page and Business account.
2. `AppSecret` = App Settings > Basic. `VerifyToken` = a long word you choose.
3. Webhooks: Callback URL `https://yourdomain.com/Webhook.ashx`; in the Page object subscribe to **messages**, **message_echoes**, **leadgen**, and subscribe the app to your Page.
4. Long-lived **Page access token** > `PageAccessToken`.
5. Permissions: `pages_messaging`, `pages_manage_metadata`, `leads_retrieval`, and for lead ads `pages_show_list`, `pages_read_engagement`, `pages_manage_ads`. Use with the public may require App Review / Business Verification, and the app must be in Live mode.
6. In the Page's Leads Access settings, give the app / CRM access.

## Connecting Instagram
1. Use an Instagram Professional account. Add the Instagram API (Instagram login) to the app.
2. Token > `InstagramToken`; if the secret is different, set `InstagramAppSecret`.
3. Same Callback URL, subscribe to **messages**, turn on the account subscription.
4. Permissions: `instagram_business_basic`, `instagram_business_manage_messages`.
5. The token expires; refresh it in time and update Web.config (this is not automatic).

Menu and permission names change over time; check Meta's documentation. Keep `GraphVersion` set to the current version shown in your dashboard.

## Not included
- No online payment gateway; payments are recorded by hand
- No credit notes, e-invoice (IRN) or GST returns
- Photos and voice messages (including WhatsApp) are not shown in the CRM
- Comments do not create leads
- An invoice has one Tax % for the whole invoice. Have your CA check GST rules (number format, place of supply, HSN/SAC)
- Reminders are checked about every 2 minutes while the site is running. If IIS stops an idle site, they resume when it wakes up (set the Application Pool Start Mode to AlwaysRunning and Idle Time-out to 0 for exact timing)
- PDF files use the standard Helvetica font: characters outside Latin-1 (for example Hindi text or the rupee sign) print as `?`, and amounts show as `Rs`
