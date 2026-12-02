export function createProduct(overrides = {}) {
    return {
        id: 'product-1', productCode: 'SKU-001', productName: 'Headphones',
        description: 'Wireless headphones', category: 'Electronics', imageUrl: '/headphones.png',
        costPrice: 100, salePrice: 125, markupPercentage: 25, profitMarginPercentage: 20,
        inStock: 5, createdOn: '2026-01-01T12:00:00.000Z', editedOn: null,
        deleted: false, detailImages: [], ...overrides,
    };
}

export function createCartItem(overrides = {}) {
    return {
        id: 'cart-item-1', productId: 'product-1', productName: 'Headphones',
        imageUrl: '/headphones.png', quantity: 2, isAvailable: true,
        hasSufficientStock: true, unitPrice: 125, subtotal: 250, ...overrides,
    };
}

export function createCart(overrides = {}) {
    return { id: 'cart-1', items: [createCartItem()], total: 250, ...overrides };
}

export function createOrder(overrides = {}) {
    return {
        id: 'order-1',
        items: [{ productId: 'product-1', productName: 'Headphones', quantity: 2, unitPrice: 125, subtotal: 250 }],
        total: 250, createdOn: '2026-01-01T12:00:00.000Z', status: 'Created', ...overrides,
    };
}

export function createPresentationProduct(overrides = {}) {
    return {
        productId: 'product-1', id: 'SKU-001', title: 'Headphones',
        description: 'Wireless headphones', price: '125', imagePath: '/headphones.png',
        altText: 'Headphones', category: 'Electronics', route: '/products/product-1', ...overrides,
    };
}
