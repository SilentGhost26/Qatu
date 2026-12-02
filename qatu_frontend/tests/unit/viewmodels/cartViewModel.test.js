import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CartViewModel } from '../../../src/viewmodels/cartViewModel.js';
import { createCart, createCartItem, createOrder } from '../utils/models-mocks.js';
import { createCartServiceMock } from '../utils/services-mocks.js';

describe('CartViewModel', () => {
    let service;
    let viewModel;

    beforeEach(() => {
        service = createCartServiceMock();
        viewModel = new CartViewModel(service);
    });

    it('load - receives a valid cart - stores items total and derived state', async () => {
        await viewModel.load();

        expect(viewModel.items).toEqual(createCart().items);
        expect(viewModel.total).toBe(250);
        expect(viewModel.itemCount).toBe(1);
        expect(viewModel.isEmpty).toBe(false);
    });

    it('updateQuantity - receives a valid quantity - delegates to the service and replaces state', async () => {
        service.updateQuantity.mockResolvedValue(createCart({
            items: [createCartItem({ quantity: 3, subtotal: 375 })], total: 375,
        }));

        await viewModel.updateQuantity('product-1', 3);

        expect(service.updateQuantity).toHaveBeenCalledWith('product-1', 3);
        expect(viewModel.total).toBe(375);
    });

    it('removeItem - receives an existing item - delegates to the service and clears state', async () => {
        await viewModel.load();

        await viewModel.removeItem('product-1');

        expect(service.removeItem).toHaveBeenCalledWith('product-1');
        expect(viewModel.isEmpty).toBe(true);
    });

    it('generateOrder - runs with available items - maps product names and clears the cart', async () => {
        await viewModel.load();

        const order = await viewModel.generateOrder();

        expect(order).toEqual(createOrder());
        expect(viewModel.items).toEqual([]);
        expect(viewModel.total).toBe(0);
    });

    it('load - receives an invalid cart - rejects without accepting service data', async () => {
        service.getCart.mockResolvedValue({ id: 'cart-1', items: null });

        await expect(viewModel.load()).rejects.toThrow('Invalid cart data received from the service.');
    });

    it('updateQuantity - receives a fractional quantity - rejects without service communication', async () => {
        await expect(viewModel.updateQuantity('product-1', 1.5)).rejects.toThrow(RangeError);
        expect(service.updateQuantity).not.toHaveBeenCalled();
    });

    it('generateOrder - runs with an empty cart - rejects without service communication', async () => {
        await expect(viewModel.generateOrder()).rejects.toThrow('Add products to your cart before placing an order.');
        expect(service.generateOrder).not.toHaveBeenCalled();
    });

    it('generateOrder - finds an unavailable item - rejects with a product-specific message', async () => {
        service.getCart.mockResolvedValue(createCart({ items: [createCartItem({ isAvailable: false })] }));
        await viewModel.load();

        await expect(viewModel.generateOrder()).rejects.toThrow('Headphones is no longer available.');
    });

    it('updateQuantity - receives the minimum valid quantity - accepts the boundary value', async () => {
        service.updateQuantity.mockResolvedValue(createCart({ items: [createCartItem({ quantity: 1 })] }));

        await viewModel.updateQuantity('product-1', 1);

        expect(service.updateQuantity).toHaveBeenCalledWith('product-1', 1);
    });

    it('items - receives an external mutation - preserves the internal state boundary', async () => {
        await viewModel.load();
        const exposedItems = viewModel.items;

        exposedItems[0].quantity = 99;

        expect(viewModel.items[0].quantity).toBe(2);
    });
});
