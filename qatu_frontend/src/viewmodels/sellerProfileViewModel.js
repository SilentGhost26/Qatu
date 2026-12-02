import { getErrorMessage } from '../services/apiError.js';

const PAGE_SIZE = 6;

export class SellerProfileViewModel {
    #service;
    #catalogService;
    #notify;
    #products = [];
    #categories = [];
    #listeners = new Set();
    #user = null;
    #page = 1;
    #loading = false;
    #error = false;
    #saving = false;

    constructor(service, notify, catalogService = service) {
        this.#service = service;
        this.#catalogService = catalogService;
        this.#notify = notify;
    }

    get user() { return this.#user; }
    get products() { return this.#products.slice((this.#page - 1) * PAGE_SIZE, this.#page * PAGE_SIZE); }
    get allProducts() { return this.#products; }
    get categories() { return this.#categories.slice(); }
    get page() { return this.#page; }
    get totalPages() { return Math.max(1, Math.ceil(this.#products.length / PAGE_SIZE)); }
    get loading() { return this.#loading; }
    get error() { return this.#error; }
    get saving() { return this.#saving; }

    subscribe(listener) {
        this.#listeners.add(listener);
        listener();
        return () => this.#listeners.delete(listener);
    }

    setUser(user) { this.#user = user; this.#emit(); }

    async load() {
        this.#loading = true;
        this.#error = false;
        this.#emit();
        try {
            const [products, categories] = await Promise.all([
                this.#service.getMyProducts(),
                this.#catalogService.getCategories?.() ?? Promise.resolve([]),
            ]);
            this.#products = products;
            this.#categories = categories;
            this.#page = Math.min(this.#page, this.totalPages);
        } catch (error) {
            this.#error = true;
            this.#notify(getErrorMessage(error, 'Could not load your products. Please try again.'));
        } finally {
            this.#loading = false;
            this.#emit();
        }
    }

    changePage(page) {
        if (!Number.isInteger(page) || page < 1 || page > this.totalPages) return;
        this.#page = page;
        this.#emit();
    }

    async saveProduct(product, productId = null) {
        this.#saving = true;
        this.#emit();
        try {
            if (productId) await this.#service.updateProduct(productId, product);
            else await this.#service.createProduct(product);
            this.#notify(productId ? 'Product updated.' : 'Product created.');
            await this.load();
            return true;
        } catch (error) {
            this.#notify(getErrorMessage(error, 'Could not save the product. Please try again.'));
            return false;
        } finally {
            this.#saving = false;
            this.#emit();
        }
    }

    async deleteProduct(productId) {
        try {
            await this.#service.deleteProduct(productId);
            this.#notify('Product deleted.');
            await this.load();
            return true;
        } catch (error) {
            this.#notify(getErrorMessage(error, 'Could not delete the product. Please try again.'));
            return false;
        }
    }

    #emit() { this.#listeners.forEach(listener => listener()); }
}
