import { inTransaction } from '../support/database.js';

/**
 * Removes only the products this run created for the seller, including their image rows.
 * Cloudinary files uploaded by the run are not deleted.
 * @param {import('pg').Client} client Connection to the backend's test database.
 * @param {string} sellerEmail Email of the salesperson that created the products.
 * @param {string} prefix Unique product-name prefix of this run.
 * @returns {Promise<void>} Resolves after cleanup commits.
 */
export async function deleteProductsByPrefix(client, sellerEmail, prefix) {
    await inTransaction(client, async () => {
        const result = await client.query(
            `SELECT p."Id" FROM "Products" p
             JOIN "QatuSalespersons" s ON s."Id" = p."SalespersonId"
             JOIN "QatuUsers" u ON u."Id" = s."UserId"
             WHERE lower(u."Email") = $1 AND p."ProductName" LIKE $2`,
            [sellerEmail.toLowerCase(), `${prefix}%`],
        );
        const ids = result.rows.map(row => row.Id);
        await client.query('DELETE FROM "ProductImages" WHERE "ProductId" = ANY($1::uuid[])', [ids]);
        await client.query('DELETE FROM "Products" WHERE "Id" = ANY($1::uuid[])', [ids]);
    });
}