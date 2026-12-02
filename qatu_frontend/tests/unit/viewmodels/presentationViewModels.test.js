import { describe, expect, it, vi } from 'vitest';
import { FooterViewModel } from '../../../src/viewmodels/footerViewModel.js';
import { HeaderViewModel } from '../../../src/viewmodels/headerViewModel.js';
import { OrderConfirmationViewModel } from '../../../src/viewmodels/orderConfirmationViewModel.js';
import { ProductCardViewModel } from '../../../src/viewmodels/productCardViewModel.js';
import { createOrder, createPresentationProduct } from '../utils/models-mocks.js';

describe('presentation viewmodels', () => {
    it('HeaderViewModel.updateSearchQuery - receives a query - stores it and notifies subscribers', () => {
        const listener = vi.fn();
        const viewModel = new HeaderViewModel(vi.fn(), vi.fn());
        viewModel.subscribe(listener);

        viewModel.updateSearchQuery('headphones');

        expect(viewModel.searchString).toBe('headphones');
        expect(listener).toHaveBeenCalledTimes(2);
    });

    it('HeaderViewModel.submitSearch - search is unavailable - delegates the unavailable action', () => {
        const unavailable = vi.fn();
        const viewModel = new HeaderViewModel(vi.fn(), unavailable);

        viewModel.submitSearch();

        expect(unavailable).toHaveBeenCalledOnce();
    });

    it('HeaderViewModel.navigateTo - receives a route - delegates the route', () => {
        const navigate = vi.fn();
        const viewModel = new HeaderViewModel(navigate, vi.fn());

        viewModel.navigateTo('/cart');

        expect(navigate).toHaveBeenCalledWith('/cart');
    });

    it('FooterViewModel.getters - read academic data - expose immutable presentation values', () => {
        const viewModel = new FooterViewModel();

        expect(viewModel.brand).toBe('Qatu');
        expect(viewModel.students).toHaveLength(4);
        expect(viewModel.instructors).toHaveLength(2);
        expect(Object.isFrozen(viewModel.students)).toBe(true);
    });

    it('ProductCardViewModel.getters - read product data - expose presentation values', () => {
        const product = createPresentationProduct();
        const viewModel = new ProductCardViewModel(vi.fn(), product, vi.fn(), vi.fn());

        expect(viewModel).toMatchObject({
            title: product.title, description: product.description, price: product.price,
            route: product.route, imagePath: product.imagePath, altText: product.altText,
        });
    });

    it('ProductCardViewModel.navigateTo - runs for a product - delegates the product route', () => {
        const navigate = vi.fn();
        const product = createPresentationProduct();
        const viewModel = new ProductCardViewModel(navigate, product, vi.fn(), vi.fn());

        viewModel.navigateTo();

        expect(navigate).toHaveBeenCalledWith(product.route);
    });

    it('ProductCardViewModel.onFavorite - favorites are unavailable - delegates the unavailable action', () => {
        const unavailable = vi.fn();
        const viewModel = new ProductCardViewModel(vi.fn(), createPresentationProduct(), unavailable, vi.fn());

        viewModel.onFavorite();

        expect(unavailable).toHaveBeenCalledOnce();
    });

    it('ProductCardViewModel.onAddProduct - runs with a cart dependency - delegates the complete product', async () => {
        const addToCart = vi.fn().mockResolvedValue(undefined);
        const product = createPresentationProduct();
        const viewModel = new ProductCardViewModel(vi.fn(), product, vi.fn(), addToCart);

        await viewModel.onAddProduct();

        expect(addToCart).toHaveBeenCalledWith(product);
    });

    it('OrderConfirmationViewModel.constructor - receives a valid order - normalizes a missing product name', () => {
        const order = createOrder({ items: [{ productId: 'product-1', quantity: 1, unitPrice: 125, subtotal: 125 }] });

        const viewModel = new OrderConfirmationViewModel(order);

        expect(viewModel.hasOrder).toBe(true);
        expect(viewModel.order.items[0].productName).toBeNull();
    });

    it('ProductCardViewModel.onAddProduct - runs without a cart dependency - reports the unavailable action', async () => {
        const unavailable = vi.fn();
        const viewModel = new ProductCardViewModel(vi.fn(), createPresentationProduct(), unavailable);

        await viewModel.onAddProduct();

        expect(unavailable).toHaveBeenCalledOnce();
    });

    it('OrderConfirmationViewModel.constructor - receives an invalid order - stores unavailable state', () => {
        const viewModel = new OrderConfirmationViewModel({ id: 3, items: [], total: 0 });

        expect(viewModel.hasOrder).toBe(false);
        expect(viewModel.order).toBeNull();
    });

    it('OrderConfirmationViewModel.order - returned order is mutated - preserves the nested boundary state', () => {
        const viewModel = new OrderConfirmationViewModel(createOrder());
        const exposedOrder = viewModel.order;

        exposedOrder.items[0].quantity = 99;

        expect(viewModel.order.items[0].quantity).toBe(2);
    });
});
