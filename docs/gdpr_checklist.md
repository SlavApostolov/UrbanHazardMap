# Data protection checklist

Checked against the current project. An item is ticked only when it is already true. The others say what is still missing.

- [ ] The hosting is in the EU, and the site works only over HTTPS.
  - HTTPS: `Program.cs` redirects every request to HTTPS, and outside Development it also sends HSTS.
  - Hosting: the team has not chosen a host, and nothing in the repository says that host is in the EU. The site currently runs on the local machine. This item stays open until an EU host is chosen.

- [ ] There is an agreement (or terms) with the hosting provider and with the email provider about handling personal data.
  - There is no hosting contract in the project, because no host has been chosen.
  - The email settings in `UrbanHazardMap/appsettings.json` are empty. Without an SMTP host the application prints mail to the console (`ConsoleEmailService`) and does not send it to a provider. No email-provider terms are recorded.

- [ ] The team decided and wrote in the Privacy notice how long reports, rejected reports and accounts are kept.
  - The Privacy notice (`Views/Home/Privacy.cshtml`) says an account is kept until the person deletes it, and that a submitted report stays on the map without a link to its author.
  - It does not say how long a rejected report is kept. This item stays open until that period is written in the notice.

- [x] Passwords and keys (database, SMTP, admin) are not in the repository; they come from secrets or environment variables.
  - The admin account is read from configuration (`Admin:Email` and `Admin:Password`) and is not stored in the repository. The SMTP password in `appsettings.json` is empty.
  - The PostgreSQL password was removed from `UrbanHazardMap/appsettings.json` on 20.12.2026 and now comes from user secrets. The old value is still visible in the Git history, so it should not be used anywhere else.

- [ ] The demo uses only example data and a test mailbox, not real institutions.
  - Demo reports are inserted only when the application runs in Development.
  - `Email:OverrideRecipient` in the settings sends every institution email to one address instead. It is empty by default, so it must be set to a test mailbox for the demo.
  - The seeded institutions are real organisations and the file stores their public contact addresses (`info@api.bg`, `dnsk@dnsk.bg`, and the others in `DbInitializer`). Those are not a test mailbox. This item stays open until the demo uses example institutions and one test mailbox.

- [x] The team knows who answers a user who asks to remove a photo or a report (an admin, using Task 39).
  - The person is an administrator. On the admin report page, **Remove photo** deletes the file and clears the photo, and the report stays. A normal user cannot call that action. The Privacy notice tells the user to write to the team contact for this request.
  - The contact address on the Privacy page is still the placeholder `[team contact address]`. The team must replace it with a real address before the demo.
