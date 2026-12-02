import { beforeEach, describe, expect, it, vi } from 'vitest';
import { SellerProfileViewModel } from '../../../src/viewmodels/sellerProfileViewModel.js';

describe('SellerProfileViewModel', () => {
    let service;
    let notify;
    let viewModel;

    beforeEach(() => {
        service = {
            getMyProducts: vi.fn().mockResolvedValue([]),
            createProduct: vi.fn(),
            updateProduct: vi.fn(),
            deleteProduct: vi.fn(),
        };
        notify = vi.fn();
        viewModel = new SellerProfileViewModel(service, notify);
    });

    it('loads backend products and exposes the authenticated seller', async () => {
        const products = Array.from({ length: 8 }, (_, index) => ({ id: String(index) }));
        service.getMyProducts.mockResolvedValue(products);
        const user = { displayName: 'Seller name' };
        viewModel.setUser(user);

        await viewModel.load();

        expect(viewModel.user).toBe(user);
        expect(viewModel.allProducts).toEqual(products);
        expect(viewModel.products).toHaveLength(6);
        expect(viewModel.totalPages).toBe(2);
    });

    it('paginates products and ignores invalid page numbers', async () => {
        service.getMyProducts.mockResolvedValue(Array.from({ length: 7 }, (_, index) => ({ id: String(index) })));
        await viewModel.load();

        viewModel.changePage(2);
        expect(viewModel.page).toBe(2);
        expect(viewModel.products).toHaveLength(1);
        viewModel.changePage(3);
        expect(viewModel.page).toBe(2);
    });

    it('creates, updates, and deletes products then refreshes backend data', async () => {
        await viewModel.saveProduct({ productName: 'New' });
        await viewModel.saveProduct({ productName: 'Edited' }, 'product-1');
        await viewModel.deleteProduct('product-1');

        expect(service.createProduct).toHaveBeenCalledWith({ productName: 'New' });
        expect(service.updateProduct).toHaveBeenCalledWith('product-1', { productName: 'Edited' });
        expect(service.deleteProduct).toHaveBeenCalledWith('product-1');
        expect(service.getMyProducts).toHaveBeenCalledTimes(3);
    });

    it('exposes an error state when the backend list cannot be loaded', async () => {
        service.getMyProducts.mockRejectedValue(new Error('Unavailable'));
        await viewModel.load();

        expect(viewModel.error).toBe(true);
        expect(notify).toHaveBeenCalledWith('Could not load your products. Please try again.');
    });
});
