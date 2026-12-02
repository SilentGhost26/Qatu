import { randomUUID } from 'node:crypto';
import { test as authenticatedTest, expect } from './fixtures.js';
import { openTestDatabase } from './support/database.js';
import { readAccount } from './support/auth.js';
import { deleteProductsByPrefix } from './data/productData.js';

/**
 * @typedef {Object} ProductFixtures
 * @property {import('pg').Client} database Connection used for cleanup.
 * @property {{prefix: string, name: (label: string) => string}} productRun Unique product names for this test.
 */

/**
 * Runs as the seller account and removes every product created with the run prefix, even if the test fails.
 * @see ProductFixtures
 */
export const test = authenticatedTest.extend({
    account: ['seller-a', { option: true }],
    database: async ({}, use) => {
        const database = await openTestDatabase();
        try {
            await use(database);
        } finally {
            await database.end();
        }
    },
    productRun: async ({ database, account }, use) => {
        const prefix = `e2e-add-${randomUUID().slice(0, 8)}`;
        try {
            await use({ prefix, name: label => `${prefix} ${label}` });
        } finally {
            await deleteProductsByPrefix(database, readAccount(account).email, prefix);
        }
    },
});

export { expect };