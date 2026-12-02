import { mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import { loadEnv } from 'vite';

const projectRoot = fileURLToPath(new URL('../../../', import.meta.url));
const authDirectory = fileURLToPath(new URL('../.auth/', import.meta.url));

/**
 * Resolves the session file under the ignored integration .auth directory.
 * @param {string} account Lowercase account alias, such as customer-a.
 * @returns {string} Absolute path to the account's saved browser state.
 * @throws {TypeError} If the alias does not start with a letter or contains unsupported characters.
 */
export function sessionPath(account) {
    if (!/^[a-z][a-z0-9-]*$/.test(account)) {
        throw new TypeError('Use lowercase letters, digits and hyphens for test account names.');
    }
    return fileURLToPath(new URL(`../.auth/${account}.json`, import.meta.url));
}

/**
 * Reads E2E_<ALIAS>_EMAIL and E2E_<ALIAS>_PASSWORD from the test environment.
 * Hyphens become underscores; customer-a maps to E2E_CUSTOMER_A.
 * @param {string} account Account alias resolved by sessionPath.
 * @returns {{email: string, password: string}} Trimmed email and unchanged password.
 * @throws {TypeError} If the account alias is invalid.
 * @throws {Error} If either credential is missing or environment loading fails.
 */
export function readAccount(account) {
    sessionPath(account);
    const prefix = `E2E_${account.replaceAll('-', '_').toUpperCase()}`;
    const env = loadEnv('test', projectRoot, 'E2E_');
    const email = env[`${prefix}_EMAIL`]?.trim();
    const password = env[`${prefix}_PASSWORD`];
    if (!email || !password) {
        throw new Error(`Configure ${prefix}_EMAIL and ${prefix}_PASSWORD in .env.test.local.`);
    }
    return { email, password };
}

/**
 * Uses the Vite-served account service to authenticate and save Firebase state, including IndexedDB.
 * The backend must be available to complete the Qatu profile registration.
 * @param {import('@playwright/test').Browser} browser Browser used to create an isolated context.
 * @param {string} baseURL Root URL of the Vite-served frontend.
 * @param {string} account Alias whose credentials and state path should be used.
 * @param {string[]} [requiredRoles=[]] Roles the authenticated identity must contain.
 * @returns {Promise<{uid: string, email: string, roles: string[]}>} Verified session identity.
 * @throws {TypeError} If the account alias is invalid.
 * @throws {Error} If configuration, navigation, authentication, identity checks or state persistence fail.
 */
export async function prepareSession(browser, baseURL, account, requiredRoles = []) {
    if (!baseURL) throw new Error('Configure E2E_BASE_URL before preparing sessions.');
    const credentials = readAccount(account);
    const context = await browser.newContext({ baseURL, storageState: { cookies: [], origins: [] } });
    try {
        const page = await context.newPage();
        await page.goto(baseURL);
        const session = await page.evaluate(authenticate, { appURL: baseURL, ...credentials });
        if (!session.uid || session.email?.toLowerCase() !== credentials.email.toLowerCase()) {
            throw new Error(`The session does not match test account ${account}.`);
        }
        if (!requiredRoles.every(role => session.roles.includes(role))) {
            throw new Error(`Test account ${account} requires roles: ${requiredRoles.join(', ')}.`);
        }
        await mkdir(authDirectory, { recursive: true });
        await context.storageState({ path: sessionPath(account), indexedDB: true });
        return session;
    } finally {
        await context.close();
    }
}

/**
 * Runs inside the browser and calls the application's existing account flow.
 * @param {{appURL: string, email: string, password: string}} credentials Frontend URL and test credentials.
 * @returns {Promise<{uid: string|undefined, email: string|null|undefined, roles: string[]}>} Session data for validation.
 * @throws {Error} If module loading, authentication or Qatu profile registration fails.
 */
async function authenticate({ appURL, email, password }) {
    const moduleRoot = appURL.endsWith('/') ? appURL : `${appURL}/`;
    const { registrationService } = await import(new URL('src/compositions.js', moduleRoot).href);
    const { getSession } = await import(new URL('src/services/auth.service.js', moduleRoot).href);
    await registrationService.login(email, password);
    const { user, roles } = await getSession();
    return { uid: user?.uid, email: user?.email, roles };
}
