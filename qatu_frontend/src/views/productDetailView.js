import '../styles/components/productDetail.css';
import '../styles/components/recommendations.css';
import { ROUTES } from '../routes/routes.js';

const priceFormatter = new Intl.NumberFormat('en-US', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
});

/**
 * Renders the product detail page and forwards user actions to its view model
 */
export class ProductDetailView{
    #root;
    #viewModel;
    #notify;
    #onNavigate;
    #events;

    /**
     * Connects product presentation with notifications and application navigation.
     * @param {HTMLElement} root Page container.
     * @param {import('../viewmodels/productDetailViewModel.js').ProductDetailViewModel} viewModel Presentation state.
     * @param {function(string): void} notify Displays notifications.
     * @param {function(string): void} onNavigate Opens an application route.
     * @throws {TypeError} if mount element is invalid
     */
    constructor (root, viewModel, notify, onNavigate){
        if (root instanceof HTMLElement){
            this.#root = root;
            this.#viewModel = viewModel;
            this.#notify = notify;
            this.#onNavigate = onNavigate;

        }else{
            throw new TypeError ('ProductDetailView requires a valid HTML mount element')
        }
    }

    async mount(){
        this.#events?.abort();
        this.#events = new AbortController();
        const { signal } = this.#events;
        
        this.#root.innerHTML = 
        `
            <main class="qatu-product" aria-busy="true">
                <a class="qatu-product-back" href="${ROUTES.home}" data-route="${ROUTES.home}" aria-label="Back to products">
                    <span aria-hidden="true"> &larr; </span>
                </a>

                <p class="qatu-product-status" role="status" data-product-loading> Loading product... </p>

                <article class="qatu-product-layout" data-product-content hidden>
                    <div class="qatu-product-media">
                        <button class="qatu-product-arrow" type="button" aria-label="Previous image" data-image-prev>&#9664;</button>
                        <div class="qatu-product-frame">
                            <img class="qatu-product-image" alt="" data-product-image/>
                        </div>
                        <button class="qatu-product-arrow" type="button" aria-label="Next image" data-image-next>&#9654;</button>
                    </div>

                    <div class="qatu-product-buy">
                        <h1 class="qatu-product-name" data-product-name></h1>
                        <p class="qatu-product-price" data-product-price></p>
                        <p class="qatu-product-stock" data-product-stock></p>

                        <div class="qatu-product-quantity">
                            <label class="qatu-product-sr-only" for="product-quantity">Quantity</label>
                            <div class="qatu-product-stepper">
                                <button type="button" aria-label="Decrease quantity" data-quantity-decrease>&minus;</button>
                                <input id="product-quantity" type="number" min="1" step="1" value="1" data-product-quantity/>
                                <button type="button" aria-label="Increase quantity" data-quantity-increase>+</button>
                            </div>
                        </div>

                        <p class="qatu-product-total" aria-live="polite">Total: <strong data-product-total></strong></p>
                        <button class="qatu-product-add" type="button" data-product-add>Add to cart</button>
                    </div>

                    <aside class="qatu-product-seller" aria-label="Seller">
                        <div class="qatu-product-seller-info">
                            <p class="qatu-product-seller-name" data-seller-name>Seller name unavailable</p>
                            <p data-seller-sales>Sales: unavailable</p>
                            <p data-seller-products>Products: unavailable</p>
                        </div>
                        <div class="qatu-product-avatar" data-seller-avatar aria-hidden="true"></div>
                    </aside>

                    <section class="qatu-product-description" aria-labelledby="product-description-title">
                        <h2 id="product-description-title">Description</h2>
                        <p data-product-description></p>
                        
                    </section>
                </article>

                <section class="product-recommendations" aria-labelledby="product-recommendations-title" data-product-recommendations hidden>
                    <h2 id="product-recommendations-title">Similar products</h2>
                    <div class="product-recommendations__grid" data-recommendations-grid></div>
                </section>

                <section class="qatu-product-error" role="alert" data-product-error hidden>
                    <svg class="qatu-product-error-icon" viewBox="0 0 64 40" fill="none" stroke="currentColor" stroke-width="4" stroke-linecap="round" aria-hidden="true">
                        <path d="M4 3v34M60 3v34"/>
                        <path d="M14 26l5-12M26 26l5-12M38 26l5-12M50 26l5-12"/>
                    </svg>
                    <h1 data-product-error-title>Unable to load product</h1>
                    <p data-product-error-message>Please try again later.</p>
                </section>
            </main>
        `;

        const input = this.#root.querySelector('[data-product-quantity]');

        input.addEventListener('change', () => this.#changeQuantity(input.valueAsNumber), { signal });
        
        this.#root.querySelector('[data-quantity-decrease]').addEventListener(
            'click', () => this.#changeQuantity(this.#viewModel.quantity - 1), { signal });

        this.#root.querySelector('[data-quantity-increase]').addEventListener(
            'click', () => this.#changeQuantity(this.#viewModel.quantity + 1), { signal });

        this.#root.querySelector('[data-product-add]').addEventListener(
            'click', () => this.#addToCart(), { signal });

        this.#root.querySelector('[data-image-prev]').addEventListener('click', () => {
            this.#viewModel.showPreviousImage();
            this.#renderImage();
        }, { signal });

        this.#root.querySelector('[data-image-next]').addEventListener('click', () => {
            this.#viewModel.showNextImage();
            this.#renderImage();
        }, { signal });    


        try {
            await this.#viewModel.load();
            if (signal.aborted) return;
            this.#render();
        } catch (error) {
            console.error('Product detail error:', error);
            if (signal.aborted) return;
            this.#showError();
        } finally {
            if (!signal.aborted) {
                this.#root.querySelector('.qatu-product').setAttribute('aria-busy', 'false');
            }
        }
    }

    destroy() {
        this.#events?.abort();
        this.#root.replaceChildren();
    }

    #render() {
        if (!this.#viewModel.isFound) {
            this.#showError('Product not found', 'This product does not exist or is no longer available.');
            return;
        }

        this.#root.querySelector('[data-product-loading]').hidden = true;

        const { product } = this.#viewModel;
        this.#root.querySelector('[data-product-name]').textContent = product.productName;
        this.#root.querySelector('[data-product-price]').textContent = this.#formatPrice(this.#viewModel.unitPrice);
        this.#root.querySelector('[data-product-description]').textContent = this.#viewModel.description;
        this.#root.querySelector('[data-product-stock]').textContent = this.#viewModel.isOutOfStock
            ? 'Available stock: Out of stock'
            : `Available stock: ${this.#viewModel.inStock}`;
        
        const input = this.#root.querySelector('[data-product-quantity]');
        input.max = this.#viewModel.inStock;
        if (this.#viewModel.isOutOfStock) {
            this.#root.querySelectorAll('.qatu-product-buy button, .qatu-product-buy input')
                .forEach(control => { control.disabled = true; });
        }

        this.#renderImage();
        this.#renderQuantity();
        this.#renderRecommendations();
        this.#root.querySelector('[data-product-content]').hidden = false;
    }

    #renderRecommendations() {
        const items = this.#viewModel.recommendations ?? [];
        if (items.length === 0) return;

        const grid = this.#root.querySelector('[data-recommendations-grid]');
        grid.replaceChildren(...items.map(item => {
            const card = document.createElement('a');
            card.className = 'recommendation-card';
            card.href = item.route;
            card.dataset.route = item.route;
            card.innerHTML = `
                <span class="recommendation-card__media"><img loading="lazy"></span>
                <span class="recommendation-card__name"></span>
                <span class="recommendation-card__price"></span>
            `;
            const image = card.querySelector('img');
            image.src = item.imagePath;
            image.alt = item.altText ?? '';
            card.querySelector('.recommendation-card__name').textContent = item.title;
            card.querySelector('.recommendation-card__price').textContent = this.#formatPrice(item.price);
            return card;
        }));

        this.#root.querySelector('[data-product-recommendations]').hidden = false;
    }

    #showError(title = 'Unable to load product', message = 'Please try again later.') {
        this.#root.querySelector('[data-product-error-title]').textContent = title;
        this.#root.querySelector('[data-product-error-message]').textContent = message;
        this.#root.querySelector('[data-product-loading]').hidden = true;
        this.#root.querySelector('[data-product-content]').hidden = true;
        this.#root.querySelector('[data-product-recommendations]').hidden = true;
        this.#root.querySelector('[data-product-error]').hidden = false;
    }

    #renderImage() {
        const image = this.#root.querySelector('[data-product-image]');
        const source = this.#viewModel.currentImage;

        if (source) {
            image.src = source;
            image.alt = this.#viewModel.product.productName;
            image.hidden = false;
        } else {
            image.hidden = true;
        }

        const disabled = !this.#viewModel.hasManyImages;
        this.#root.querySelector('[data-image-prev]').disabled = disabled;
        this.#root.querySelector('[data-image-next]').disabled = disabled;
    }

    #renderQuantity() {
        this.#root.querySelector('[data-product-quantity]').value = this.#viewModel.quantity;
        this.#root.querySelector('[data-product-total]').textContent = this.#formatPrice(this.#viewModel.total);
    }

    #changeQuantity(quantity) {
        try {
            this.#viewModel.setQuantity(quantity);
        } catch {
            this.#notify(`Enter a whole quantity between 1 and ${this.#viewModel.inStock}.`);
        }
        this.#renderQuantity();
    }

    async #addToCart() {
        const { signal } = this.#events;
        const button = this.#root.querySelector('[data-product-add]');
        button.disabled = true;
        try {
            await this.#viewModel.addToCart();
            if (signal.aborted) return;
            this.#notify(`${this.#viewModel.product.productName} added to your cart.`);
        } catch (error) {
            if (signal.aborted) return;
            if (error?.status === 401) {
                this.#notify('Sign in to add products to your cart.');
                this.#onNavigate(ROUTES.login);
                return;
            }
            this.#notify(error instanceof RangeError
                ? 'Not enough stock available for that quantity.'
                : 'Unable to add this product. Try again.');
        } finally {
            if (!signal.aborted) button.disabled = this.#viewModel.isOutOfStock;
        }
    }

    #formatPrice(value) {
        return `$${priceFormatter.format(value)}`;
    }
}