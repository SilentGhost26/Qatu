import { vi } from 'vitest';
import { createCart, createOrder, createPresentationProduct, createProduct } from './models-mocks.js';

export function createCartServiceMock(overrides = {}) {
    return {
        getCart: vi.fn().mockResolvedValue(createCart()),
        addItem: vi.fn().mockResolvedValue(createCart()),
        updateQuantity: vi.fn().mockResolvedValue(createCart()),
        removeItem: vi.fn().mockResolvedValue(createCart({ items: [], total: 0 })),
        generateOrder: vi.fn().mockResolvedValue(createOrder()),
        ...overrides,
    };
}

export function createProductCatalogServiceMock(overrides = {}) {
    return {
        getProducts: vi.fn().mockResolvedValue({
            items: [createPresentationProduct()], pageNumber: 1, pageSize: 8,
            totalItems: 1, totalPages: 1,
        }),
        getProductById: vi.fn().mockResolvedValue(createProduct()),
        getCategories: vi.fn().mockResolvedValue(['Electronics']),
        ...overrides,
    };
}

export function createRecommendationServiceMock(overrides = {}) {
    return {
        getRecommendations: vi.fn().mockResolvedValue([
            createPresentationProduct({ productId: 'product-2', route: '/products/product-2' }),
        ]),
        ...overrides,
    };
}

export function createJsonResponse(body, overrides = {}) {
    return { ok: true, status: 200, json: vi.fn().mockResolvedValue(body), ...overrides };
}
