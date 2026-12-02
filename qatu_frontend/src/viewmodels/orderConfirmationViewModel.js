/**
 * Holds the generated order details for the confirmation view.
 */
export class OrderConfirmationViewModel {
    #order;

    /**
     * @param {object | null | undefined} order Generated order response from the API.
     */
    constructor(order) {
        this.#order = order &&
            typeof order.id === 'string' &&
            Array.isArray(order.items) &&
            Number.isFinite(order.total)
            ? {
                ...order,
                items: order.items.map(item => ({
                    ...item,
                    productName: typeof item.productName === 'string' ? item.productName : null,
                })),
            }
            : null;
    }

    get hasOrder() {
        return this.#order !== null;
    }

    get order() {
        return this.#order
            ? { ...this.#order, items: this.#order.items.map(item => ({ ...item })) }
            : null;
    }
}
