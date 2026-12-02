import '../styles/cart.css';
import { getErrorMessage } from '../services/apiError.js';
import { ROUTES } from '../routes/routes.js';

const priceFormatter = new Intl.NumberFormat('en-US', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
});

/**
 * Renders the cart template and forwards user actions to its view model.
 * Prices and cart state are supplied by the view model rather than calculated here.
 */
export class CartView {
    #root;
    #viewModel;
    #notify;
    #onOrderGenerated;
    #events;

    /**
     * Connects the page elements with the supplied view model.
     * @param {HTMLElement} root Cart page container.
     * @param {import('../viewmodels/cartViewModel.js').CartViewModel} viewModel Cart presentation state.
     * @param {function(string): void} notify Displays an error notification.
     * @param {(order: object) => void} onOrderGenerated Opens the order confirmation.
     * @throws {TypeError} If the mount element is invalid.
     */
    constructor(root, viewModel, notify, onOrderGenerated) {
        if (!(root instanceof HTMLElement)) {
            throw new TypeError('CartView requires a valid HTML mount element.');
        }

        this.#root = root;
        this.#viewModel = viewModel;
        this.#notify = notify;
        this.#onOrderGenerated = onOrderGenerated;
    }

    /**
     * Renders the cart, binds its controls, and loads the initial items.
     * Loading failures are displayed in the page notification.
     * @returns {Promise<void>} Resolves after the initial load attempt.
     */
    async mount() {
        this.#events?.abort();
        this.#events = new AbortController();
        const { signal } = this.#events;

        this.#root.innerHTML = `
        <main class="qatu-cart" aria-labelledby="cart-title" aria-busy="true">
            <header class="qatu-cart__heading">
                <h1 id="cart-title">Your cart</h1>
                <p class="qatu-cart__count" aria-live="polite" data-cart-count>0 items</p>
            </header>

            <p class="qatu-cart__status" role="status" data-cart-loading>Loading your cart...</p>

            <div class="qatu-cart__layout" data-cart-content hidden>
                <section aria-label="Cart products">
                    <ul class="qatu-cart__items" data-cart-items></ul>
                </section>

                <aside class="qatu-cart__summary" aria-labelledby="cart-summary-title">
                    <h2 id="cart-summary-title">Summary</h2>
                    <dl class="qatu-cart__totals">
                        <div class="qatu-cart__subtotal-row">
                            <dt>Subtotal</dt>
                            <dd data-cart-subtotal>$0.00</dd>
                        </div>
                        <div class="qatu-cart__total-row">
                            <dt>Total</dt>
                            <dd aria-live="polite" data-cart-total>$0.00</dd>
                        </div>
                    </dl>
                    <div class="qatu-cart__actions">
                        <button class="qatu-cart__button" type="button" data-cart-checkout>Proceed to checkout</button>
                        <a class="qatu-cart__button qatu-cart__button--secondary" href="${ROUTES.home}" data-route="${ROUTES.home}">Continue shopping</a>
                    </div>
                </aside>
            </div>

            <section class="qatu-cart__empty" aria-labelledby="cart-empty-title" data-cart-empty hidden>
                <svg class="qatu-cart__empty-icon" viewBox="0 0 48 48" fill="none" stroke="currentColor" stroke-width="2"
                     aria-hidden="true">
                    <path d="M12 16h24l3 26H9l3-26Z"/>
                    <path d="M18 18V12a6 6 0 0 1 12 0v6"/>
                </svg>
                <h2 id="cart-empty-title">Your cart is empty</h2>
                <p>Add items to start shopping.</p>
                <a class="qatu-cart__button" href="${ROUTES.home}" data-route="${ROUTES.home}">Continue shopping</a>
            </section>

            <template id="cart-item-template">
                <li class="qatu-cart__item">
                    <article class="qatu-cart__product">
                        <img class="qatu-cart__image" alt="" width="140" height="140" data-item-image/>
                        <div class="qatu-cart__details">
                            <h2 class="qatu-cart__product-name" data-item-name></h2>
                            <p class="qatu-cart__warning" data-item-warning hidden></p>
                            <p class="qatu-cart__unit-price">Unit price: <span data-item-price></span></p>
                            <div class="qatu-cart__quantity">
                                <span>Quantity</span>
                                <div class="qatu-cart__quantity-options">
                                    <button class="qatu-cart__quantity-button" data-item-minus>-</button>
                                    <input class="qatu-cart__quantity-input" type="number" min="1" step="1" value="1" required
                                        data-item-quantity/>
                                    <button class="qatu-cart__quantity-button" data-item-plus>+</button>
                                </div>
                            </div>
                            <div class="qatu-cart__item-bottom">
                                <p class="qatu-cart__item-subtotal">Subtotal: <strong data-item-subtotal></strong></p>
                                <button class="qatu-cart__remove" type="button" data-item-remove>Remove</button>
                            </div>
                        </div>
                    </article>
                </li>
            </template>
        </main>
        `;

        this.#root.addEventListener('change', event => {
            if (event.target.matches('[data-item-quantity]')) {
                this.#updateQuantity(event.target);
            }
        }, { signal });
        this.#root.addEventListener('click', event => {
            const removeButton = event.target.closest('[data-item-remove]');
            if (removeButton) {
                this.#removeItem(removeButton);
            }
            if (event.target.closest('[data-cart-checkout]')) {
                this.#generateOrder();
            }
        }, { signal });


        this.#setBusy(true);
        try {
            await this.#viewModel.load();
            if (signal.aborted) return;
            this.#renderItems();
            this.#renderSummary();
            this.#root.querySelector('[data-cart-loading]').hidden = true;
        } catch (error) {
            if (signal.aborted) return;
            const message = getErrorMessage(error, 'Unable to load your cart. Reload to try again.');
            this.#root.querySelector('[data-cart-loading]').textContent = message;
            this.#notify(message);
        } finally {
            if (!signal.aborted) this.#setBusy(false);
        }
    }

    /**
     * Removes cart listeners and markup when the router leaves this view.
     * Pending operations may finish without updating the next view.
     */
    destroy() {
        this.#events?.abort();
        this.#root.replaceChildren();
    }

    #renderItems() {
        const template = this.#root.querySelector('#cart-item-template');
        const fragment = document.createDocumentFragment();

        for (const item of this.#viewModel.items) {
            const row = template.content.firstElementChild.cloneNode(true);
            row.dataset.productId = item.productId;

            const image = row.querySelector('[data-item-image]');
            if (item.imageUrl) {
                image.src = item.imageUrl;
                image.alt = item.productName;
                image.loading = 'lazy';
            } else {
                image.hidden = true;
            }
            row.querySelector('[data-item-name]').textContent = item.productName;

            const quantity = row.querySelector('[data-item-quantity]');
            quantity.setAttribute('aria-label', `Quantity for ${item.productName}`);
            row.querySelector('[data-item-remove]').setAttribute('aria-label', `Remove ${item.productName}`);
            row.querySelector('[data-item-minus]').addEventListener('click', this.#sumValue(-1, quantity));
            row.querySelector('[data-item-plus]').addEventListener('click', this.#sumValue(1, quantity));

            this.#updateRow(row, item);
            fragment.append(row);
        }

        this.#root.querySelector('[data-cart-items]').replaceChildren(fragment);
    }

    #updateRow(row, item) {
        row.querySelector('[data-item-price]').textContent = this.#formatPrice(item.unitPrice);
        row.querySelector('[data-item-subtotal]').textContent = this.#formatPrice(item.subtotal);
        row.querySelector('[data-item-quantity]').value = item.quantity;

        const warning = row.querySelector('[data-item-warning]');
        const message = this.#availabilityMessage(item);
        warning.textContent = message ?? '';
        warning.hidden = !message;
    }

    #availabilityMessage(item) {
        if (!item.isAvailable) return 'This product is no longer available. Remove it to continue.';
        if (!item.hasSufficientStock) return 'There is not enough stock for this quantity.';
        return null;
    }

    #sumValue(delta, input) {
        return () => {
            const next = input.valueAsNumber + delta;
            if (!Number.isSafeInteger(next) || next < 1) return;
            input.value = next;
            this.#updateQuantity(input);
        };
    }

    async #updateQuantity(input) {
        const { signal } = this.#events;
        const row = input.closest('[data-product-id]');
        const productId = row.dataset.productId;
        const previous = this.#viewModel.items.find(item => item.productId === productId);

        this.#setBusy(true);
        try {
            await this.#viewModel.updateQuantity(productId, input.valueAsNumber);
            if (signal.aborted) return;
            const item = this.#viewModel.items.find(item => item.productId === productId);
            this.#updateRow(row, item);
            this.#renderSummary();
        } catch (error) {
            if (signal.aborted) return;
            if (previous) input.value = previous.quantity;
            this.#notify(error instanceof RangeError
                ? error.message
                : getErrorMessage(error, 'Unable to update your cart. Try again.'));
        } finally {
            if (!signal.aborted) this.#setBusy(false);
        }
    }

    async #removeItem(button) {
        const { signal } = this.#events;
        const row = button.closest('[data-product-id]');
        const nextProductId = row.nextElementSibling?.dataset.productId
            ?? row.previousElementSibling?.dataset.productId;

        this.#setBusy(true);
        try {
            await this.#viewModel.removeItem(row.dataset.productId);
            if (signal.aborted) return;
            this.#renderItems();
            this.#renderSummary();
        } catch (error) {
            if (signal.aborted) return;
            console.error('Remove failed:', error);
            this.#notify(getErrorMessage(error, 'Unable to remove this item. Try again.'));
        } finally {
            if (!signal.aborted) this.#setBusy(false);
        }

        const nextRow = [...this.#root.querySelectorAll('[data-product-id]')]
            .find(item => item.dataset.productId === nextProductId);
        const focusTarget = nextRow?.querySelector('[data-item-remove]')
            ?? this.#root.querySelector('[data-cart-empty] a');
        if (this.#viewModel.isEmpty || nextRow) {
            focusTarget.focus();
        }
    }

    async #generateOrder() {
        const { signal } = this.#events;
        this.#setBusy(true);
        let order;

        try {
            order = await this.#viewModel.generateOrder();
        } catch (error) {
            if (signal.aborted) return;
            const serverMessage = error instanceof RangeError ? '' : getErrorMessage(error, '');
            const stockConflict = error?.status === 409 || error?.status === 422 ||
                /stock|inventory|out of stock|insufficient/i.test(serverMessage);
            if (stockConflict) {
                try {
                    await this.#viewModel.load();
                    if (signal.aborted) return;
                    this.#renderItems();
                    this.#renderSummary();
                } catch {
                    // Keep the current cart visible if refreshing after the conflict fails.
                }
                this.#notify('Some products no longer have enough stock. Review the updated cart and adjust quantities before trying again.');
            } else {
                this.#notify(error instanceof RangeError
                    ? error.message
                    : getErrorMessage(error, 'Unable to place your order. Try again.'));
            }
            return;
        } finally {
            if (!signal.aborted) this.#setBusy(false);
        }

        if (!signal.aborted) this.#onOrderGenerated(order);
    }

    #renderSummary() {
        const count = this.#viewModel.itemCount;
        this.#root.querySelector('[data-cart-count]').textContent = `${count} ${count === 1 ? 'item' : 'items'}`;
        const total = this.#formatPrice(this.#viewModel.total);
        this.#root.querySelector('[data-cart-subtotal]').textContent = total;
        this.#root.querySelector('[data-cart-total]').textContent = total;
        this.#root.querySelector('[data-cart-content]').hidden = this.#viewModel.isEmpty;
        this.#root.querySelector('[data-cart-empty]').hidden = !this.#viewModel.isEmpty;
    }

    #setBusy(busy) {
        this.#root.querySelector('.qatu-cart').setAttribute('aria-busy', String(busy));
        this.#root.querySelectorAll('button, input').forEach(control => {
            control.disabled = busy;
        });
    }

    #formatPrice(value) {
        return `$${priceFormatter.format(value)}`;
    }
}
