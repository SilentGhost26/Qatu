import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ProductDetailViewModel } from '../../../src/viewmodels/productDetailViewModel.js';
import { createProduct } from '../utils/models-mocks.js';
import { createCartServiceMock, createProductCatalogServiceMock, createRecommendationServiceMock } from '../utils/services-mocks.js';

describe('ProductDetailViewModel', () => {
    let productService;
    let cartService;
    let recommendationService;
    let viewModel;

    beforeEach(() => {
        productService = createProductCatalogServiceMock();
        cartService = createCartServiceMock();
        recommendationService = createRecommendationServiceMock();
        viewModel = new ProductDetailViewModel(productService, cartService, 'product-1', recommendationService);
    });

    it('load - receives a product - maps sorted unique images quantity price and recommendations', async () => {
        productService.getProductById.mockResolvedValue(createProduct({
            detailImages: [
                { position: 2, imageUrl: '/second.png' },
                { position: 1, imageUrl: '/headphones.png' },
            ],
        }));

        await viewModel.load();

        expect(viewModel.isFound).toBe(true);
        expect(viewModel.currentImage).toContain('/headphones.png');
        expect(viewModel.quantity).toBe(1);
        expect(viewModel.unitPrice).toBe(125);
        expect(viewModel.total).toBe(125);
        expect(viewModel.recommendations).toHaveLength(1);
    });

    it('load - receives a product - requests recommendations for the route product identifier', async () => {
        await viewModel.load();

        expect(recommendationService.getRecommendations).toHaveBeenCalledWith('product-1');
    });

    it('showNextImage - runs after product load - cycles through product images', async () => {
        productService.getProductById.mockResolvedValue(createProduct({
            detailImages: [{ position: 1, imageUrl: '/second.png' }],
        }));
        await viewModel.load();

        viewModel.showNextImage();

        expect(viewModel.currentImage).toContain('/second.png');
    });

    it('showPreviousImage - runs at the first image - wraps to the last image', async () => {
        productService.getProductById.mockResolvedValue(createProduct({
            detailImages: [{ position: 1, imageUrl: '/second.png' }],
        }));
        await viewModel.load();

        viewModel.showPreviousImage();

        expect(viewModel.currentImage).toContain('/second.png');
    });

    it('setQuantity - receives an in-stock integer - updates quantity and total', async () => {
        await viewModel.load();

        viewModel.setQuantity(3);

        expect(viewModel.quantity).toBe(3);
        expect(viewModel.total).toBe(375);
    });

    it('addToCart - runs with a selected quantity - delegates product identifier and quantity', async () => {
        await viewModel.load();
        viewModel.setQuantity(2);

        await viewModel.addToCart();

        expect(cartService.addItem).toHaveBeenCalledWith('product-1', 2);
    });

    it('load - receives a missing product - keeps not-found state and skips recommendations', async () => {
        productService.getProductById.mockResolvedValue(null);

        await viewModel.load();

        expect(viewModel.isFound).toBe(false);
        expect(viewModel.quantity).toBe(0);
        expect(recommendationService.getRecommendations).not.toHaveBeenCalled();
    });

    it('load - recommendation retrieval fails - keeps the product and uses empty recommendations', async () => {
        recommendationService.getRecommendations.mockRejectedValue(new Error('Unavailable'));

        await viewModel.load();

        expect(viewModel.isFound).toBe(true);
        expect(viewModel.recommendations).toEqual([]);
    });

    it('setQuantity - receives a value above stock - rejects without changing quantity', async () => {
        await viewModel.load();

        expect(() => viewModel.setQuantity(6)).toThrow(RangeError);
        expect(viewModel.quantity).toBe(1);
    });

    it('load - receives a product with zero stock - sets quantity to the zero boundary state', async () => {
        productService.getProductById.mockResolvedValue(createProduct({ inStock: 0 }));

        await viewModel.load();

        expect(viewModel.isOutOfStock).toBe(true);
        expect(viewModel.quantity).toBe(0);
    });

    it('setQuantity - receives the exact stock value - accepts the maximum boundary value', async () => {
        await viewModel.load();

        viewModel.setQuantity(5);

        expect(viewModel.quantity).toBe(5);
    });
});
