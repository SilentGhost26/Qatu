import { test as base, expect } from '@playwright/test';
import { sessionPath } from './support/auth.js';
import { createAuthenticatedApi } from './support/api.js';

/**
 * @callback CleanupAction
 * @param {import('@playwright/test').APIRequestContext} api Authenticated client, still open during cleanup.
 * @returns {void|Promise<unknown>} Completes cleanup; any resolved value is ignored.
 */

/**
 * @callback RegisterCleanup
 * @param {CleanupAction} action Operation to run after the test.
 * @returns {number} Number of registered cleanup operations.
 */

/**
 * @typedef {Object} IntegrationFixtures
 * @property {string} account Saved account alias selected with test.use; defaults to customer-a.
 * @property {import('@playwright/test').APIRequestContext} api Authenticated client disposed after dependent fixtures.
 * @property {RegisterCleanup} cleanup Registers actions executed in reverse order after the test.
 */

/**
 * Shares saved sessions, API access and cleanup without coupling fixtures to a feature.
 * Every cleanup action is attempted; failures are reported together as AggregateError.
 * @see IntegrationFixtures
 */
export const test = base.extend({
    account: ['customer-a', { option: true }],
    storageState: async ({ account }, use) => {
        await use(sessionPath(account));
    },
    api: async ({ playwright, context, baseURL }, use) => {
        const api = await createAuthenticatedApi(playwright, context, baseURL);
        try {
            await use(api);
        } finally {
            await api.dispose();
        }
    },
    cleanup: async ({ api }, use) => {
        const actions = [];
        const failures = [];
        try {
            await use(action => actions.push(action));
        } finally {
            for (const action of actions.reverse()) {
                try {
                    await action(api);
                } catch (error) {
                    failures.push(error);
                }
            }
            if (failures.length) throw new AggregateError(failures, 'Test data cleanup failed.');
        }
    },
});

export { expect };
