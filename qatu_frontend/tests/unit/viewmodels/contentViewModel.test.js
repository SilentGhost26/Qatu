import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ContentViewModel } from '../../../src/viewmodels/contentViewModel.js';
import { ApiError } from '../../../src/services/apiError.js';
import { createPresentationProduct } from '../utils/models-mocks.js';
import { createCartServiceMock, createProductCatalogServiceMock } from '../utils/services-mocks.js';

describe('ContentViewModel', () => {
    let navigate;
    let unavailable;
    let loadError;
    let notify;
    let catalog;
    let cart;
    let viewModel;

    beforeEach(() => {
        navigate = vi.fn();
        unavailable = vi.fn();
        loadError = vi.fn();
        notify = vi.fn();
        catalog = createProductCatalogServiceMock();
        cart = createCartServiceMock();
        viewModel = new ContentViewModel(navigate, unavailable, catalog, loadError, cart, notify);
    });

    it('load - receives successful service responses - stores categories products and pagination state', async () => {
        await viewModel.load();

        expect(viewModel.categories).toEqual(['Electronics']);
        expect(viewModel.products).toHaveLength(1);
        expect(viewModel.isLoading).toBe(false);
        expect(viewModel.hasMore).toBe(false);
    });

    it('subscribe - registers a listener - emits initial state and later load updates', async () => {
        const listener = vi.fn();

        viewModel.subscribe(listener);
        await viewModel.load();

        expect(listener).toHaveBeenCalledTimes(4);
    });

    it('selectCategory - receives an existing category - reloads the first page using that category', async () => {
        await viewModel.load();
        catalog.getProducts.mockClear();

        await viewModel.selectCategory('Electronics');

        expect(viewModel.selectedCategory).toBe('Electronics');
        expect(catalog.getProducts).toHaveBeenCalledWith({ pageNumber: 1, pageSize: 8, category: 'Electronics' });
    });

    it('showMore - finds another page - appends products', async () => {
        catalog.getProducts
            .mockResolvedValueOnce({ items: [createPresentationProduct()], pageNumber: 1, totalPages: 2 })
            .mockResolvedValueOnce({ items: [createPresentationProduct({ productId: 'product-2' })], pageNumber: 2, totalPages: 2 });
        await viewModel.load();

        await viewModel.showMore();

        expect(viewModel.products.map(product => product.productId)).toEqual(['product-1', 'product-2']);
    });

    it('addToCart - receives a successful service response - notifies the product addition', async () => {
        const product = createPresentationProduct();

        await viewModel.addToCart(product);

        expect(cart.addItem).toHaveBeenCalledWith('product-1', 1);
        expect(notify).toHaveBeenCalledWith('Headphones was added to your cart.');
    });

    it('navigateToProduct - receives a product route - delegates navigation', () => {
        viewModel.navigateToProduct('/products/product-1');

        expect(navigate).toHaveBeenCalledWith('/products/product-1');
    });

    it('load - category retrieval fails - reports the error and still loads products', async () => {
        catalog.getCategories.mockRejectedValue(new Error('Unavailable'));
        vi.spyOn(console, 'error').mockImplementation(() => {});

        await viewModel.load();

        expect(loadError).toHaveBeenCalledWith('Unable to load categories. Please try again later.');
        expect(viewModel.products).toHaveLength(1);
    });

    it('load - product retrieval fails - reports the error and leaves loading state', async () => {
        catalog.getProducts.mockRejectedValue(new Error('Unavailable'));
        vi.spyOn(console, 'error').mockImplementation(() => {});

        await viewModel.load();

        expect(loadError).toHaveBeenCalledWith('Unable to load products. Please try again later.');
        expect(viewModel.isLoading).toBe(false);
    });

    it('addToCart - receives an unauthorized error - notifies and redirects to login', async () => {
        cart.addItem.mockRejectedValue(new ApiError('Unauthorized', 401));

        await viewModel.addToCart(createPresentationProduct());

        expect(notify).toHaveBeenCalledWith('Sign in to add products to your cart.');
        expect(navigate).toHaveBeenCalledWith('/login');
    });

    it('addToCart - receives a forbidden error - produces no duplicate notification', async () => {
        cart.addItem.mockRejectedValue(new ApiError('Forbidden', 403));

        await viewModel.addToCart(createPresentationProduct());

        expect(notify).not.toHaveBeenCalled();
    });

    it('selectCategory - receives an unknown category - performs no request at the boundary', async () => {
        await viewModel.load();
        catalog.getProducts.mockClear();

        await viewModel.selectCategory('Unknown');

        expect(catalog.getProducts).not.toHaveBeenCalled();
    });

    it('showMore - runs on the final page - performs no request at the boundary', async () => {
        await viewModel.load();
        catalog.getProducts.mockClear();

        await viewModel.showMore();

        expect(catalog.getProducts).not.toHaveBeenCalled();
    });
});
