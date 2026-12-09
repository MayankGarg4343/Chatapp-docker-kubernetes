\# ChatApp — Three-Tier Azure Application



ChatApp is a simple messaging application built to practise application development, Azure infrastructure, Linux administration, PostgreSQL, and Jenkins CI/CD.



\## Architecture



The application uses three separate Azure VMs:



1\. \*\*Frontend:\*\* Nginx serves the HTML/JavaScript user interface and proxies `/api/` requests to the backend.

2\. \*\*Backend:\*\* ASP.NET Core Web API handles message requests and reads and writes messages in PostgreSQL.

3\. \*\*Database:\*\* PostgreSQL stores messages persistently on a private VM.



Traffic flow:



`Browser → Nginx Frontend → ASP.NET Core API → PostgreSQL`



The database is private and should only accept connections from the backend.



\## Technology Stack



\- C# and ASP.NET Core (.NET 10)

\- PostgreSQL

\- Npgsql

\- HTML, CSS, and JavaScript

\- Nginx

\- Ubuntu Linux

\- Microsoft Azure VMs

\- Git and GitHub

\- Jenkins (planned CI/CD integration)



\## Repository Layout



```text

ChatApp/

├── ChatApp.slnx

├── ChatApp.Api/

│   ├── Program.cs

│   ├── ChatApp.Api.csproj

│   ├── appsettings.json

│   └── Properties/

└── frontend/

&#x20;   └── index.html

```



\## Local Development



Prerequisites:



\- .NET 10 SDK

\- Git

\- Network access to a PostgreSQL instance if testing database-backed endpoints



Clone the repository:



```bash

git clone <REPOSITORY\_URL>

cd ChatApp

```



Build the API:



```bash

dotnet build ChatApp.Api/ChatApp.Api.csproj

```



Configure the connection string using .NET User Secrets for local development:



```bash

cd ChatApp.Api

dotnet user-secrets init

dotnet user-secrets set "ConnectionStrings:ChatApp" "Host=<DB\_HOST>;Port=5432;Database=chatapp;Username=<DB\_USER>;Password=<DB\_PASSWORD>"

dotnet run

```



Replace the placeholders locally. Never commit real credentials.



\## Azure Deployment



The current lab deployment uses separate frontend, backend, and database VMs.



\- Nginx serves the frontend on port 80.

\- Nginx proxies `/api/` to the backend API on port 8080.

\- PostgreSQL listens on private port 5432.

\- The API reads its connection string from an environment variable supplied by the server's service configuration.



Use your team's approved deployment procedure and secret-management approach. Do not commit production passwords, SSH private keys, Terraform state, or deployment archives.



\## Team Workflow



1\. Clone the repository.

2\. Create a feature branch for each change.

3\. Commit focused changes with descriptive messages.

4\. Push the branch and open a pull request.

5\. Review and test changes before merging into `main`.



\## Security Notes



\- Keep this repository private unless it has been reviewed and approved for public release.

\- Store secrets outside Git.

\- Restrict PostgreSQL and backend ports to the required private network sources.

\- Use HTTPS and authentication before exposing the application to real users.



\## Current Status



The three-tier lab application has been deployed and manually verified. Jenkins-based automated build, test, and deployment is the next planned step.



