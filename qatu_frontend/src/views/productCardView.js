import '../styles/components/productCard.css';

export class ProductCardView {
    #root;
    #viewModel;
    #article = document.createElement('article');

    constructor(root, viewModel) {
        if (!(root instanceof HTMLElement)) {
            throw new TypeError('ProductCardView requires a valid HTML mount element.');
        }

        this.#root = root;
        this.#viewModel = viewModel;
    }

    mount() {
        this.#article.classList.add('product-card');
        this.#root.appendChild(this.#article);
        this.#article.innerHTML = `
            <div class="product-card__media">
                <img class="product-card__image" src="${this.#viewModel.imagePath}" alt="${this.#viewModel.altText}"/>
                <button class="product-card__favorite" type="button" aria-label="Add ${this.#viewModel.title} to favorites">
                    <span aria-hidden="true">&#9825;</span>
                </button>
            </div>
            <div class="product-card__details">
                <h2 class="product-card__name">
                    <a class="product-card__link" href="${this.#viewModel.route}">${this.#viewModel.title}</a>
                </h2>
                <p class="product-card__description">${this.#viewModel.description}</p>
                <div class="product-card__purchase">
                    <span class="product-card__price">$${this.#viewModel.price}</span>
                    <button class="product-card__add" type="button" aria-label="Add ${this.#viewModel.title} to cart">+</button>
                </div>
            </div>
        `;
        this.#bindEvents();
    }

    destroy() {
        this.#article.remove();
    }

    #bindEvents() {
        const addButton = this.#article.querySelector('.product-card__add');
        const favoriteButton = this.#article.querySelector('.product-card__favorite');

        addButton.addEventListener('click', async () => {
            addButton.disabled = true;
            try {
                await this.#viewModel.onAddProduct();
            } finally {
                addButton.disabled = false;
            }
        });
        favoriteButton.addEventListener('click', () => {
            this.#viewModel.onFavorite();
        });
        this.#article.querySelector('.product-card__link').addEventListener('click', event => {
            event.preventDefault();
            this.#viewModel.navigateTo();
        });
    }

}
