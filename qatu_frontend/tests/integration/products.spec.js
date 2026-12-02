import { fileURLToPath } from 'node:url';
import { test, expect } from './productFixtures.js';
import { sessionPath } from './support/auth.js';

const image = fileURLToPath(new URL('../../src/assets/producto.png', import.meta.url));
const isCreate = response =>
    response.request().method() === 'POST' && new URL(response.url()).pathname.endsWith('/products');

async function openForm(page) {
    if (!page.url().endsWith('/sellers')) await page.goto('/sellers');
    await page.locator('[data-add-product]').click();
    await expect(page.locator('[data-product-dialog]')).toBeVisible();
    await expect(page.locator('[data-category-select] option').first()).toBeAttached();
}

async function fillForm(page, name, { mainImage = true, detailCount = 0 } = {}) {
    const form = page.locator('[data-product-form]');
    await form.locator('[name="productName"]').fill(name);
    await form.locator('[name="costPrice"]').fill('40');
    await form.locator('[name="markupPercentage"]').fill('25');
    await form.locator('[name="stock"]').fill('5');
    await form.locator('[name="description"]').fill('Producto de prueba de integración');
    if (mainImage) await form.locator('[data-main-image]').setInputFiles(image);
    if (detailCount) await form.locator('[data-detail-images]').setInputFiles(Array(detailCount).fill(image));
}

async function save(page, timeout = 30_000) {
    const [response] = await Promise.all([
        page.waitForResponse(isCreate, { timeout }),
        page.locator('[data-save-product]').click(),
    ]);
    return response;
}

test.describe('Adding products', () => {
    test('a created product is visible to the Customer role', async ({ page, browser, baseURL, productRun }) => {
        const name = productRun.name('visible');
        await openForm(page);
        await fillForm(page, name);
        const response = await save(page);
        expect(response.ok()).toBe(true);
        const { id } = await response.json();

        const customer = await browser.newContext({ baseURL, storageState: sessionPath('customer-a') });
        try {
            const customerPage = await customer.newPage();
            await customerPage.goto(`/products/${id}`);
            await expect(customerPage.locator('[data-product-name]')).toHaveText(name);
            await expect(customerPage.locator('[data-product-add]')).toBeVisible();
        } finally {
            await customer.close();
        }
    });

    test('a double click on save creates only one product', async ({ page, api, productRun }) => {
        const name = productRun.name('double-click');
        let posts = 0;
        page.on('request', request => {
            if (request.method() === 'POST' && new URL(request.url()).pathname.endsWith('/products')) posts++;
        });
        await openForm(page);
        await fillForm(page, name);

        await page.locator('[data-save-product]').dblclick();
        await expect(page.locator('[data-product-dialog]')).toBeHidden();

        expect(posts).toBe(1);
        const mine = await (await api.get('products/mine')).json();
        expect(mine.filter(product => product.productName === name)).toHaveLength(1);
    });

    test('submitting the same product again is rejected', async ({ page, productRun }) => {
        test.fail(true, 'Defecto conocido: el backend genera un ProductCode nuevo y no valida duplicados.');
        const name = productRun.name('duplicate');
        await openForm(page);
        await fillForm(page, name);
        expect((await save(page)).ok()).toBe(true);
        await expect(page.locator('[data-product-dialog]')).toBeHidden();

        await openForm(page);
        await fillForm(page, name);
        const second = await save(page);

        expect(second.ok()).toBe(false);
    });

    test('the form does not submit without a main image', async ({ page, productRun }) => {
        let posts = 0;
        page.on('request', request => {
            if (request.method() === 'POST' && new URL(request.url()).pathname.endsWith('/products')) posts++;
        });
        await openForm(page);
        await fillForm(page, productRun.name('no-image'), { mainImage: false });

        await page.locator('[data-save-product]').click();

        expect(await page.locator('[data-main-image]').evaluate(input => input.validity.valueMissing)).toBe(true);
        await expect(page.locator('[data-product-dialog]')).toBeVisible();
        expect(posts).toBe(0);
    });

    test('the API rejects a product without a main image', async ({ api, productRun }) => {
        const response = await api.post('products', {
            multipart: {
                ProductName: productRun.name('api-no-image'),
                Category: 'General',
                CostPrice: '40',
                MarkupPercentage: '25',
                Stock: '5',
                Description: 'Producto de prueba de integración',
            },
        });

        expect(response.status()).toBe(400);
    });

    test('more than 10 additional images are rejected', async ({ page, productRun }) => {
        test.fail(true, 'Defecto conocido: ni el frontend ni el backend limitan las imágenes secundarias.');
        test.setTimeout(120_000);
        await openForm(page);
        await fillForm(page, productRun.name('eleven-images'), { detailCount: 11 });

        const response = await save(page, 90_000);

        expect(response.status()).toBe(400);
    });
});