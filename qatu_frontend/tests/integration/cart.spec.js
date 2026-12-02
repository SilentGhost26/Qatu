import { test, expect } from './cart.fixtures.js';
import { sessionPath } from './support/auth.js';
import { createAuthenticatedApi } from './support/api.js';
import { setCartProductStock } from './data/cartData.js';

test('an authenticated customer can access their cart and see its products and quantities', async ({ page, cartData }, testInfo) => {
    const own = cartData.customers['customer-a'];
    await page.goto('/cart');

    await expect(page.getByRole('heading', { name: 'Your cart', exact: true })).toBeVisible();
    const row = page.locator(`[data-product-id="${own.productId}"]`);
    await expect(page.locator('[data-cart-items] > li')).toHaveCount(1);
    await expect(row.getByRole('heading', { name: own.productName, exact: true })).toBeVisible();
    await expect(row.getByRole('spinbutton', { name: `Quantity for ${own.productName}` })).toHaveValue('2');
    await expect(row.locator('[data-item-price]')).toHaveText('$50.00');
    await expect(row.locator('[data-item-subtotal]')).toHaveText('$100.00');
    await expect(page.locator('[data-cart-total]')).toHaveText('$100.00');
    await expect(row.locator('[data-item-warning]')).toBeHidden();
    await testInfo.attach('own-cart', { body: await page.screenshot({ fullPage: true }), contentType: 'image/png' });
});

test('an item that runs out of stock stays visible with an unavailable warning', async ({ page, database, cartData }, testInfo) => {
    const own = cartData.customers['customer-a'];
    await page.goto('/cart');
    const row = page.locator(`[data-product-id="${own.productId}"]`);
    await expect(row.getByRole('heading', { name: own.productName, exact: true })).toBeVisible();
    await expect(row.locator('[data-item-warning]')).toBeHidden();

    await setCartProductStock(database, cartData, 'customer-a', 0);
    await page.reload();

    await expect(page.locator('[data-cart-items] > li')).toHaveCount(1);
    await expect(row.getByRole('heading', { name: own.productName, exact: true })).toBeVisible();
    await expect(row.getByRole('spinbutton', { name: `Quantity for ${own.productName}` })).toHaveValue('2');
    await expect(row.locator('[data-item-warning]')).toBeVisible();
    await expect(row.locator('[data-item-warning]')).toHaveText('This product is no longer available. Remove it to continue.');
    await testInfo.attach('out-of-stock-warning', { body: await page.screenshot({ fullPage: true }), contentType: 'image/png' });
});

test('a customer cannot view another customer cart by supplying its identifiers', async ({ page, browser, playwright, baseURL, cartData, cleanup }, testInfo) => {
    const owner = cartData.customers['customer-a'];
    const other = cartData.customers['customer-b'];
    await page.goto('/cart');
    await expect(page.getByRole('heading', { name: owner.productName, exact: true })).toBeVisible();
    await expect(page.getByRole('heading', { name: other.productName, exact: true })).toHaveCount(0);

    const otherContext = await browser.newContext({ baseURL, storageState: sessionPath('customer-b') });
    cleanup(() => otherContext.close());
    const otherApi = await createAuthenticatedApi(playwright, otherContext, baseURL);
    cleanup(() => otherApi.dispose());
    const response = await otherApi.get('carts', {
        params: { cartId: owner.cartId, ownerId: owner.ownerId, firebaseUid: owner.firebaseUid },
    });
    expect(response.status()).toBe(200);
    const cart = await response.json();
    expect(cart.id).toBe(other.cartId);
    expect(cart.id).not.toBe(owner.cartId);
    expect(cart.items.items.map(item => item.productId)).toEqual([other.productId]);
    expect(JSON.stringify(cart)).not.toContain(owner.productId);
    expect(JSON.stringify(cart)).not.toContain(owner.productName);

    const otherPage = await otherContext.newPage();
    await otherPage.goto(`/cart?cartId=${owner.cartId}`);
    await expect(otherPage.locator('[data-cart-items] > li')).toHaveCount(1);
    await expect(otherPage.getByRole('heading', { name: other.productName, exact: true })).toBeVisible();
    await expect(otherPage.getByRole('heading', { name: owner.productName, exact: true })).toHaveCount(0);
    await expect(otherPage.getByRole('spinbutton', { name: `Quantity for ${other.productName}` })).toHaveValue('3');
    await expect(otherPage.locator('[data-cart-total]')).toHaveText('$60.00');
    await testInfo.attach('customer-a-cart', { body: await page.screenshot({ fullPage: true }), contentType: 'image/png' });
    await testInfo.attach('customer-b-cart', { body: await otherPage.screenshot({ fullPage: true }), contentType: 'image/png' });
});
