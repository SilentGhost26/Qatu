import { randomUUID } from 'node:crypto';
import { readAccount } from '../support/auth.js';
import { inTransaction } from '../support/database.js';

/**
 * @typedef {Object} CartCustomer
 * @property {string} email Registered test account email.
 * @property {string} ownerId Backend user identifier.
 * @property {string} firebaseUid Firebase identity of the cart owner.
 * @property {string} cartId Cart created for this scenario.
 * @property {string} productId Product created for this customer.
 * @property {string} productName Distinct product name visible in the cart.
 * @property {string} productCode Distinct code identifying the seeded product.
 * @property {number} costPrice Product cost before markup.
 * @property {number} quantity Quantity stored in this customer's cart.
 */

/**
 * @typedef {Object} CartScenario
 * @property {string} sellerUserId User created only to own the scenario's salesperson.
 * @property {string} salespersonId Salesperson created only to own the scenario's products.
 * @property {Record<string, CartCustomer>} customers Data for customer-a and customer-b.
 */

/**
 * Seeds distinct carts and products for the two authenticated customer accounts.
 * Existing active carts are rejected instead of replacing unrelated data.
 * @param {import('pg').Client} client Connection to the backend's test database.
 * @returns {Promise<CartScenario>} Identifiers required by assertions and scoped cleanup.
 * @throws {Error} If registered customers are missing, have active carts or fixture creation fails.
 */
export async function seedCartData(client) {
    const runId = randomUUID();
    const data = {
        sellerUserId: randomUUID(),
        salespersonId: randomUUID(),
        customers: Object.fromEntries(['customer-a', 'customer-b'].map((account, index) => [account, {
            email: readAccount(account).email.toLowerCase(),
            cartId: randomUUID(),
            productId: randomUUID(),
            productName: `Integration ${account} ${runId.slice(0, 8)}`,
            productCode: `E2E-CART-${runId}-${account}`,
            costPrice: index === 0 ? 40 : 16,
            quantity: index === 0 ? 2 : 3,
        }])),
    };
    await inTransaction(client, () => insertCartData(client, data));
    return data;
}

/**
 * Changes stock only for a product created by this scenario.
 * @param {import('pg').Client} client Connection to the fixture database.
 * @param {CartScenario} data Identifiers returned by seedCartData.
 * @param {string} account Customer alias whose fixture product should change.
 * @param {number} stock Non-negative whole stock, including zero for the exhausted case.
 * @returns {Promise<void>} Resolves once the new stock is persisted.
 * @throws {RangeError} If stock is not a non-negative safe integer.
 * @throws {Error} If the account or its fixture product cannot be found, or the update fails.
 */
export async function setCartProductStock(client, data, account, stock) {
    if (!Number.isSafeInteger(stock) || stock < 0) throw new RangeError('Use a non-negative whole stock.');
    const customer = data.customers[account];
    if (!customer) throw new Error('Unknown cart fixture account.');
    const result = await client.query(
        'UPDATE "Products" SET "InStock" = $1 WHERE "Id" = $2 AND "SalespersonId" = $3',
        [stock, customer.productId, data.salespersonId],
    );
    if (result.rowCount !== 1) throw new Error('The cart fixture product was not found.');
}

/**
 * Removes only this scenario's carts, products and seller, preserving registered customers.
 * @param {import('pg').Client} client Connection used to prepare the fixture.
 * @param {CartScenario} data Identifiers returned by seedCartData.
 * @returns {Promise<void>} Resolves after cleanup commits.
 * @throws {Error} If scoped cleanup or its transaction fails.
 */
export async function deleteCartData(client, data) {
    await inTransaction(client, () => removeCartData(client, data));
}

/**
 * Validates customer ownership and inserts the scenario's records inside the caller's transaction.
 * @param {import('pg').Client} client Client holding the fixture transaction.
 * @param {CartScenario} data Scenario to populate with registered customer identities.
 * @returns {Promise<void>} Resolves once all scenario records have been inserted.
 * @throws {Error} If customers are missing, active carts already exist or an insert fails.
 */
async function insertCartData(client, data) {
    const customers = Object.values(data.customers);
    const result = await client.query(
        `SELECT "Id", "FirebaseUid", lower("Email") AS "Email" FROM "QatuUsers"
         WHERE lower("Email") = ANY($1::text[]) AND NOT "Deleted" AND "Role" = 'Customer'
         FOR UPDATE`,
        [customers.map(customer => customer.email)],
    );
    for (const customer of customers) {
        const user = result.rows.find(row => row.Email === customer.email);
        if (!user) throw new Error('Prepare both registered Customer sessions before seeding cart data.');
        customer.ownerId = user.Id;
        customer.firebaseUid = user.FirebaseUid;
    }
    const active = await client.query(
        'SELECT "Id" FROM "Carts" WHERE "OwnerId" = ANY($1::uuid[]) AND NOT "Deleted" AND NOT "IsCheckedOut"',
        [customers.map(customer => customer.ownerId)],
    );
    if (active.rowCount) throw new Error('Use dedicated customer accounts without existing active carts.');
    const sellerAlias = `e2e-seller-${data.sellerUserId}`;
    await client.query(
        `INSERT INTO "QatuUsers" ("Id", "FirebaseUid", "Username", "Name", "Email", "Role", "CreatedOn", "Deleted")
         VALUES ($1, $2, $2, 'Integration seller', $3, 'Salesperson', now(), false)`,
        [data.sellerUserId, sellerAlias, `${sellerAlias}@example.test`],
    );
    await client.query(
        `INSERT INTO "QatuSalespersons" ("Id", "UserId", "SellerType", "Address", "CreatedOn", "Deleted")
         VALUES ($1, $2, 'Individual', 'Integration test', now(), false)`,
        [data.salespersonId, data.sellerUserId],
    );
    for (const customer of customers) {
        await client.query(
            `INSERT INTO "Products" ("Id", "ProductCode", "ProductName", "Category", "CostPrice", "MarkupPercentage",
             "ProfitMarginPercentage", "InStock", "Description", "SalespersonId", "CreatedOn", "Deleted")
             VALUES ($1, $2, $3, 'General', $4, 25, 20, 10, 'Integration cart product', $5, now(), false)`,
            [customer.productId, customer.productCode, customer.productName, customer.costPrice, data.salespersonId],
        );
        await client.query(
            `INSERT INTO "Carts" ("Id", "OwnerId", "CreatedOn", "Deleted", "IsCheckedOut")
             VALUES ($1, $2, now(), false, false)`,
            [customer.cartId, customer.ownerId],
        );
        await client.query(
            'INSERT INTO "CartItems" ("Id", "CartId", "ProductId", "Quantity", "CreatedOn") VALUES ($1, $2, $3, $4, now())',
            [randomUUID(), customer.cartId, customer.productId, customer.quantity],
        );
    }
}

/**
 * Deletes the scenario's recorded identifiers in foreign-key order inside the caller's transaction.
 * @param {import('pg').Client} client Client holding the cleanup transaction.
 * @param {CartScenario} data Records created by seedCartData.
 * @returns {Promise<void>} Resolves once the scenario records have been removed.
 * @throws {Error} If any scoped delete fails.
 */
async function removeCartData(client, data) {
    const customers = Object.values(data.customers);
    const carts = customers.map(customer => customer.cartId);
    const products = customers.map(customer => customer.productId);
    await client.query('DELETE FROM "CartItems" WHERE "CartId" = ANY($1::uuid[])', [carts]);
    await client.query('DELETE FROM "Carts" WHERE "Id" = ANY($1::uuid[])', [carts]);
    await client.query('DELETE FROM "Products" WHERE "Id" = ANY($1::uuid[]) AND "SalespersonId" = $2', [products, data.salespersonId]);
    await client.query('DELETE FROM "QatuSalespersons" WHERE "Id" = $1 AND "UserId" = $2', [data.salespersonId, data.sellerUserId]);
    await client.query('DELETE FROM "QatuUsers" WHERE "Id" = $1', [data.sellerUserId]);
}
