import { fileURLToPath } from 'node:url';
import { loadEnv } from 'vite';

const projectRoot = fileURLToPath(new URL('../../../', import.meta.url));

/**
 * Creates an API client with the selected session's Firebase token, without forcing token renewal.
 * Requires VITE_API_BASE_URL and the frontend's modules to be served by Vite.
 * @param {Pick<typeof import('@playwright/test'), 'request'>} playwright Playwright API request factory.
 * @param {import('@playwright/test').BrowserContext} context Context containing the restored Firebase session.
 * @param {string} baseURL Root URL of the Vite-served frontend.
 * @returns {Promise<import('@playwright/test').APIRequestContext>} Client the caller must dispose after use.
 * @throws {Error} If configuration, navigation, token retrieval or client creation fails.
 */
export async function createAuthenticatedApi(playwright, context, baseURL) {
    const env = loadEnv('test', projectRoot, 'VITE_API_BASE_URL');
    const apiURL = env.VITE_API_BASE_URL?.trim().replace(/\/+$/, '');
    if (!apiURL) throw new Error('Configure VITE_API_BASE_URL before preparing API clients.');
    if (!baseURL) throw new Error('Configure E2E_BASE_URL before preparing API clients.');
    const page = await context.newPage();
    try {
        await page.goto(baseURL);
        const token = await page.evaluate(readToken, baseURL);
        return await playwright.request.newContext({
            baseURL: `${apiURL}/`,
            extraHTTPHeaders: { Authorization: `Bearer ${token}` },
            ignoreHTTPSErrors: true 
        });
    } finally {
        await page.close();
    }
}

/**
 * Runs inside the browser and reads a token through the Vite-served authentication module.
 * @param {string} appURL Root URL of the frontend serving the application modules.
 * @returns {Promise<string>} Firebase ID token, without requesting a forced refresh.
 * @throws {Error} If the module cannot load or the current session cannot provide a token.
 */
async function readToken(appURL) {
    const moduleRoot = appURL.endsWith('/') ? appURL : `${appURL}/`;
    const { getIdToken } = await import(new URL('src/services/auth.service.js', moduleRoot).href);
    return getIdToken();
}
