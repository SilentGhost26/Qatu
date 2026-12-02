import { ROUTES } from '../routes/routes.js';
import { apiRequest } from './api.service.js';
import { ApiError } from './apiError.js';

const fallbackImageUrl = new URL('../assets/producto.png', import.meta.url).href;
const priceFormatter = new Intl.NumberFormat('es-CO', {
    maximumFractionDigits: 2,
});

/**
 * Loads related products from the backend recommendations endpoint.
 */
export class RecommendationService {
    /**
     * Gets the products related to the one being viewed.
     * @param {string} productId The identifier of the product being viewed.
     * @returns {Promise<object[]>} Recommendation cards, or an empty list when the product does not exist.
     * @throws {TypeError} If the identifier is empty or the response is not a list.
     * @throws {ApiError} If the backend rejects the request for a reason other than not found.
     */
    async getRecommendations(productId) {
        if (typeof productId !== 'string' || productId.trim() === '') {
            throw new TypeError('Product ID must be a non-empty string.');
        }

        try {
            const response = await apiRequest(
                `products/${encodeURIComponent(productId)}/recommendations`,
                { authenticated: false },
            );
            const products = await response.json();

            if (!Array.isArray(products)) {
                throw new TypeError('The recommendations API returned an invalid response.');
            }

            return products.map(product => ({
                productId: product.id,
                id: product.productCode,
                title: product.productName,
                price: product.salePrice ?? product.price ?? product.costPrice ?? 0,
                imagePath: product.imageUrl || fallbackImageUrl,
                altText: product.productName,
                category: product.category,
                route: ROUTES.productDetail(product.id),
            }));
        } catch (error) {
            if (error instanceof ApiError && error.status === 404) return [];
            throw error;
        }
    }
}