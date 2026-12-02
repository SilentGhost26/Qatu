/**
 * @typedef {Object} CartService
 * @property {() => Promise<import('../models/cartItem.js').CartItem[]>} getItems
 * @property {(itemId: string, quantity: number) => Promise<import('../models/cartItem.js').CartItem[]>} updateQuantity
 * @property {(itemId: string) => Promise<import('../models/cartItem.js').CartItem[]>} removeItem
 * @property {() => Promise<object>} generateOrder
 */

/**
 * @typedef {import('../models/cartItem.js').CartItem & {unitPrice: number, subtotal: number}} CartDisplayItem
 */

/**
 * Prepares cart data for the view and delegates changes to the supplied service.
 * Selling prices use the product's cost and markup percentage, rounded to cents
 * before multiplying by quantity. Totals are summed in cents.
 */
export class CartViewModel {
    #service;
    #items = [];
    #total = 0;

    /**
     * Creates a view model with a mock or backend cart service.
     * @param {CartService} service Source of cart data and operations.
     */
    constructor(service) {
        this.#service = service;
    }

    /**
     * Returns cart items 
     * @returns {CartDisplayItem[]} Items ready for presentation.
     */
    get items() {
        return this.#items.map(item => ({ ...item }));
    }

    /**
     * Returns the purchase total without adding fees or taxes.
     * @returns {number} Sum of item subtotals.
     */
    get total() {
        return this.#total;
    }

    /**
     * Returns the number of distinct items, independently of their quantities.
     * @returns {number} Number of cart entries.
     */
    get itemCount() {
        return this.#items.length;
    }

    /**
     * Indicates whether the view should display the empty cart message.
     * @returns {boolean} Whether the cart has no items.
     */
    get isEmpty() {
        return this.#items.length === 0;
    }

    /**
     * Loads the cart from the service.
     * @returns {Promise<void>} Resolves when the cart state is loaded.
     * @throws {Error} If the service cannot load the cart.
     */
    async load() {
        this.#apply(await this.#service.getCart());
    }

    /**
     * @param {string} productId
     * @param {number} quantity Whole number >= 1.
     * @throws {RangeError} If the quantity is invalid (no request is sent).
     */
    async updateQuantity(productId, quantity) {
        if (!Number.isSafeInteger(quantity) || quantity < 1) {
            throw new RangeError('Enter a whole quantity greater than zero.');
        }
        this.#apply(await this.#service.updateQuantity(productId, quantity));
    }

    /**
     * Removes an item and refreshes the cart state from the service result.
     * @param {string} itemId Identifier of the cart item.
     * @returns {Promise<void>} Resolves when the item is removed.
     * @throws {Error} If the service cannot remove the item.
     */
    async removeItem(productId) {
        this.#apply(await this.#service.removeItem(productId));
    }

    /**
     * Converts the loaded cart into an order and clears the displayed cart.
     * @returns {Promise<object>} The generated order response.
     */
    async generateOrder() {
        if (this.isEmpty) {
            throw new RangeError('Add products to your cart before placing an order.');
        }

        const unavailableItem = this.#items.find(item => !item.isAvailable || !item.hasSufficientStock);
        if (unavailableItem) {
            throw new RangeError(
                !unavailableItem.isAvailable
                    ? `${unavailableItem.productName} is no longer available. Remove it before placing your order.`
                    : `There is not enough stock for ${unavailableItem.productName}. Update its quantity before placing your order.`,
            );
        }

        const productNames = new Map(this.#items.map(item => [item.productId, item.productName]));
        const order = await this.#service.generateOrder();
        this.#items = [];
        this.#total = 0;
        return {
            ...order,
            items: order.items.map(item => ({
                ...item,
                productName: productNames.get(item.productId) ?? null,
            })),
        };
    }

    #apply(cart) {
        if (!cart || !Array.isArray(cart.items)) {
            throw new TypeError('Invalid cart data received from the service.');
        }
        this.#items = cart.items;
        this.#total = cart.total ?? 0;
    }
}
