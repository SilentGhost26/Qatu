import '../styles/orderConfirmation.css';
import { ROUTES } from '../routes/routes.js';

const priceFormatter = new Intl.NumberFormat('en-US', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
});

/**
 * Displays the generated order details and provides a path to start another cart.
 */
export class OrderConfirmationView {
    #root;
    #viewModel;

    /**
     * @param {HTMLElement} root Page mount element.
     * @param {import('../viewmodels/orderConfirmationViewModel.js').OrderConfirmationViewModel} viewModel Confirmation state.
     */
    constructor(root, viewModel) {
        if (!(root instanceof HTMLElement)) {
            throw new TypeError('OrderConfirmationView requires a valid HTML mount element.');
        }

        this.#root = root;
        this.#viewModel = viewModel;
    }

    async mount() {
        const order = this.#viewModel.order;
        if (!order) {
            this.#renderUnavailable();
            return;
        }

        this.#root.innerHTML = `
            <main class="qatu-order-confirmation" aria-labelledby="order-confirmation-title">
                <section class="qatu-order-confirmation__panel">
                    <svg class="qatu-order-confirmation__icon" viewBox="0 0 48 48" fill="none"
                         stroke="currentColor" stroke-width="2.5" aria-hidden="true">
                        <circle cx="24" cy="24" r="20"/>
                        <path d="m14 24 7 7 14-15"/>
                    </svg>
                    <p class="qatu-order-confirmation__eyebrow">Order placed</p>
                    <h1 id="order-confirmation-title">Order confirmed</h1>
                    <p class="qatu-order-confirmation__message">
                        Your cart has been converted into an order. You can start a new cart whenever you're ready.
                    </p>

                    <dl class="qatu-order-confirmation__details">
                        <div>
                            <dt>Order reference</dt>
                            <dd data-order-id></dd>
                        </div>
                        <div>
                            <dt>Status</dt>
                            <dd data-order-status></dd>
                        </div>
                        <div>
                            <dt>Placed on</dt>
                            <dd data-order-date></dd>
                        </div>
                        <div>
                            <dt>Products</dt>
                            <dd data-order-count></dd>
                        </div>
                        <div class="qatu-order-confirmation__total">
                            <dt>Total</dt>
                            <dd data-order-total></dd>
                        </div>
                    </dl>

                    <section class="qatu-order-confirmation__items" aria-labelledby="order-items-title">
                        <h2 id="order-items-title">Order items</h2>
                        <ul data-order-items></ul>
                    </section>

                    <div class="qatu-order-confirmation__actions">
                        <a class="qatu-cart__button" href="${ROUTES.cart}" data-route="${ROUTES.cart}">Open a new cart</a>
                        <a class="qatu-cart__button qatu-cart__button--secondary"
                           href="${ROUTES.home}" data-route="${ROUTES.home}">Continue shopping</a>
                    </div>
                </section>
            </main>
        `;

        this.#root.querySelector('[data-order-id]').textContent = order.id;
        this.#root.querySelector('[data-order-status]').textContent = String(order.status ?? 'Created');
        this.#root.querySelector('[data-order-date]').textContent = this.#formatDate(order.createdOn);
        this.#root.querySelector('[data-order-count]').textContent =
            `${order.items.length} ${order.items.length === 1 ? 'product' : 'products'}`;
        this.#root.querySelector('[data-order-total]').textContent = this.#formatPrice(order.total);

        const items = document.createDocumentFragment();
        for (const item of order.items) {
            const row = document.createElement('li');
            const product = document.createElement('span');
            product.textContent = item.productName || `Product ${item.productId}`;
            const quantity = document.createElement('span');
            quantity.textContent = `Qty ${item.quantity}`;
            const subtotal = document.createElement('strong');
            subtotal.textContent = this.#formatPrice(item.subtotal);
            row.append(product, quantity, subtotal);
            items.append(row);
        }
        this.#root.querySelector('[data-order-items]').replaceChildren(items);
    }

    destroy() {
        this.#root.replaceChildren();
    }

    #renderUnavailable() {
        this.#root.innerHTML = `
            <main class="qatu-order-confirmation" aria-labelledby="order-confirmation-title">
                <section class="qatu-order-confirmation__panel">
                    <h1 id="order-confirmation-title">Order confirmation unavailable</h1>
                    <p class="qatu-order-confirmation__message">
                        We couldn't find saved details for this order. Return to your cart or continue shopping.
                    </p>
                    <div class="qatu-order-confirmation__actions">
                        <a class="qatu-cart__button" href="${ROUTES.cart}" data-route="${ROUTES.cart}">Open your cart</a>
                        <a class="qatu-cart__button qatu-cart__button--secondary"
                           href="${ROUTES.home}" data-route="${ROUTES.home}">Continue shopping</a>
                    </div>
                </section>
            </main>
        `;
    }

    #formatPrice(value) {
        return `$${priceFormatter.format(value)}`;
    }

    #formatDate(value) {
        const date = new Date(value);
        if (Number.isNaN(date.getTime())) return '—';
        return new Intl.DateTimeFormat('en-US', {
            dateStyle: 'medium',
            timeStyle: 'short',
        }).format(date);
    }
}
