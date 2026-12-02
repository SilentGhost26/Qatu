import { apiRequest } from './api.service.js';
import { ApiError } from './apiError.js';

const PAGE_SIZE = 100;

const jsonBody = payload => ({
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
});

/**
 * Cart operations backed by /api/v1/carts. Mutations are addressed by productId,
 * as the backend identifies cart lines by product, not by cart item id.
 */
export class CartService {
    #cartId = null;

    async getCart() {
        const cart = { id: null, items: [], total: 0 };
        let pageNumber = 1;
        let totalPages = 1;

        do {
            const response = await apiRequest(`carts?pageNumber=${pageNumber}&pageSize=${PAGE_SIZE}`);
            const page = await response.json();

            if (!page || !Array.isArray(page.items?.items)) {
                throw new TypeError('The cart API returned an invalid response.');
            }

            cart.id = page.id ?? null;
            cart.total = page.total ?? 0;
            cart.items.push(...page.items.items);
            totalPages = page.items.totalPages;
            pageNumber++;
        } while (pageNumber <= totalPages);

        this.#cartId = cart.id;
        return cart;
    }

    async addItem(productId, quantity) {
        const response = await apiRequest('carts/items', {
            method: 'POST',
            ...jsonBody({ productId, quantity }),
        });
        return this.#store(await response.json());
    }

    async updateQuantity(productId, quantity) {
        const cartId = await this.#requireCartId();
        const response = await apiRequest(
            `carts/${encodeURIComponent(cartId)}/items/${encodeURIComponent(productId)}/quantity`,
            { method: 'PATCH', ...jsonBody({ quantity }) },
        );
        return this.#store(await response.json());
    }

    async removeItem(productId) {
        const cartId = await this.#requireCartId();
        const response = await apiRequest(
            `carts/${encodeURIComponent(cartId)}/items/${encodeURIComponent(productId)}`,
            { method: 'DELETE' },
        );
        return this.#store(await response.json());
    }

    async generateOrder() {
        const cartId = await this.#requireCartId();
        const response = await apiRequest(
            `orders/${encodeURIComponent(cartId)}/generate`,
            { method: 'POST' },
        );

        this.#cartId = null;
        const order = await response.json();
        if (
            !order ||
            typeof order.id !== 'string' ||
            !Array.isArray(order.items) ||
            !order.items.every(item =>
                item &&
                typeof item.productId === 'string' &&
                Number.isSafeInteger(item.quantity) &&
                item.quantity > 0 &&
                Number.isFinite(item.unitPrice) &&
                Number.isFinite(item.subtotal)
            ) ||
            !Number.isFinite(order.total) ||
            typeof order.createdOn !== 'string' ||
            typeof order.status !== 'string'
        ) {
            throw new TypeError('The order API returned an invalid response.');
        }

        return order;
    }

    #store(cart) {
        this.#cartId = cart.id ?? null;
        return { id: this.#cartId, items: cart.items ?? [], total: cart.total ?? 0 };
    }
    
    async #requireCartId() {
        if (!this.#cartId) await this.getCart();
        if (!this.#cartId) throw new ApiError('Your cart is empty.', 404);
        return this.#cartId;
    }
}