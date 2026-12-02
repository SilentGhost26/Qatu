# Qatu Frontend

Qatu's store interface, built with vanilla JavaScript, HTML, and CSS. The application uses Vite and follows the
Model-View-ViewModel (MVVM) pattern, with shared header and footer components and client-side routing.

The catalog, product details, recommendations, and shopping cart use the Qatu backend. Registration and sign-in use
Firebase Authentication and the Qatu backend; sign-out uses Firebase.

## Software requirements

| Requirement                                  | Purpose                                                                          |
|----------------------------------------------|----------------------------------------------------------------------------------|
| Node.js 24.x                                 | Runs the development tools and matches the GitLab CI environment                 |
| npm                                          | Installs dependencies and runs project scripts; included with Node.js            |
| Git                                          | Clones the repository                                                            |
| A web browser with ES module support         | Runs the application with JavaScript modules enabled                             |
| A Firebase project with a registered web app | Provides the configuration required at startup and email/password authentication |

Vite 6 and the Firebase JavaScript SDK are installed through npm. Their exact dependency versions are recorded in
`package-lock.json`; no global Vite installation is required.

Check that Node.js and npm are available:

```sh
  node --version
  npm --version
```

## Local setup

### 1. Clone the repository

```sh
  git clone https://gitlab.com/jala-university1/cohort-5/ES.CSSD-245.GA.T2.26.M2/SD/group-c/dev_bugger/qatu_frontend.git
  cd qatu_frontend
```

Run the following commands from this directory, alongside `package.json`.

### 2. Install dependencies

```sh
  npm ci
```

This installs the versions recorded in the lockfile, using the same command as the pipeline. Use `npm install` when
intentionally adding or updating dependencies.

### 3. Configure the environment

Create `.env` in the repository root by copying `.env.example`. If `.env` already exists, edit it instead of overwriting
it.

PowerShell:

```powershell
  Copy-Item .env.example .env
```

macOS or Linux:

```sh
  cp .env.example .env
```

In the Firebase console, select the team's project and open **Project settings > General > Your apps**. Select the web
app, or register one if needed, and copy its Firebase configuration values into `.env`.

Under **Authentication > Sign-in method**, enable **Email/Password**. Check that the hostname used for local
development, such as `localhost`, is listed under **Authentication > Settings > Authorized domains**.

| Variable                            | Value                                                                     |
|-------------------------------------|---------------------------------------------------------------------------|
| `VITE_FIREBASE_API_KEY`             | Web app configuration: `apiKey`                                           |
| `VITE_FIREBASE_AUTH_DOMAIN`         | Web app configuration: `authDomain`                                       |
| `VITE_FIREBASE_PROJECT_ID`          | Web app configuration: `projectId`                                        |
| `VITE_FIREBASE_STORAGE_BUCKET`      | Web app configuration: `storageBucket`, when provided                     |
| `VITE_FIREBASE_MESSAGING_SENDER_ID` | Web app configuration: `messagingSenderId`, when provided                 |
| `VITE_FIREBASE_APP_ID`              | Web app configuration: `appId`                                            |
| `VITE_API_BASE_URL`                 | Backend API base URL; the local example is `http://localhost:5175/api/v1` |
| `VITE_LOCALE`                       | Price formatting locale; defaults to `es-CO`                              |
| `VITE_CURRENCY`                     | ISO 4217 currency code for displayed prices; defaults to `USD`            |

The application checks `apiKey`, `authDomain`, `projectId`, and `appId` during startup. Missing values stop the
application before its views render. Replace the example placeholders with the actual web app configuration.

Vite loads `.env` automatically. Restart the development server after changing it. Variables prefixed with `VITE_` are
included in the browser bundle: use only the Firebase web configuration here, never a service-account JSON file, private
key, or backend credential. `.env` is ignored by Git; `.env.example` documents the expected variables.

See Firebase's [web setup guide](https://firebase.google.com/docs/web/setup)
and [email/password authentication guide](https://firebase.google.com/docs/auth/web/password-auth) for configuration
details.

### 4. Start the frontend

```sh
  npm run dev
```

Open the URL printed by Vite, normally `http://localhost:5173`. If that port is occupied, Vite may select another one.
Stop the server with `Ctrl+C`.

Serve the application through Vite rather than opening `index.html` directly.

## Backend connection

The product catalog, cart, registration, and sign-in require the Qatu backend to be running. Firebase Authentication
requires network access and a configured Firebase project.

For features that call the backend, start it separately and set `VITE_API_BASE_URL` to its actual API address, including
`/api/v1`. Public requests such as the product catalog do not send authentication. Protected requests attach the
signed-in user's Firebase ID token as a bearer token. The backend must accept tokens from the same Firebase project and
allow the frontend's origin through its CORS configuration.

Registration and sign-in authenticate with Firebase, call `POST /api/v1/users/register` to create or recover the Qatu
profile, and refresh the Firebase ID token before the router reads its roles. The complete email is used as the username.
If Firebase has no display name, the email part before `@` is used as the profile name.

The backend registration endpoint must support retries for the same authenticated UID without duplicating users or
overwriting existing profiles. If profile registration or token refresh fails, the frontend signs out and keeps the
form data so the user can retry with the same credentials.

The browser application accesses data through the backend. PostgreSQL setup belongs to the backend project; the
integration test runner connects directly to its test database only to prepare and clean up controlled fixtures.

## Cart integration tests

Playwright runs three scenarios in Chromium against the real frontend, backend, Firebase Authentication, and PostgreSQL:

| Scenario | Checked result |
|---|---|
| Access the customer's cart | The product, quantity, unit price, subtotal, and total match the prepared data. |
| A product runs out of stock | After stock changes to zero and the page reloads, the product remains visible with an unavailable warning. |
| Keep customer carts separate | Customer B supplies customer A's identifiers but receives and sees only B's own cart. |

The ownership case checks the existing `GET /api/v1/carts` endpoint with A's `cartId`, `ownerId`, and `firebaseUid` as
query parameters, then opens `/cart?cartId=<A's cart ID>` in B's browser context. Assertions check the returned cart ID,
products, and the visible contents for both users.

### Prepare the environment

Install project dependencies with `npm ci`, then install the matching browser:

```sh
npx playwright install chromium
```

On Linux, use `npx playwright install --with-deps chromium` when browser system dependencies are also needed.

Configure Firebase and `VITE_API_BASE_URL` as described above. Start the backend with its database migrated, then start
this frontend with `npm run dev`. The tests use modules served by Vite, so point them to the development server.

Create `.env.test.local` in the frontend root and set these values:

| Variable | Value |
|---|---|
| `E2E_BASE_URL` | Actual frontend address, matching the backend's allowed CORS origin. Defaults to `http://localhost:5173`. |
| `E2E_CUSTOMER_A_EMAIL` / `E2E_CUSTOMER_A_PASSWORD` | Credentials of the first registered Firebase test account. |
| `E2E_CUSTOMER_B_EMAIL` / `E2E_CUSTOMER_B_PASSWORD` | Credentials of a second, different registered Firebase test account. |
| `E2E_DATABASE_URL` | PostgreSQL connection URI for the same local/test database used by the backend. |

Use two dedicated accounts with fictional data, the `Customer` role, and no existing active carts. Accounts can be
registered once through Sign up before running the suite. `.env.example` contains placeholders, not working credentials.
The database connection must allow fixture inserts, reads, updates, and deletes. Credentials and saved sessions stay
outside Git.

### Session preparation and reusable modules

`auth.setup.js` signs in programmatically through the existing account service, completes Qatu profile registration,
checks the account identity and `Customer` role, and saves each session with IndexedDB. Chromium tests depend on this
setup and start with a restored session. The login form is not a test scenario.

| Module | Responsibility |
|---|---|
| `tests/integration/support/auth.js` | Read credentials and prepare or locate a named account's saved session. |
| `tests/integration/fixtures.js` | Select the account, provide an authenticated API client, and register cleanup actions. |
| `tests/integration/support/api.js` | Create an API client using the selected session's Firebase token. |
| `tests/integration/support/database.js` | Open the fixture database and execute transactions. |
| `tests/integration/data/cartData.js` | Create and remove only the cart scenario's records; change stock for its products. |
| `tests/integration/cart.fixtures.js` | Tie cart preparation and cleanup to each test's lifecycle. |

Other features can import `test` and `expect` from `fixtures.js` and select a prepared account with
`test.use({ account: 'customer-b' })`. For another role, add a separate setup case calling
`prepareSession(browser, baseURL, 'seller', ['Salesperson'])`, then select `account: 'seller'` in its tests. That alias reads
`E2E_SELLER_EMAIL` and `E2E_SELLER_PASSWORD` through the same helper.

Each cart case creates its own products, seller, and carts with unique IDs. Fixture preparation fails if a test account
already has an active cart instead of replacing it. Fixture values are passed as query parameters, and cleanup removes
only the IDs created by that scenario, including after a test failure. The registered customer accounts are preserved.

The stock transition is prepared directly in PostgreSQL because the product editing API rejects zero stock. This
changes an actual fixture product; cart responses and authentication are not mocked. Tests run with one worker to avoid
concurrent changes to the same dedicated customer accounts.

### Run and inspect results

From the frontend root, with the services running:

```sh
npm run test:integration
```

For interactive execution or the HTML report:

```sh
npm run test:integration:ui
npm run test:integration:report
```

In UI mode, enable and run the `setup` project before running cases that require saved sessions. The normal command runs
setup automatically. Reports are stored in `playwright-report/`; cart failure traces and automatic failure screenshots
use `test-results/`. Setup disables traces and screenshots. The three scenarios also attach four successful screenshots
to the HTML report. These outputs and `tests/integration/.auth/` are ignored by Git.

Verification on **2026-11-26**: both session preparations and all three cart cases passed (**5 total**). The three cases
also passed twice more (**6 executions**) without leftover fixture products, sellers, or carts. The existing
**103 unit tests** passed and `npm run build` succeeded. Unit tests remain available separately through `npm test`.

### AI-assisted development

AI assistance was used to draft the tests, reusable fixtures, and documentation. Assertions were checked against the
ticket and backend contract, then verified through real execution, repeat runs, and database cleanup checks.

References: [Playwright authentication](https://playwright.dev/docs/auth),
[fixtures](https://playwright.dev/docs/test-fixtures), and
[parameterized PostgreSQL queries](https://node-postgres.com/features/queries).

## Build and preview

Create the production bundle:

```sh
  npm run build
```

Vite writes the output to `dist/`. Environment values are included at build time, so configure them before building and
rebuild when they change. A successful build checks bundling; it does not verify Firebase credentials or backend
connectivity.

## Versioned CI/CD releases

GitLab creates and publishes the production image only when a tag in `DEV-X.Y.Z` format is pushed and the tagged commit
belongs to `main`. The `X.Y.Z` component follows Semantic Versioning. Tags without the uppercase `DEV-` prefix, with
leading zeroes, prerelease identifiers, or build metadata do not start a release. Branch and merge request pipelines
only validate the frontend; pushing or merging a commit into `main` does not run the `build`, `package`, or `push_image`
stages.

Before publishing the first release, configure these project variables under **Settings > CI/CD > Variables**:

| Variable                            | Required | Notes                                          |
|-------------------------------------|----------|------------------------------------------------|
| `VITE_FIREBASE_API_KEY`             | Yes      | Firebase web application configuration         |
| `VITE_FIREBASE_AUTH_DOMAIN`         | Yes      | Firebase web application configuration         |
| `VITE_FIREBASE_PROJECT_ID`          | Yes      | Firebase web application configuration         |
| `VITE_FIREBASE_STORAGE_BUCKET`      | Yes      | Firebase web application configuration         |
| `VITE_FIREBASE_MESSAGING_SENDER_ID` | Yes      | Firebase web application configuration         |
| `VITE_FIREBASE_APP_ID`              | Yes      | Firebase web application configuration         |
| `VITE_API_BASE_URL`                 | Yes      | Public production API URL, including `/api/v1` |

These values are compiled into the browser bundle and therefore must not contain server-side secrets. Mark them as
protected so they are exposed only to protected refs. GitLab supplies `CI_REGISTRY`, `CI_REGISTRY_IMAGE`,
`CI_REGISTRY_USER`, and `CI_REGISTRY_PASSWORD` automatically when the project's Container Registry is enabled.

Under **Settings > Repository > Protected tags**, protect the `DEV-*.*.*` pattern and restrict tag creation to the
release maintainers. The pipeline still applies the stricter `DEV-X.Y.Z` validation. Protected tags are also required
for protected CI/CD variables to be available to release jobs.

To publish a release, update local `main`, create the tag manually on the intended commit, and push only that tag:

```sh
# Start from the current main branch so the tag passes the ancestry check.
git switch main
git pull --ff-only origin main

# Replace DEV-1.2.3 with the new release version; do not reuse an existing version.
git tag -a DEV-1.2.3 -m "Release DEV-1.2.3"
git push origin DEV-1.2.3
```

The `build` stage creates `dist/` once and passes it as an artifact. The `package` stage puts that artifact into the
Nginx image and exports the image as a temporary pipeline artifact. Finally, the `push_image` stage loads that image and
publishes it as `$CI_REGISTRY_IMAGE:DEV-1.2.3`. A validly formatted tag on a commit outside `main` fails the release
validation before any of those stages can run. The Docker-in-Docker package and push jobs require a GitLab runner
configured for privileged containers.

Preview the build locally:

```sh
  npm run preview
```

Open the address printed in the terminal. Preview is intended for local verification. A production web server must serve
`dist/` and fall back to `index.html` for client-side routes such as `/cart`, `/login`, and `/account`.

## Local HTTPS certificate

Requires OpenSSL 3 or later, available through `PATH`. Check the installation with `openssl version`.

OpenSSL references:

- [Certificate generation with openssl req](https://docs.openssl.org/3.5/man1/openssl-req/#examples)
- [Subject Alternative Name, including IP addresses](https://docs.openssl.org/3.5/man5/x509v3_config/#subject-alternative-name)

Run from the repository root using your LAN IP (`ipconfig` on Windows or `ip address` on Linux).
The commands write `certs/server.crt` and `certs/server.key`, replacing existing files.

### Windows (PowerShell)

```powershell
$localIp = Read-Host 'Enter your local network IP address'
New-Item -ItemType Directory -Path certs -Force | Out-Null
openssl req -x509 -newkey rsa:2048 -sha256 -noenc -days 365 `
  -subj "/CN=$localIp" `
  -addext "subjectAltName=IP:$localIp" `
  -addext 'basicConstraints=critical,CA:FALSE' `
  -addext 'extendedKeyUsage=serverAuth' `
  -keyout certs/server.key -out certs/server.crt
```

If OpenSSL cannot locate `openssl.cnf`, set its path and retry:

```powershell
$env:OPENSSL_CONF = Read-Host 'Enter the full path to your openssl.cnf file'
```

### Linux (shell)

```sh
printf 'Enter your local network IP address: '
read -r local_ip
mkdir -p certs
umask 077
openssl req -x509 -newkey rsa:2048 -sha256 -noenc -days 365 \
  -subj "/CN=$local_ip" \
  -addext "subjectAltName=IP:$local_ip" \
  -addext 'basicConstraints=critical,CA:FALSE' \
  -addext 'extendedKeyUsage=serverAuth' \
  -keyout certs/server.key -out certs/server.crt
```

### Verify the certificate

```sh
openssl x509 -in certs/server.crt -noout -subject -dates -ext subjectAltName
openssl verify -CAfile certs/server.crt certs/server.crt
```

Confirm that the SAN contains your LAN IP. Certificate files are excluded from Git and the frontend image.

## Run with HTTPS

Requires Docker with Compose support and Linux containers. Configure `.env` and generate the certificate first.

```sh
docker compose up --build -d
```

Open `https://<your-LAN-IP>`, using the IP entered when generating the certificate. The browser will display a warning
for the self-signed certificate.

The `lb` service accepts HTTPS on port 443 and forwards requests to `web` on port 80 through the `front-end` network.
The Nginx configuration and certificates are mounted read-only. Vite configuration is read from `.env` at build time.
For API requests from the HTTPS page, `VITE_API_BASE_URL` must use a browser-accessible HTTPS backend address.

Nginx references: [HTTPS configuration](https://nginx.org/en/docs/http/ngx_http_ssl_module.html)
and [proxy headers](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_set_header).

Stop the services:

```sh
docker compose down
```

## Project structure

```text
public/              Static files served without transformation
src/
  assets/            Images used by the interface
  mocks/             Mock products and initial cart items
  models/            Product and cart item data structures
  routes/            Route definitions and client-side navigation
  services/          Firebase authentication, API requests, and mock data services
  styles/            Shared theme, page styles, and component styles
  viewmodels/        Presentation state and user actions
  views/             Interface rendering and event handling
  compositions.js    Shared service instances
  main.js            Application entry point
tests/
  unit/              Vitest unit tests
  integration/       Playwright scenarios, reusable fixtures, setup, and controlled data
playwright.config.js Integration projects, reports, and browser settings
index.html           Application root containers
```

Views render the interface, ViewModels manage presentation state, and services provide data or access external systems.
Shared components are mounted through `src/views/sharedViews.js`. Theme variables are defined in `src/styles/theme.css`.

## Route permissions

Declare access alongside each route's `createView` in `src/routes/router.js`:

| Configuration | Access |
|---------------|--------|
| No access restriction | Public |
| `authenticated: true` | Any signed-in user |
| `roles: ['Customer']` | A signed-in user with at least one listed role |

Use the token role names `Admin`, `Salesperson`, and `Customer`. The router sends visitors without a session to
`/login` and users without an allowed role to `/unauthorized`. Direct URL access and browser history use the same checks.
Roles are read from Firebase's `role` claim and checked again when the ID token refreshes.

The shared API client redirects HTTP 403 responses to `/unauthorized`. Resource ownership remains a backend check;
route permissions do not replace API authorization.

See [Firebase custom claims](https://firebase.google.com/docs/auth/admin/custom-claims) for role assignment and token updates.

## Troubleshooting

| Symptom                                                                 | Check                                                                                                        |
|-------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------|
| Blank page with `Missing Firebase configuration` in the browser console | Confirm `.env` is in the repository root, fill the required Firebase values, and restart Vite                |
| Firebase sign-in or registration fails                                  | Check the web configuration, Email/Password provider, authorized domain, and browser error message           |
| API requests fail                                                       | Check the backend address, running backend, Firebase project, signed-in session, and allowed frontend origin |
| A deployed route returns 404 after refresh                              | Configure the web server to return `index.html` for application routes                                       |
