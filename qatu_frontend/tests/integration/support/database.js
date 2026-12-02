import { fileURLToPath } from 'node:url';
import { loadEnv } from 'vite';
import { Client } from 'pg';

const projectRoot = fileURLToPath(new URL('../../../', import.meta.url));

/**
 * Opens the PostgreSQL database used by the backend under test.
 * @returns {Promise<import('pg').Client>} Connected client that the caller must close with end.
 * @throws {Error} If E2E_DATABASE_URL is missing or the database connection fails.
 */
export async function openTestDatabase() {
    const env = loadEnv('test', projectRoot, 'E2E_');
    if (!env.E2E_DATABASE_URL) throw new Error('Configure E2E_DATABASE_URL in .env.test.local.');
    const client = new Client({ connectionString: env.E2E_DATABASE_URL, connectionTimeoutMillis: 5000 });
    try {
        await client.connect();
        return client;
    } catch (error) {
        await client.end();
        throw error;
    }
}

/**
 * Commits a group of fixture operations or rolls them back on failure.
 * @template T
 * @param {import('pg').Client} client Connected client used by every operation in the transaction.
 * @param {() => Promise<T>} operation Fixture operation to run on that same client.
 * @returns {Promise<T>} Result of the committed operation.
 * @throws {Error} If the operation or transaction fails.
 * @throws {AggregateError} If rollback also fails, preserving both errors.
 */
export async function inTransaction(client, operation) {
    await client.query('BEGIN');
    try {
        const result = await operation();
        await client.query('COMMIT');
        return result;
    } catch (error) {
        try {
            await client.query('ROLLBACK');
        } catch (rollbackError) {
            throw new AggregateError([error, rollbackError], 'Fixture transaction and rollback failed.');
        }
        throw error;
    }
}
