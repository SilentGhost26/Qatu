import '../styles/components/content.css';
import { ProductCardView } from './productCardView.js';
import { ProductCardViewModel } from '../viewmodels/productCardViewModel.js';

export class ContentView {
    #root;
    #viewModel;
    #productCardViews = [];
    #unsubscribe;

    constructor(root, viewModel) {
        if (!(root instanceof HTMLElement)) {
            throw new TypeError('ContentView requires a valid HTML mount element.');
        }

        this.#root = root;
        this.#viewModel = viewModel;
    }

    async mount() {
        this.#root.innerHTML = `
            <main class="qatu-content">
                <div class="qatu-content__container">
                    <nav class="qatu-content__categories" aria-label="Product categories">
                    </nav>

                    <section class="qatu-content__products" aria-label="Featured products"></section>

                    <div class="qatu-content__more">
                        <button class="qatu-content__more-button" type="button">See more</button>
                    </div>
                </div>
            </main>
        `;

        this.#bindEvents();
        this.#unsubscribe = this.#viewModel.subscribe(() => this.#render());
        await this.#viewModel.load();
    }

    destroy() {
        this.#unsubscribe?.();
        this.#unsubscribe = null;
        this.#productCardViews.forEach(view => view.destroy());
        this.#productCardViews = [];
        this.#root.replaceChildren();
    }

    #mountProductCards() {
        const productsRoot = this.#root.querySelector('.qatu-content__products');

        this.#viewModel.products.forEach(product => {
            const productViewModel = new ProductCardViewModel(
                route => this.#viewModel.navigateToProduct(route),
                product,
                () => this.#viewModel.showUnavailable(),
                item => this.#viewModel.addToCart(item),
            );
            const productView = new ProductCardView(productsRoot, productViewModel);

            productView.mount();
            this.#productCardViews.push(productView);
        });
    }

    #bindEvents() {
        const categories = this.#root.querySelector('.qatu-content__categories');
        const moreButton = this.#root.querySelector('.qatu-content__more-button');

        categories.addEventListener('click', event => {
            const categoryButton = event.target.closest('[data-category]');

            if (!categoryButton) return;
            this.#viewModel.selectCategory(categoryButton.dataset.category);
        });

        moreButton.addEventListener('click', async () => {
            await this.#viewModel.showMore();
        });
    }

    #render() {
        const categories = this.#root.querySelector('.qatu-content__categories');
        categories.innerHTML = this.#viewModel.categories.map(category => `
            <button
                class="qatu-content__category"
                type="button"
                data-category="${category}"
            >
                ${category}
            </button>
        `).join('');

        this.#root.querySelectorAll('[data-category]').forEach(button => {
            const isSelected = button.dataset.category === this.#viewModel.selectedCategory;
            button.setAttribute('aria-pressed', String(isSelected));
        });

        this.#productCardViews.forEach(view => view.destroy());
        this.#productCardViews = [];
        this.#mountProductCards();

        const moreButton = this.#root.querySelector('.qatu-content__more-button');
        moreButton.disabled = this.#viewModel.isLoading || !this.#viewModel.hasMore;
        moreButton.textContent = this.#viewModel.isLoading ? 'Loading...' : 'See more';
    }
}
