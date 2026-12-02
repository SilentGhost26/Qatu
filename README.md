# Qatu

Qatu is a multi-seller marketplace for browsing, selling, and ordering products. Customers can search the catalog, browse seller listings, manage their cart, and place orders. Salespeople can publish and maintain their product listings, and administrators review requests for salesperson access.

## Components and technology

| Component | Responsibility | Technology |
| --- | --- | --- |
| [Qatu](Qatu/README.md) | Marketplace REST API, business rules, persistence, and external integrations | C#, .NET 10, ASP.NET Core, OData, Entity Framework Core 10, Npgsql, PostgreSQL 17, Firebase Admin SDK, Cloudinary, MailKit, OpenAPI and Scalar |
| [qatu_frontend](qatu_frontend/README.md) | Browser storefront and role-specific screens for customers, salespeople, and administrators | JavaScript ES modules, HTML, CSS, Vite, Firebase Web SDK, and Nginx for containerized serving |
| [AdminInitializer](AdminInitializer/AdminInitializer/README.md) | Command-line utility that grants the `Admin` role to an existing Firebase Authentication user | C#, .NET 10, and Firebase Admin SDK |

## Architecture

The frontend is a single-page application. Views render the interface, view models manage presentation state and user actions, and services handle API requests and Firebase Authentication. The browser sends the Firebase ID token as a bearer token on protected API requests. The API validates the token and enforces role and resource access.

The backend follows Clean Architecture. `qatu.domain` contains entities and repository contracts. `qatu.application` implements use cases and defines application services and DTOs. `qatu.infrastructure` handles PostgreSQL, Firebase, Cloudinary, and SMTP integrations. `qatu.presentation` exposes the HTTP API and wires up the application at startup.

PostgreSQL stores marketplace data, including profiles, products, carts, and orders. Cloudinary hosts product images, and PostgreSQL stores references to those images. Firebase Authentication manages user identity and role claims (`Customer`, `Salesperson`, and `Admin`). The backend uses MailKit to send email notifications through SMTP.

## Run locally

You need the .NET 10 SDK, Node.js 24 with npm, Docker with Compose, a Firebase project with Email/Password sign-in enabled, a Firebase service account, Cloudinary credentials, and an SMTP account that supports STARTTLS.

1. Copy [the backend environment template](Qatu/.env.example) to `Qatu/.env`. Fill in the PostgreSQL, Firebase, Cloudinary, and SMTP settings. For a host-run API, use `localhost` as `POSTGRES_HOST`, an absolute service-account JSON path for `GOOGLE_APPLICATION_CREDENTIALS`, and `http://localhost:5173` as `Frontend__Origin`.
2. Copy [the frontend environment template](qatu_frontend/.env.example) to `qatu_frontend/.env`. Use the Firebase web app configuration from the same project as the API, authorize `localhost` in Firebase Authentication, and set `VITE_API_BASE_URL=http://localhost:5175/api/v1`.
3. From the repository root, start PostgreSQL and the API. The API applies pending database migrations on startup.

   ```bash
   # Start PostgreSQL using the settings in Qatu/.env.
   docker compose --project-directory Qatu -f Qatu/compose-db_only.yaml up -d

   # Repeat this check until PostgreSQL reports that it is accepting connections.
   docker compose --project-directory Qatu -f Qatu/compose-db_only.yaml exec postgres pg_isready -h 127.0.0.1

   # Launch the development API on http://localhost:5175.
   (cd Qatu && dotnet run --project qatu.presentation --launch-profile http)
   ```

4. In another terminal, start the frontend from the repository root and open the URL printed by Vite, typically `http://localhost:5173`. If Vite uses a different port, update `Frontend__Origin` to match and restart the API.

   ```bash
   cd qatu_frontend

   # Install the locked dependencies and start the Vite development server.
   npm ci
   npm run dev
   ```

The development API exposes [Scalar](http://localhost:5175/scalar) and the [OpenAPI document](http://localhost:5175/openapi/v1.json). Keep populated `.env` files and service-account credentials out of Git.

### Bootstrap an administrator

Create the user in Firebase Authentication first. In the terminal where you run the initializer, set `GOOGLE_APPLICATION_CREDENTIALS` to the service-account JSON path. Run the following from the repository root with your Firebase project ID and the existing user's email. The user should sign in again to pick up the updated role claim.

```bash
# Replace both example values with the target Firebase project and account.
dotnet run --project AdminInitializer/AdminInitializer -- my-firebase-project admin@example.com
```

## Testing and deployment

| Check | Command from the repository root |
| --- | --- |
| Backend tests (xUnit) | `dotnet test Qatu/qatu.tests/qatu.tests.csproj` |
| Frontend unit tests (Vitest) | `npm --prefix qatu_frontend test` |
| Browser integration tests (Playwright) | `npm --prefix qatu_frontend run test:integration` |
| Frontend production build | `npm --prefix qatu_frontend run build` |

Playwright requires browser installation and test environment configuration. See the [frontend integration test guide](qatu_frontend/README.md#cart-integration-tests).

The [backend deployment guide](Qatu/README.md) covers Docker Compose and HTTPS configuration. The [frontend release guide](qatu_frontend/README.md#versioned-cicd-releases) covers GitLab CI/CD and Nginx container images. For a deployed frontend served over HTTPS, use a browser-accessible HTTPS API URL and set `Frontend__Origin` to the deployed frontend origin.
