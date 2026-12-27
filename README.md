[![Integration tests](https://github.com/ramyy101/JobFinder/actions/workflows/integration.yml/badge.svg)](https://github.com/ramyy101/JobFinder/actions/workflows/integration.yml)

# Job Finder

Job Finder is a web application where employers post jobs and candidates apply for them.

Angular client, .NET 8 minimal API, SQL Server persistence, and an ASMX adapter for job mutations.

## Preview

Example listings, application tracking and the employer review screen.

<img src="docs/media/01-Discover.png" width="860" alt="Discover">

[Watch the demo](docs/media/JobFinder.mp4) · [Hybrid](docs/media/02-Hybrid.png) · [Apply](docs/media/03-Apply.png) · [Applications](docs/media/04-Applications.png) · [Applicants](docs/media/05-Applicants.png)

## Development

In Api set ConnectionStrings__Jobs to a dedicated SQL Server connection, JWT_KEY to a random secret of at least 32 bytes, and ASPNETCORE_ENVIRONMENT to Development. Keep secrets outside the repository. With .NET 8 and dotnet-ef 8 run:

```
dotnet ef database update
dotnet run --urls http://localhost:5010
```

Open http://localhost:5010/swagger. In Web use Node 24, run `npm ci`, `npm run build` and `npm start`. The local proxy forwards /api to port 5010. Sign in separately as a Company to post a vacancy and as a User to apply. The JWT stays in memory. Admin accounts require an operator to assign the role to an existing account in the database. Public registration cannot request Admin.

Use `python checks.py` against a fresh, disposable local development database to check application ownership, duplicate handling and role restrictions.

## IIS

Install the .NET 8 Hosting Bundle, publish Api with `dotnet publish -c Release` and point an IIS site with a No Managed Code pool at the publish output. Configure the environment variables outside source control, HTTPS and same-origin routing for the Angular browser output. Host Soap separately as a .NET Framework 4.8 application with ASP.NET enabled. Set JobsUrl to the HTTPS REST jobs endpoint. Open JobService.asmx?WSDL. Supply the REST login JWT in the token element for AddJob, UpdateJob and DeleteJob. The REST service enforces the same company ownership checks for both clients.

## Listings

Apply the JobDetails migration before launching the updated client. Listings support location, work style, employment type, level, pay, comma-separated skills and one requirement per line. Saved listing IDs stay in the current browser. Sign in as a user to submit an introduction and optional HTTPS portfolio link. The posting company and administrators can review applicants and update decisions.

## Login safeguards

The API permits 40 authentication requests per client IP per minute. Five failed logins for a normalized email trigger a one-minute cooldown. Counters are local to the running server. Configure trusted proxy forwarding and shared limits before scaling to multiple instances. Run the API tests on a fresh development instance to avoid consuming an existing rate limit.
