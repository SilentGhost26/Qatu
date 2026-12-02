import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../../src/services/apiError.js';
import { ROUTES } from '../../../src/routes/routes.js';
import { createProduct } from '../utils/models-mocks.js';
import { createJsonResponse } from '../utils/services-mocks.js';

const { apiRequestMock } = vi.hoisted(() => ({ apiRequestMock: vi.fn() }));
vi.mock('../../../src/services/api.service.js', () => ({ apiRequest: apiRequestMock }));

import { RecommendationService } from '../../../src/services/recommendationService.js';

describe('RecommendationService', () => {
    let service;

    beforeEach(() => {
        apiRequestMock.mockReset();
        service = new RecommendationService();
    });

    it('getRecommendations - receives a valid list - maps backend products to recommendation cards', async () => {
        const product = createProduct({
            id: 'product-2', productCode: 'QAT-2', productName: 'Speaker',
            salePrice: 80, imageUrl: '/speaker.png', category: 'Technology',
        });
        apiRequestMock.mockResolvedValue(createJsonResponse([product]));

        const result = await service.getRecommendations('product-1');

        expect(apiRequestMock).toHaveBeenCalledWith(
            'products/product-1/recommendations',
            { authenticated: false },
        );
        expect(result).toEqual([{
            productId: 'product-2',
            id: 'QAT-2',
            title: 'Speaker',
            price: 80,
            imagePath: '/speaker.png',
            altText: 'Speaker',
            category: 'Technology',
            route: ROUTES.productDetail('product-2'),
        }]);
    });

    it('getRecommendations - receives an identifier with special characters - encodes it in the url', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse([]));

        await service.getRecommendations('product/1');

        expect(apiRequestMock).toHaveBeenCalledWith(
            'products/product%2F1/recommendations',
            { authenticated: false },
        );
    });

    it('getRecommendations - receives a product without image - uses the fallback image', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse([createProduct({ imageUrl: null })]));

        const result = await service.getRecommendations('product-1');

        expect(result[0].imagePath).toContain('producto');
    });

    it('getRecommendations - receives a product without sale price - falls back to price and cost price', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse([
            createProduct({ salePrice: undefined, price: 90 }),
            createProduct({ salePrice: undefined, price: undefined, costPrice: 60 }),
        ]));

        const result = await service.getRecommendations('product-1');

        expect(result.map(item => item.price)).toEqual([90, 60]);
    });

    it('getRecommendations - receives an empty list - returns an empty list', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse([]));

        await expect(service.getRecommendations('product-1')).resolves.toEqual([]);
    });

    it('getRecommendations - receives a not found response - returns an empty list', async () => {
        apiRequestMock.mockRejectedValue(new ApiError('Not found', 404));

        await expect(service.getRecommendations('missing')).resolves.toEqual([]);
    });

    it('getRecommendations - receives a server error - propagates the ApiError', async () => {
        const error = new ApiError('Unavailable', 503);
        apiRequestMock.mockRejectedValue(error);

        await expect(service.getRecommendations('product-1')).rejects.toBe(error);
    });

    it('getRecommendations - receives a non-array response - rejects with TypeError', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({ items: [] }));

        await expect(service.getRecommendations('product-1')).rejects.toThrow(TypeError);
    });

    it('getRecommendations - receives an empty identifier - rejects before calling the backend', async () => {
        await expect(service.getRecommendations('  ')).rejects.toThrow('Product ID must be a non-empty string.');
        expect(apiRequestMock).not.toHaveBeenCalled();
    });
});