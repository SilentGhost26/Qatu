import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../../src/services/apiError.js';
import { formatPrice } from '../../../src/utils/currency.js';
import { createProduct } from '../utils/models-mocks.js';
import { createJsonResponse } from '../utils/services-mocks.js';

const { apiRequestMock } = vi.hoisted(() => ({ apiRequestMock: vi.fn() }));
vi.mock('../../../src/services/api.service.js', () => ({ apiRequest: apiRequestMock }));

import { ProductCatalogService } from '../../../src/services/productCatalogService.js';

describe('ProductCatalogService', () => {
    let service;

    beforeEach(() => {
        service = new ProductCatalogService();
    });

    it('getProducts - receives a valid page - maps backend products to presentation products', async () => {
        const product = createProduct();
        apiRequestMock.mockResolvedValue(createJsonResponse({
            items: [product], pageNumber: 1, pageSize: 8, totalItems: 1, totalPages: 1,
        }));

        const result = await service.getProducts({ pageNumber: 1, pageSize: 8, category: 'Electronics' });

        expect(apiRequestMock).toHaveBeenCalledWith(
            'products?pageNumber=1&pageSize=8&category=Electronics',
            { authenticated: false },
        );
        expect(result.items[0]).toMatchObject({
            productId: product.id, id: product.productCode, title: product.productName,
            price: formatPrice(product.salePrice), altText: product.productName, category: product.category,
        });
    });

    it('getProductById - receives an existing identifier - returns the backend product', async () => {
        const product = createProduct();
        apiRequestMock.mockResolvedValue(createJsonResponse(product));

        const result = await service.getProductById('product/1');

        expect(apiRequestMock).toHaveBeenCalledWith('products/product%2F1', { authenticated: false });
        expect(result).toEqual(product);
    });

    it('getCategories - receives a valid response - returns the category list', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse(['Electronics', 'Books']));

        const result = await service.getCategories();

        expect(result).toEqual(['Electronics', 'Books']);
    });

    it('getProductById - receives a not found response - returns null', async () => {
        apiRequestMock.mockRejectedValue(new ApiError('Not found', 404));

        await expect(service.getProductById('missing')).resolves.toBeNull();
    });

    it('getProducts - receives an invalid response - rejects with TypeError', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({ items: null }));

        await expect(service.getProducts()).rejects.toThrow(TypeError);
    });

    it('getProductById - receives an empty identifier - rejects before calling the backend', async () => {
        await expect(service.getProductById('  ')).rejects.toThrow('Product ID must be a non-empty string.');
        expect(apiRequestMock).not.toHaveBeenCalled();
    });

    it('getProductById - receives a server error - propagates the ApiError', async () => {
        const error = new ApiError('Unavailable', 503);
        apiRequestMock.mockRejectedValue(error);

        await expect(service.getProductById('product-1')).rejects.toBe(error);
    });

    it('getCategories - receives a non-array response - rejects with TypeError', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({ category: 'Electronics' }));

        await expect(service.getCategories()).rejects.toThrow(TypeError);
    });

    it('getProducts - runs without options - requests the default page boundary values', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({
            items: [], pageNumber: 1, pageSize: 8, totalItems: 0, totalPages: 0,
        }));

        await service.getProducts();

        expect(apiRequestMock).toHaveBeenCalledWith(
            'products?pageNumber=1&pageSize=8',
            { authenticated: false },
        );
    });
});
