import { beforeEach, describe, expect, it, vi } from 'vitest';

const { apiRequestMock } = vi.hoisted(() => ({ apiRequestMock: vi.fn() }));
vi.mock('../../../src/services/api.service.js', () => ({ apiRequest: apiRequestMock }));

import { SellerProductService } from '../../../src/services/sellerProductService.js';

describe('SellerProductService', () => {
    let service;

    beforeEach(() => {
        vi.clearAllMocks();
        service = new SellerProductService();
    });

    it('loads only products owned by the authenticated salesperson', async () => {
        const products = [{ id: 'product-1' }];
        apiRequestMock.mockResolvedValue({ json: async () => products });

        await expect(service.getMyProducts()).resolves.toEqual(products);
        expect(apiRequestMock).toHaveBeenCalledWith('products/mine');
    });

    it('creates a product using the backend multipart contract', async () => {
        apiRequestMock.mockResolvedValue({ json: async () => ({ id: 'product-1' }) });
        const mainImage = new File(['image'], 'product.png', { type: 'image/png' });

        await service.createProduct({ productName: 'Keyboard', category: 'Technology', mainImage, costPrice: 20, markupPercentage: 25, stock: 4, description: 'Mechanical keyboard' });

        const [, options] = apiRequestMock.mock.calls[0];
        expect(apiRequestMock.mock.calls[0][0]).toBe('products');
        expect(options.method).toBe('POST');
        expect(options.body).toBeInstanceOf(FormData);
        expect(options.body.get('MainImage')).toBe(mainImage);
        expect(options.body.get('ProductName')).toBe('Keyboard');
        expect(options.body.get('Stock')).toBe('4');
        expect(options.headers).toBeUndefined();
    });

    it('updates and deletes products through the protected product endpoints', async () => {
        apiRequestMock.mockResolvedValue({ json: async () => ({ id: 'product/1' }) });
        await service.updateProduct('product/1', { productName: 'Updated' });
        expect(apiRequestMock).toHaveBeenCalledWith('products/product%2F1', expect.objectContaining({ method: 'PUT' }));

        apiRequestMock.mockResolvedValue({});
        await service.deleteProduct('product/1');
        expect(apiRequestMock).toHaveBeenLastCalledWith('products/product%2F1', { method: 'DELETE' });
    });

    it('rejects an invalid products response', async () => {
        apiRequestMock.mockResolvedValue({ json: async () => ({ items: [] }) });
        await expect(service.getMyProducts()).rejects.toThrow(TypeError);
    });
});
