import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../../src/services/apiError.js';
import { createCartItem, createOrder } from '../utils/models-mocks.js';
import { createJsonResponse } from '../utils/services-mocks.js';

const { apiRequestMock } = vi.hoisted(() => ({ apiRequestMock: vi.fn() }));
vi.mock('../../../src/services/api.service.js', () => ({ apiRequest: apiRequestMock }));

import { CartService } from '../../../src/services/cartService.js';

describe('CartService', () => {
    let service;

    beforeEach(() => {
        service = new CartService();
    });

    it('getCart - receives multiple pages - aggregates all items and stores the cart identifier', async () => {
        apiRequestMock
            .mockResolvedValueOnce(createJsonResponse({
                id: 'cart-1', total: 375,
                items: { items: [createCartItem()], totalPages: 2 },
            }))
            .mockResolvedValueOnce(createJsonResponse({
                id: 'cart-1', total: 375,
                items: { items: [createCartItem({ productId: 'product-2', subtotal: 125 })], totalPages: 2 },
            }));

        const result = await service.getCart();

        expect(result).toMatchObject({ id: 'cart-1', total: 375 });
        expect(result.items).toHaveLength(2);
        expect(apiRequestMock).toHaveBeenNthCalledWith(2, 'carts?pageNumber=2&pageSize=100');
    });

    it('addItem - receives a product and quantity - posts JSON and returns a normalized cart', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({ id: 'cart-1', items: [createCartItem()], total: 250 }));

        const result = await service.addItem('product-1', 2);

        expect(apiRequestMock).toHaveBeenCalledWith('carts/items', {
            method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ productId: 'product-1', quantity: 2 }),
        });
        expect(result.total).toBe(250);
    });

    it('updateQuantity - runs after loading the cart - patches the encoded cart item route', async () => {
        apiRequestMock
            .mockResolvedValueOnce(createJsonResponse({
                id: 'cart/1', total: 250, items: { items: [createCartItem()], totalPages: 1 },
            }))
            .mockResolvedValueOnce(createJsonResponse({ id: 'cart/1', items: [createCartItem({ quantity: 3 })], total: 375 }));

        await service.updateQuantity('product/1', 3);

        expect(apiRequestMock).toHaveBeenLastCalledWith('carts/cart%2F1/items/product%2F1/quantity', {
            method: 'PATCH', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ quantity: 3 }),
        });
    });

    it('removeItem - runs with a known cart - deletes the product and returns updated state', async () => {
        apiRequestMock
            .mockResolvedValueOnce(createJsonResponse({ id: 'cart-1', items: [createCartItem()], total: 250 }))
            .mockResolvedValueOnce(createJsonResponse({ id: 'cart-1', items: [], total: 0 }));
        await service.addItem('product-1', 2);

        const result = await service.removeItem('product-1');

        expect(apiRequestMock).toHaveBeenLastCalledWith('carts/cart-1/items/product-1', { method: 'DELETE' });
        expect(result).toEqual({ id: 'cart-1', items: [], total: 0 });
    });

    it('generateOrder - receives a valid response - returns the created order', async () => {
        const order = createOrder();
        apiRequestMock
            .mockResolvedValueOnce(createJsonResponse({ id: 'cart-1', items: [createCartItem()], total: 250 }))
            .mockResolvedValueOnce(createJsonResponse(order));
        await service.addItem('product-1', 2);

        await expect(service.generateOrder()).resolves.toEqual(order);
    });

    it('getCart - receives an invalid page response - rejects with TypeError', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({ items: [] }));

        await expect(service.getCart()).rejects.toThrow('The cart API returned an invalid response.');
    });

    it('updateQuantity - receives an empty backend cart - rejects with a not found ApiError', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({
            id: null, total: 0, items: { items: [], totalPages: 1 },
        }));

        await expect(service.updateQuantity('product-1', 1)).rejects.toMatchObject({ status: 404 });
    });

    it('generateOrder - receives a malformed order - rejects with TypeError', async () => {
        apiRequestMock
            .mockResolvedValueOnce(createJsonResponse({ id: 'cart-1', items: [createCartItem()], total: 250 }))
            .mockResolvedValueOnce(createJsonResponse({ id: 'order-1', items: [], total: Number.NaN }));
        await service.addItem('product-1', 2);

        await expect(service.generateOrder()).rejects.toThrow('The order API returned an invalid response.');
    });

    it('getCart - receives one empty page - returns the cart boundary state', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({
            id: null, total: 0, items: { items: [], totalPages: 0 },
        }));

        await expect(service.getCart()).resolves.toEqual({ id: null, items: [], total: 0 });
    });
});
