import { ROUTES } from '../routes/routes.js';
import { apiRequest } from './api.service.js';
import { ApiError } from './apiError.js';
import { formatPrice } from '../utils/currency.js';

const fallbackImageUrl = new URL('../assets/producto.png', import.meta.url).href;

/**
 * Loads customer-facing products from the backend catalog endpoint.
 */
export class ProductCatalogService {
    /**
     * Returns one page adapted to the presentation model used by product cards.
     * @param options : Pagination and filter values.
     * @returns a list of products
     */
    async getProducts({ pageNumber = 1, pageSize = 8, category = null } = {}) {
        const query = new URLSearchParams({
            pageNumber: String(pageNumber),
            pageSize: String(pageSize),
        });

        if (category) query.set('category', category);

        const response = await apiRequest(`products?${query}`, {
            authenticated: false,
        });
        const page = await response.json();

        if (!page || !Array.isArray(page.items)) {
            throw new TypeError('The products API returned an invalid paged response.');
        }

        return {
            items: page.items.map(product => ({
                productId: product.id,
                id: product.productCode,
                title: product.productName,
                description: product.description,
                price: formatPrice(product.salePrice ?? product.price ?? product.costPrice ?? 0),
                imagePath: product.imageUrl || fallbackImageUrl,
                altText: product.productName,
                category: product.category,
                route: ROUTES.productDetail(product.id),
            })),
            pageNumber: page.pageNumber,
            pageSize: page.pageSize,
            totalItems: page.totalItems,
            totalPages: page.totalPages,
        };
    }

    /**
     * Loads a product by its backend identifier.
     * @param {string} productId The identifier of the selected product.
     * @returns {Promise<object|null>} The product, or null when it does not exist.
     * @throws {TypeError} If the identifier is empty or the response is not a product object.
     * @throws {ApiError} If the backend rejects the request for a reason other than not found.
     */
    async getProductById(productId) {
        if (typeof productId !== 'string' || productId.trim() === '') {
            throw new TypeError('Product ID must be a non-empty string.');
        }

        try {
            const response = await apiRequest(`products/${encodeURIComponent(productId)}`, {
                authenticated: false,
            });
            const product = await response.json();

            if (!product || typeof product !== 'object' || Array.isArray(product)) {
                throw new TypeError('The products API returned an invalid product response.');
            }

            return product;
        } catch (error) {
            if (error instanceof ApiError && error.status === 404) return null;
            throw error;
        }
    }

    /**
     * Get a list of the available categories in the backend
     * @returns a list of categories
     */
    async getCategories() {
        const response = await apiRequest(`products/categories`, {
            authenticated: false,
        });
        const categories = await response.json();

        if (!Array.isArray(categories)) {
            throw new TypeError('The products API returned an invalid categories response.');
        }

        return categories;
    }
}
