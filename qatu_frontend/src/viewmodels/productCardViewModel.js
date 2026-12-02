/**
 * Exposes product details and delegates navigation or unavailable actions.
 */
export class ProductCardViewModel {
    #product;
    #onNavigate;
    #onUnavailable;
    #onAddToCart;

    /**
     * Connects a product with application navigation and unavailable-action feedback.
     * @param {function(string): void} router Opens a product route.
     * @param {object} product Product presentation data.
     * @param {function(): void} onUnavailable Reports an unavailable action.
     * @param {function(object): Promise<void>} onAddToCart Adds a product to the shopping cart.
     */
    constructor(router, product, onUnavailable, onAddToCart) {
        this.#onNavigate = router;
        this.#product = product;
        this.#onUnavailable = onUnavailable;
        this.#onAddToCart = onAddToCart;
    }

    get imagePath() {
        return this.#product.imagePath;
    }

    get altText() {
        return this.#product.altText;
    }

    get route() {
        return this.#product.route;
    }

    get title() {
        return this.#product.title;
    }

    get description() {
        return this.#product.description;
    }

    get price() {
        return this.#product.price;
    }

    /**
     * Opens the product route through the application router.
     */
    navigateTo() {
        this.#onNavigate(this.#product.route);
    }

    /**
     * Reports that favorites are not implemented yet.
     */
    onFavorite() {
        this.#onUnavailable();
    }

    /**
     * Reports that adding products is not implemented yet.
     */
    onAddProduct() {
        this.#onUnavailable();
    }

    async onAddProduct() {
        if (!this.#onAddToCart) {
            this.#onUnavailable();
            return;
        }
        await this.#onAddToCart(this.#product);
    }
}
