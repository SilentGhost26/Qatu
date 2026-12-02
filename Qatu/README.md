# Qatu Backend

Qatu is a marketplace application where users can publish products, add them to a cart and place orders. This repository
contains the **backend** (REST API) of the project.

User identity and access management (authentication and roles) is delegated to **Firebase Authentication**. Firebase is used **only as an IAM provider**. Structured application data is stored in PostgreSQL, while product image files are stored in **Cloudinary** and referenced from the database through their delivery URLs. Detail images also retain their Cloudinary public identifiers.

---

## Table of Contents

- [Architecture](#architecture)
- [Technologies](#technologies)
- [Prerequisites](#prerequisites)
- [Setup](#setup)
    - [1. Configure the `.env` file](#1-configure-the-env-file)
    - [2. Start the database container](#2-start-the-database-container)
    - [3. Synchronize the database with the entities](#3-synchronize-the-database-with-the-entities)
    - [4. Run the API](#4-run-the-api)
- [Usage](#usage)
- [Contributors](#contributors)

---

## Architecture

The project follows **Clean Architecture**, where dependencies always point inward: the domain knows nothing about the
outer layers.

```
Qatu.sln
├── qatu.domain          # Entities, enums, domain models and repository contracts
├── qatu.application     # Use cases: services (interfaces), DTOs and mappers
├── qatu.infrastructure  # PostgreSQL, Firebase, SMTP and Cloudinary integrations
└── qatu.presentation    # ASP.NET Core Web API: controllers, authentication, OpenAPI
```

| Layer | Depends on | Responsibility |
|-------|------------|----------------|
| `qatu.domain` | Nothing | Core business entities (users, products, carts, orders) and rules |
| `qatu.application` | `domain` | Application logic, service abstractions, DTOs and mappers |
| `qatu.infrastructure` | `application`, `domain` | Implementations of external concerns: PostgreSQL access and migrations, Firebase role management, SMTP email and Cloudinary image storage |
| `qatu.presentation` | `application`, `domain`, `infrastructure` | HTTP entry point, JWT authentication/authorization, CORS and API documentation |

---

## Technologies

- **C# / .NET 10** and **ASP.NET Core Web API**
- **Entity Framework Core 10** (code-first migrations)
- **PostgreSQL 17** with the **Npgsql** provider
- **Docker Compose** for the local database
- **Firebase Authentication** (Firebase Admin SDK + JWT Bearer validation) as IAM
- **Cloudinary** with the **CloudinaryDotNet SDK** for product image storage and HTTPS delivery
- **MailKit** for SMTP notification emails
- **OpenAPI** and **Scalar** for interactive API documentation
- **DotNetEnv** for loading environment variables from a `.env` file

---

## Prerequisites

Make sure you have the following installed:

- [.NET SDK 10.0](https://dotnet.microsoft.com/download)
- [Docker](https://docs.docker.com/get-docker/) and Docker Compose
- [Git](https://git-scm.com/)
- The `dotnet-ef` CLI tool:
  ```bash
  dotnet tool install --global dotnet-ef
  ```
- A **Firebase project** with Authentication enabled, and a **service account key** (JSON file) for it. See the [Firebase Admin SDK setup guide](https://firebase.google.com/docs/admin/setup#c).
- A **Cloudinary account** and the cloud name, API key and API secret from its [API Keys settings](https://cloudinary.com/documentation/developer_onboarding_faq_find_credentials).
- An SMTP account that supports STARTTLS. When using Gmail, create an application password instead of using the regular account password.
- For HTTPS deployments with Docker Compose, a password-protected **PFX certificate** available on the host machine.

---

## Setup

### 1. Configure the `.env` file

Clone the repository and create your local `.env` file from the provided template:

```bash
cp .env.example .env
```

Then fill in the values:

| Variable | Description | Example |
|----------|-------------|---------|
| `POSTGRES_DB` | Database name | `qatu` |
| `POSTGRES_USER` | Database user | `qatu` |
| `POSTGRES_PASSWORD` | Database password | `qatu_local` |
| `POSTGRES_PORT` | Port exposed on your machine | `5432` |
| `POSTGRES_HOST` | Database host | `localhost` |
| `Frontend__Origin` | Frontend URL allowed by CORS | `http://localhost:5173` |
| `GOOGLE_APPLICATION_CREDENTIALS` | Absolute path to the Firebase service account JSON file | `/path/to/service-account.json` |
| `Firebase__ProjectId` | ID of your Firebase project | `my-firebase-project` |
| `CLOUDINARY_CLOUD_NAME` | Cloudinary product environment cloud name | `my-cloud` |
| `CLOUDINARY_API_KEY` | Cloudinary API key used for authenticated uploads | `123456789012345` |
| `CLOUDINARY_API_SECRET` | Cloudinary API secret used to sign uploads | `replace-with-your-secret` |
| `CLOUDINARY_FOLDER` | Folder where Qatu stores product images | `qatu/products` |
| `SMTP_HOST` | Hostname of the SMTP server used for notifications | `smtp.gmail.com` |
| `SMTP_PORT` | SMTP port. The current MailKit configuration uses STARTTLS | `587` |
| `SMTP_USERNAME` | Username used to authenticate with the SMTP server | `qatu.notifications@gmail.com` |
| `SMTP_PASSWORD` | SMTP credential. For Gmail, use an application password instead of the account password | `xxxx xxxx xxxx xxxx` |
| `SMTP_FROM_NOTIFICATION_EMAIL` | Sender address shown in notification emails. It must contain only a valid email address | `qatu.notifications@gmail.com` |
| `SMTP_FROM_NOTIFICATION_NAME` | Display name shown next to the sender address | `Qatu` |
| `ASPNETCORE_URLS` | HTTP and HTTPS addresses that Kestrel listens on inside the container | `http://+:8080;https://+:8443` |
| `ASPNETCORE_HTTPS_PORT` | Public HTTPS port used when the application redirects HTTP requests. It must match `BACKEND_HTTPS_PORT` | `8443` |
| `ASPNETCORE_Kestrel__Certificates__Default__Path` | Absolute path where the PFX certificate is mounted inside the container | `/https/qatu-backend.pfx` |
| `ASPNETCORE_Kestrel__Certificates__Default__Password` | Password used by Kestrel to load the PFX certificate | `replace-with-certificate-password` |
| `GOOGLE_APPLICATION_CREDENTIALS_HOST_PATH` | Absolute path to the Firebase service account JSON file on the host. Used only by Docker Compose | `/home/user/secrets/firebase.json` |
| `ASPNETCORE_Kestrel__Certificates_HOST_PATH` | Absolute path to the PFX certificate on the host. Used only by Docker Compose | `/home/user/certs/qatu-backend.pfx` |
| `BACKEND_HTTP_PORT` | HTTP port exposed on the host and forwarded to port `8080` inside the backend container | `8080` |
| `BACKEND_HTTPS_PORT` | HTTPS port exposed on the host and forwarded to port `8443` inside the backend container | `8443` |

> The database connection string is built automatically from the `POSTGRES_*` variables, so you don't need to define it
> manually.
>
> The application validates the presence of the PostgreSQL, Cloudinary and SMTP variables during startup, and the ports must be numeric. Missing values or invalid ports stop the application from starting; an incorrectly formatted sender address causes the notification attempt to fail.
>
> Keep comments on separate lines in `.env`. In particular, `SMTP_FROM_NOTIFICATION_EMAIL` must contain only the
> address, without a display name such as `Qatu <email@example.com>`.

The SMTP section of a local `.env` configured for Gmail should look like this:

```dotenv
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_USERNAME=qatu.notifications@gmail.com

# Use an application password, not the regular account password.
SMTP_PASSWORD=xxxx xxxx xxxx xxxx

SMTP_FROM_NOTIFICATION_EMAIL=qatu.notifications@gmail.com
SMTP_FROM_NOTIFICATION_NAME=Qatu
```

The Cloudinary section should use the credentials of your own product environment:

```dotenv
CLOUDINARY_CLOUD_NAME=my-cloud
CLOUDINARY_API_KEY=123456789012345
CLOUDINARY_API_SECRET=replace-with-your-secret
CLOUDINARY_FOLDER=qatu/products
```

`CLOUDINARY_API_SECRET` is a server-side credential and must never be exposed to the frontend. Qatu uploads images from the backend and requests secure HTTPS delivery URLs. PostgreSQL stores the delivery URL for product images and also stores the Cloudinary public identifier for detail images. The configured folder keeps application assets grouped inside the Cloudinary Media Library.

For an HTTPS deployment with Docker Compose, configure both the certificate location on the host and the location where it will be mounted inside the container:

```dotenv
# Kestrel listens on both published container ports.
ASPNETCORE_URLS=http://+:8080;https://+:8443
ASPNETCORE_HTTPS_PORT=8443

# Host ports forwarded to the fixed container ports 8080 and 8443.
BACKEND_HTTP_PORT=8080
BACKEND_HTTPS_PORT=8443

# This path is inside the container and must match the volume destination.
ASPNETCORE_Kestrel__Certificates__Default__Path=/https/qatu-backend.pfx
ASPNETCORE_Kestrel__Certificates__Default__Password=replace-with-certificate-password

# This path points to the certificate on the host machine.
ASPNETCORE_Kestrel__Certificates_HOST_PATH=/home/user/certs/qatu-backend.pfx
```

#### Generate a development certificate

For local testing with Docker Compose, create the ignored `certs/` directory and export an ASP.NET Core development certificate in PFX format. Run these commands from the repository root, replacing the example password with a strong password of your own:

```bash
# Store the development certificate in a directory that is ignored by Git.
mkdir -p certs

# Export the certificate together with its private key in password-protected PFX format.
dotnet dev-certs https \
  --export-path ./certs/qatu-backend.pfx \
  --password "replace-with-certificate-password"
```

Then use the absolute host path of the generated file and the same password in `.env`:

```dotenv
# Source file on the host and read-only destination inside the container.
ASPNETCORE_Kestrel__Certificates_HOST_PATH=/absolute/path/to/Qatu/certs/qatu-backend.pfx
ASPNETCORE_Kestrel__Certificates__Default__Path=/https/qatu-backend.pfx

# This value must match the password passed to dotnet dev-certs.
ASPNETCORE_Kestrel__Certificates__Default__Password=replace-with-certificate-password
```

If the browser does not trust the development certificate, run `dotnet dev-certs https --trust` on the host and accept the operating system confirmation. Trusting the certificate on the host is separate from mounting it in the container. The development certificate is intended only for local testing; for a production deployment, use a certificate issued by a trusted certificate authority for the deployed hostname.

Docker Compose publishes the host ports configured by `BACKEND_HTTP_PORT` and `BACKEND_HTTPS_PORT`, forwarding them to ports `8080` and `8443` inside the container. If you change `BACKEND_HTTPS_PORT`, set `ASPNETCORE_HTTPS_PORT` to the same value so HTTP-to-HTTPS redirects use the published port. Keep the internal HTTPS address in `ASPNETCORE_URLS` on port `8443`.

The host certificate is mounted at `ASPNETCORE_Kestrel__Certificates__Default__Path` as read-only. The PFX file must exist before starting the containers, and its password must match `ASPNETCORE_Kestrel__Certificates__Default__Password`. These certificate settings are not necessary when running the API locally with the development launch profile.

The Firebase credentials use the same host-to-container pattern: `GOOGLE_APPLICATION_CREDENTIALS_HOST_PATH` identifies the JSON file on the host, while `GOOGLE_APPLICATION_CREDENTIALS` identifies its mounted path inside the container. Both host files contain secrets and must not be committed; the repository ignores the `certs/` directory for local certificates.

The email account must allow SMTP authentication. If you use a provider other than Gmail, replace the host, port and credentials with values for a server that supports STARTTLS. Never commit the populated `.env` file, Cloudinary credentials or the Firebase service account JSON file.

### 2. Start the database container

For local development, start only the PostgreSQL service by selecting the database-specific Compose file. From the repository root, run:

```bash
# Use the development Compose file that contains only PostgreSQL.
docker compose -f compose-db_only.yaml up -d
```

This starts a PostgreSQL 17 container using the credentials from your `.env` file. Data is persisted in the
`postgres_data` Docker volume.

To stop the database container:

```bash
docker compose -f compose-db_only.yaml down
```

> Running `docker compose up -d` without the `-f compose-db_only.yaml` option uses the default `compose.yaml` file and starts the complete application stack, including both PostgreSQL and the Qatu backend.

### 3. Synchronize the database with the entities

The migrations are stored in `qatu.infrastructure/Migrations`. To bring your database to the latest version, run from
the repository root:

```bash
dotnet ef database update --project qatu.infrastructure
```

If you modify the entities or the `QatuDbContext` and need to generate a new migration:

```bash
dotnet ef migrations add <MigrationName> --project qatu.infrastructure
dotnet ef database update --project qatu.infrastructure
```

### 4. Run the API

Restore the project dependencies, including MailKit and CloudinaryDotNet, before the first run:

```bash
dotnet restore Qatu.sln
```

Then start the presentation project:

```bash
dotnet run --project qatu.presentation
```

The API will be available at:

- HTTP: `http://localhost:5175`

---

## Usage

In the `Development` environment, the interactive API documentation is available at:

- Scalar UI: `http://localhost:5175/scalar`
- OpenAPI document: `https://localhost:7021/openapi/v1.json`

### OData query options for product search

`GET /api/v1/products/search` also accepts a bounded subset of OData query syntax,
parsed by the official Microsoft OData library and translated into `ProductSearchCriteria`.
The existing query parameters and `PagedResponse` response remain available. This is not
an OData service: it does not expose `$metadata` or an OData response envelope.

| Option     | Supported values                                                                                                                                           |
|------------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `$filter`  | `Price ge number`, `Price le number`, and one `Category eq 'value'`, combined with `and`; parentheses are accepted. Repeated price bounds are intersected. |
| `$orderby` | One of `ProductName`, `Price`, or `CreatedOn`, optionally followed by `asc` or `desc`; defaults to `ProductName asc`.                                      |
| `$top`     | Page size from 1 to 100; defaults to 20.                                                                                                                   |
| `$skip`    | Nonnegative offset divisible by `$top`; defaults to 0. Offsets must fit the existing page-based criteria.                                                  |

Property names are case-sensitive. Category values use the existing category validation.
`Price` means the sale price (cost plus markup), and product ID ascending still breaks ties.
The existing `searchTerm` parameter can accompany OData options and keeps its name/code
search behavior. Other legacy filter, sorting, and pagination parameters cannot be mixed
with OData options, even when their values agree.

For example, this requests the second page of five General products priced between 10
and 100, ordered by sale price descending:

```http
GET /api/v1/products/search?$filter=Price%20ge%2010%20and%20Price%20le%20100%20and%20Category%20eq%20'General'&$orderby=Price%20desc&$top=5&$skip=5
```

Unsupported expressions/options, duplicate or empty OData options, invalid ranges, and
unaligned offsets return HTTP 400 validation errors. Each option is limited to 2048
characters and filters to 32 expression nodes. `$select`, `$expand`, `$count`, `or`,
functions, and multiple ordering fields are not supported. Filtering and ordering still
execute in PostgreSQL before pagination; deleted products remain excluded.

### Endpoints (for testing)

| Method | Endpoint                                                                                             | Auth                       | Description                                                                                           |
|--------|------------------------------------------------------------------------------------------------------|----------------------------|-------------------------------------------------------------------------------------------------------|
| `GET`  | `/api/v1/products?pageNumber=1&pageSize=10&category=General`                                         | None                       | Returns the customer product listing with pagination and optional category filter.                    |
| `GET`  | `/api/v1/products/search?searchTerm=tea&category=General&minPrice=1&maxPrice=100&page=1&pageSize=20` | None                       | Searches products by name or code, category, and sale-price range.                                    |
| `GET`  | `/api/v1/test`                                                                                       | None                       | Checks that the server is running. Returns `The server is running`.                                   |
| `GET`  | `/api/v1/test/test-auth`                                                                             | Bearer token, role `Admin` | Checks that Firebase authentication and role authorization work. Returns `Authentication is working`. |

**Example requests**

```bash
# Public endpoint
curl https://localhost:7021/api/v1/test

# Protected endpoint (requires a Firebase ID token whose "role" claim includes "Admin")
curl -H "Authorization: Bearer <FIREBASE_ID_TOKEN>" \
  https://localhost:7021/api/v1/test/test-auth
```

> Roles are stored as a custom `role` claim in Firebase. To grant the `Admin` role to an existing Firebase user, use
> the [AdminInitializer](https://gitlab.com/jala-university1/cohort-5/ES.CSSD-245.GA.T2.26.M2/SD/group-c/dev_bugger/admin-initializer)
> utility:
>
> ```bash
> dotnet run <projectId> <email>
> ```

---

## Contributors

- Luis Barajas
- Alejandra Valenzuela
- Leonel Toloza
- Joel Luna
