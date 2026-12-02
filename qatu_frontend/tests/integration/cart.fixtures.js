import { test as authenticatedTest, expect } from './fixtures.js';
import { openTestDatabase } from './support/database.js';
import { seedCartData, deleteCartData } from './data/cartData.js';

/**
 * @typedef {Object} CartFixtures
 * @property {import('pg').Client} database Connection shared by fixture setup, stock changes and cleanup.
 * @property {import('./data/cartData.js').CartScenario} cartData Distinct carts and products for both customers.
 */

/**
 * Adds isolated cart data without changing the shared authenticated account selection.
 * The scenario is removed before the database connection closes, including when a test fails.
 * @see CartFixtures
 */
export const test = authenticatedTest.extend({
    database: async ({}, use) => {
        const database = await openTestDatabase();
        try {
            await use(database);
        } finally {
            await database.end();
        }
    },
    cartData: async ({ database }, use) => {
        const data = await seedCartData(database);
        try {
            await use(data);
        } finally {
            await deleteCartData(database, data);
        }
    },
});

export { expect };
