import { getErrorMessage } from '../services/apiError.js';
import { ROUTES } from '../routes/routes.js';

export class ContentViewModel {
    #products = [];
    #categories = [];
    #selectedCategory = null;
    #listeners = new Set();
    #onNavigate;
    #onUnavailable;
    #onLoadError;
    #productCatalogService;
    #pageNumber = 0;
    #totalPages = 1;
    #isLoading = false;
    #currentCategory;
    #cartService;
    #onNotify;

    /**
     * Connects catalog actions with application navigation and feedback.
     * @param {function(string): void} router Opens an application route.
     * @param {function(): void} onUnavailable Reports an unavailable action.
     * @param {object} productCatalogService Loads paged products.
     * @param {function(string): void} onLoadError Reports catalog loading errors.
     * @param {object} cartService Adds items to the shopping cart.
     * @param {function(string): void} onNotify Reports a user notification.
     */
    constructor(router, onUnavailable, productCatalogService, onLoadError, cartService, onNotify) {
        this.#onNavigate = router;
        this.#onUnavailable = onUnavailable;
        this.#productCatalogService = productCatalogService;
        this.#onLoadError = onLoadError;
        this.#cartService = cartService;
        this.#onNotify = onNotify;
    }
    get products() {
        return this.#products;
    }

    get categories() {
        return this.#categories;
    }

    get selectedCategory() {
        return this.#selectedCategory;
    }

    get isLoading() {
        return this.#isLoading;
    }

    get hasMore() {
        return this.#pageNumber < this.#totalPages;
    }

    subscribe(listener) {
        this.#listeners.add(listener);
        listener();
        return () => this.#listeners.delete(listener);
    }

    /**
     * Loads the first page for a valid category.
     * @param {string} category Selected category name.
     */
    async selectCategory(category) {
        if (!this.#categories.includes(category)) return;
        if (this.#isLoading) return;

        const previousCategory = this.#currentCategory;
        const previousSelection = this.#selectedCategory;

        this.#currentCategory = category;
        this.#selectedCategory = category;

        const loaded = await this.#loadPage(1);

        if (!loaded) {
            this.#currentCategory = previousCategory;
            this.#selectedCategory = previousSelection;
            this.#notify();
        }
    }

    navigateToProduct(route) {
        this.#onNavigate(route);
    }

    /**
     * Loads the first catalog page.
     */
    async load() {
        if (this.#products.length || this.#isLoading) return;

        this.#isLoading = true;
        this.#notify();

        try {
            this.#categories = await this.#productCatalogService.getCategories();
        } catch (error) {
            console.error('Unable to load categories:', error);
            this.#onLoadError('Unable to load categories. Please try again later.');
        }

        await this.#loadPage(1);
    }

    /**
     * Appends the next catalog page when one is available.
     */
    async showMore() {
        if (this.#isLoading || !this.hasMore) return;
        await this.#loadPage(this.#pageNumber + 1);
    }

    /**
     * Reports a catalog action that is not implemented yet.
     */
    showUnavailable() {
        this.#onUnavailable();
    }

    async #loadPage(pageNumber) {
        this.#isLoading = true;
        this.#notify();

        try {
            const page = await this.#productCatalogService.getProducts({
                pageNumber,
                pageSize: 8,
                category: this.#currentCategory,
            });

            this.#products = pageNumber === 1
                ? page.items
                : [...this.#products, ...page.items];
            this.#pageNumber = page.pageNumber;
            this.#totalPages = page.totalPages;
            return true;
        } catch (error) {
            if (error?.status === 403) return false;
            console.error('Unable to load products:', error);
            this.#onLoadError('Unable to load products. Please try again later.');
            return false;
        } finally {
            this.#isLoading = false;
            this.#notify();
        }
    }

    #notify() {
        this.#listeners.forEach(listener => listener());
    }

    async addToCart(product) {
        try {
            await this.#cartService.addItem(product.productId, 1);
            this.#onNotify(`${product.title} was added to your cart.`);
        } catch (error) {
            if (error?.status === 403) return;
            if (error?.status === 401) {
                this.#onNotify('Sign in to add products to your cart.');
                this.#onNavigate(ROUTES.login);
                return;
            }
            this.#onNotify(getErrorMessage(error, 'Unable to add this product. Try again.'));
        }
    }   
}
