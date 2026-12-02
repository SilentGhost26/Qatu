import '../styles/components/content.css';
import '../styles/components/productCard.css';
import '../styles/components/sellerProfile.css';
import { formatPrice } from '../utils/currency.js';

const fallbackImage = new URL('../assets/producto.png', import.meta.url).href;

/** Seller product dashboard rendered inside the shared header and footer. */
export class SellerProfileView {
    #root;
    #viewModel;
    #unsubscribe;
    #events;
    #pendingDelete;
    #detailImages = [];

    constructor(root, viewModel) {
        if (!(root instanceof HTMLElement)) throw new TypeError('SellerProfileView requires a valid HTML mount element.');
        this.#root = root;
        this.#viewModel = viewModel;
    }

    async mount() {
        this.#events?.abort();
        this.#events = new AbortController();
        const { signal } = this.#events;
        this.#root.innerHTML = `
            <main class="qatu-content seller-profile">
                <div class="qatu-content__container">
                    <section aria-labelledby="seller-profile-title">
                        <h1 id="seller-profile-title" data-seller-name></h1>
                        <p data-seller-email></p>
                        <button type="button" data-add-product>Add products</button>
                    </section>
                    <section aria-labelledby="seller-products-title">
                        <h2 id="seller-products-title">Seller’s products</h2>
                        <p role="status" data-loading hidden>Loading products...</p>
                        <div role="alert" data-error hidden>
                            <p>Could not load profile. Please try again.</p>
                            <button type="button" data-retry>Try again</button>
                        </div>
                        <p data-empty hidden>This seller has no products. Add your first product.</p>
                        <div class="qatu-content__products" data-products aria-label="Your products"></div>
                        <nav class="qatu-content__more" aria-label="Product pages" data-pagination hidden>
                            <button class="qatu-content__more-button" type="button" data-previous>Previous</button>
                            <span data-page-label></span>
                            <button class="qatu-content__more-button" type="button" data-next>Next</button>
                        </nav>
                    </section>
                </div>
                <dialog aria-labelledby="product-form-title" data-product-dialog>
                    <form data-product-form>
                        <h2 id="product-form-title" data-form-title>Add product</h2>
                        <label>Product name <input name="productName" required maxlength="120"></label>
                        <label>Category
                            <select name="category" required data-category-select></select>
                        </label>
                        <div data-image-fields>
                            <label>Main image <input name="mainImage" type="file" accept="image/*" data-main-image></label>
                            <label>Additional images <input name="detailImages" type="file" accept="image/*" multiple data-detail-images></label>
                            <ul class="seller-profile__image-list" data-detail-image-list aria-label="Selected additional images" hidden></ul>
                        </div>
                        <p class="seller-profile__image-note" data-image-note hidden>Product images cannot be changed after creation.</p>
                        <label>Cost price <input name="costPrice" type="number" min="0" step="0.01" required></label>
                        <label>Markup (%) <input name="markupPercentage" type="number" min="0" step="0.01" required></label>
                        <label>Stock <input name="stock" type="number" min="1" step="1" required></label>
                        <label>Description <textarea name="description" required maxlength="2000"></textarea></label>
                        <p role="alert" data-form-error hidden>Complete all required fields with valid values.</p>
                        <div class="seller-profile__form-actions">
                            <button class="seller-profile__button seller-profile__button--primary" type="submit" data-save-product>Save product</button>
                            <button class="seller-profile__button" type="button" data-close-dialog>Cancel</button>
                        </div>
                    </form>
                </dialog>
                <dialog aria-labelledby="delete-product-title" data-delete-dialog>
                    <form method="dialog" class="seller-profile__delete-form">
                        <h2 id="delete-product-title">Delete product?</h2>
                        <p data-delete-message></p>
                        <div class="seller-profile__form-actions">
                            <button class="seller-profile__button seller-profile__button--danger" type="button" data-confirm-delete>Delete product</button>
                            <button class="seller-profile__button" type="submit" value="cancel">Cancel</button>
                        </div>
                    </form>
                </dialog>
            </main>`;

        this.#root.querySelector('[data-add-product]').addEventListener('click', () => this.#openForm(), { signal });
        this.#root.querySelector('[data-close-dialog]').addEventListener('click', () => this.#closeForm(), { signal });
        this.#root.querySelector('[data-confirm-delete]').addEventListener('click', () => this.#confirmDelete(), { signal });
        this.#root.querySelector('[data-retry]').addEventListener('click', () => this.#viewModel.load(), { signal });
        this.#root.querySelector('[data-previous]').addEventListener('click', () => this.#viewModel.changePage(this.#viewModel.page - 1), { signal });
        this.#root.querySelector('[data-next]').addEventListener('click', () => this.#viewModel.changePage(this.#viewModel.page + 1), { signal });
        this.#root.querySelector('[data-products]').addEventListener('click', event => this.#onProductAction(event), { signal });
        this.#root.querySelector('[data-product-form]').addEventListener('submit', event => this.#submitForm(event), { signal });
        this.#root.querySelector('[data-detail-images]').addEventListener('change', event => this.#addDetailImages(event), { signal });
        this.#unsubscribe = this.#viewModel.subscribe(() => this.#render());
        await this.#viewModel.load();
    }

    destroy() {
        this.#events?.abort();
        this.#unsubscribe?.();
        this.#unsubscribe = null;
        this.#root.replaceChildren();
    }

    #render() {
        const { user, loading, error, allProducts, products, page, totalPages } = this.#viewModel;
        this.#root.querySelector('[data-seller-name]').textContent = user?.displayName || 'Seller';
        this.#root.querySelector('[data-seller-email]').textContent = user?.email || '';
        this.#root.querySelector('[data-loading]').hidden = !loading;
        this.#root.querySelector('[data-error]').hidden = !error;
        this.#root.querySelector('[data-empty]').hidden = loading || error || allProducts.length > 0;
        const grid = this.#root.querySelector('[data-products]');
        grid.replaceChildren(...products.map(product => this.#createCard(product)));
        const pagination = this.#root.querySelector('[data-pagination]');
        pagination.hidden = loading || error || allProducts.length === 0 || totalPages < 2;
        this.#root.querySelector('[data-page-label]').textContent = `Page ${page} of ${totalPages}`;
        this.#root.querySelector('[data-previous]').disabled = page <= 1;
        this.#root.querySelector('[data-next]').disabled = page >= totalPages;
        const categorySelect = this.#root.querySelector('[data-category-select]');
        const selectedCategory = categorySelect.value;
        categorySelect.replaceChildren(...this.#viewModel.categories.map(category => {
            const option = document.createElement('option');
            option.value = category;
            option.textContent = category.charAt(0).toUpperCase() + category.slice(1);
            return option;
        }));
        if (this.#viewModel.categories.includes(selectedCategory)) categorySelect.value = selectedCategory;
    }

    #createCard(product) {
        const card = document.createElement('article');
        card.className = 'product-card';
        const media = document.createElement('div');
        media.className = 'product-card__media';
        const image = document.createElement('img');
        image.className = 'product-card__image';
        image.src = product.imageUrl || fallbackImage;
        image.alt = product.productName || 'Product image';
        media.append(image);
        const details = document.createElement('div');
        details.className = 'product-card__details';
        const title = document.createElement('h3');
        title.className = 'product-card__name';
        title.textContent = product.productName;
        const price = document.createElement('p');
        price.className = 'product-card__price';
        const salePrice = Number(product.salePrice ?? Number(product.costPrice) * (1 + Number(product.markupPercentage) / 100));
        price.textContent = formatPrice(salePrice);
        const actions = document.createElement('div');
        actions.className = 'product-card__purchase seller-profile__card-actions';
        const update = document.createElement('button');
        update.type = 'button';
        update.textContent = 'Update';
        update.dataset.action = 'update';
        update.dataset.productId = product.id;
        const remove = document.createElement('button');
        remove.type = 'button';
        remove.textContent = 'Delete';
        remove.dataset.action = 'delete';
        remove.dataset.productId = product.id;
        actions.append(update, remove);
        details.append(title, price, actions);
        card.append(media, details);
        return card;
    }

    #onProductAction(event) {
        const button = event.target.closest('button[data-action]');
        if (!button) return;
        const product = this.#viewModel.allProducts.find(item => item.id === button.dataset.productId);
        if (!product) return;
        if (button.dataset.action === 'update') this.#openForm(product);
        if (button.dataset.action === 'delete') {
            this.#pendingDelete = { productId: product.id, button };
            this.#root.querySelector('[data-delete-message]').textContent = `Delete “${product.productName}”? This action cannot be undone.`;
            this.#root.querySelector('[data-delete-dialog]').showModal();
        }
    }

    #openForm(product = null) {
        const dialog = this.#root.querySelector('[data-product-dialog]');
        const form = this.#root.querySelector('[data-product-form]');
        form.reset();
        this.#detailImages = [];
        this.#renderDetailImages();
        form.dataset.productId = product?.id || '';
        this.#root.querySelector('[data-form-title]').textContent = product ? 'Update product' : 'Add product';
        this.#root.querySelector('[data-save-product]').textContent = product ? 'Update product' : 'Add product';
        const file = this.#root.querySelector('[data-main-image]');
        file.required = !product;
        this.#root.querySelector('[data-image-fields]').hidden = Boolean(product);
        this.#root.querySelector('[data-image-note]').hidden = !product;
        file.disabled = Boolean(product);
        this.#root.querySelector('[data-detail-images]').disabled = Boolean(product);
        const categorySelect = this.#root.querySelector('[data-category-select]');
        const productCategory = product ? (typeof product.category === 'number' ? this.#viewModel.categories[product.category] : product.category) : null;
        if (productCategory && this.#viewModel.categories.includes(productCategory)) categorySelect.value = productCategory;
        for (const key of ['productName', 'costPrice', 'markupPercentage', 'stock', 'description']) {
            if (product) form.elements.namedItem(key).value = product[key] ?? (key === 'stock' ? product.inStock : '') ?? '';
        }
        this.#root.querySelector('[data-form-error]').hidden = true;
        dialog.showModal();
    }

    #closeForm() { this.#root.querySelector('[data-product-dialog]').close(); }

    async #submitForm(event) {
        event.preventDefault();
        const form = event.currentTarget;
        if (!form.reportValidity()) return;
        const product = {
            productName: form.elements.productName.value.trim(),
            category: form.elements.category.value,
            costPrice: Number(form.elements.costPrice.value),
            markupPercentage: Number(form.elements.markupPercentage.value),
            stock: Number(form.elements.stock.value),
            description: form.elements.description.value.trim(),
        };
        const productId = form.dataset.productId;
        if (!product.productName || !product.description || product.costPrice < 0 || product.markupPercentage < 0 || !Number.isInteger(product.stock) || product.stock < 1) {
            this.#root.querySelector('[data-form-error]').hidden = false;
            return;
        }
        if (!productId) {
            product.mainImage = form.elements.mainImage.files[0];
            product.detailImages = this.#detailImages.slice();
        }
        const save = this.#root.querySelector('[data-save-product]');
        save.disabled = true;
        const saved = await this.#viewModel.saveProduct(product, productId || null);
        save.disabled = false;
        if (saved) this.#closeForm();
    }

    #addDetailImages(event) {
        const input = event.currentTarget;
        this.#detailImages.push(...Array.from(input.files || []));
        // Clearing the picker allows the same file to be selected again and keeps prior picks.
        input.value = '';
        this.#renderDetailImages();
    }

    #renderDetailImages() {
        const list = this.#root.querySelector('[data-detail-image-list]');
        if (!list) return;
        list.replaceChildren(...this.#detailImages.map((file, index) => {
            const item = document.createElement('li');
            const name = document.createElement('span');
            name.textContent = file.name;
            const remove = document.createElement('button');
            remove.type = 'button';
            remove.textContent = 'Remove';
            remove.setAttribute('aria-label', `Remove ${file.name}`);
            remove.addEventListener('click', () => {
                this.#detailImages.splice(index, 1);
                this.#renderDetailImages();
            });
            item.append(name, remove);
            return item;
        }));
        list.hidden = this.#detailImages.length === 0;
    }

    async #confirmDelete() {
        const pending = this.#pendingDelete;
        if (!pending) return;
        const button = this.#root.querySelector('[data-confirm-delete]');
        button.disabled = true;
        pending.button.disabled = true;
        const deleted = await this.#viewModel.deleteProduct(pending.productId);
        button.disabled = false;
        if (!deleted) pending.button.disabled = false;
        else this.#root.querySelector('[data-delete-dialog]').close();
        this.#pendingDelete = null;
    }
}
