import { vi } from 'vitest';
import { createCartItem, createOrder, createPresentationProduct, createProduct } from './models-mocks.js';

export function createStateViewModelMock(initialState = {}) {
    let state = initialState;
    let listener;

    return {
        getState: vi.fn(() => state),
        subscribe: vi.fn(callback => { listener = callback; return vi.fn(); }),
        setState(nextState) { state = nextState; listener?.(); },
        setUser: vi.fn(), setError: vi.fn(), setFormValues: vi.fn(),
        submit: vi.fn(), signOut: vi.fn(),
    };
}

export function createProductCardViewModelMock(overrides = {}) {
    return {
        ...createPresentationProduct(), navigateTo: vi.fn(), onFavorite: vi.fn(),
        onAddProduct: vi.fn().mockResolvedValue(undefined), ...overrides,
    };
}

export function createProductDetailViewModelMock(overrides = {}) {
    const product = createProduct();
    return {
        isFound: true, product, description: product.description, recommendations: [],
        currentImage: product.imageUrl, hasManyImages: false, quantity: 1,
        inStock: product.inStock, isOutOfStock: false, unitPrice: 125, total: 125,
        load: vi.fn().mockResolvedValue(undefined), setQuantity: vi.fn(),
        showNextImage: vi.fn(), showPreviousImage: vi.fn(),
        addToCart: vi.fn().mockResolvedValue(undefined), ...overrides,
    };
}

export function createOrderConfirmationViewModelMock(order = createOrder()) {
    return { hasOrder: Boolean(order), order };
}

export function createCartViewModelMock(overrides = {}) {
    const viewModel = {
        items: [createCartItem()], total: 250, itemCount: 1, isEmpty: false,
        load: vi.fn().mockResolvedValue(undefined),
        updateQuantity: vi.fn().mockResolvedValue(undefined),
        removeItem: vi.fn().mockResolvedValue(undefined),
        generateOrder: vi.fn().mockResolvedValue(createOrder()),
        ...overrides,
    };
    return viewModel;
}
