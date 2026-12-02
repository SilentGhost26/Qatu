/**
 * Presents backend product details and coordinates quantity, images, and cart actions.
 */
export class ProductDetailViewModel{
    #productService;
    #cartService;
    #productId;
    #detail = null;
    #quantity = 1;
    #imageIndex = 0;
    #images = [];
    #recommendations = [];
    #recommendationService;

    /**
     * Connects product details with the existing catalog, cart, and recommendation services.
     * @param {object} productService Source of product data through getProductById.
     * @param {object} cartService Cart service supporting addItem.
     * @param {string} productId Product identifier taken from the route.
     * @param {object} recommendationService Source of similar product recommendations.
     */
    constructor(productService, cartService, productId, recommendationService) {
        this.#productService = productService;
        this.#cartService = cartService;
        this.#productId = productId;
        this.#recommendationService = recommendationService;
    }

    get isFound(){
        return this.#detail != null;
    }

    get product(){
        return {...this.#detail};
    }
    
    get description(){
        return this.#detail.description;
    }

    get recommendations(){
        return [...this.#recommendations];
    }

    get currentImage(){
        return this.#images[this.#imageIndex] ?? null;
    }

    get hasManyImages(){
        return this.#images.length > 1;
    }

    /**
     * Shows the next image, wrapping to the first one
     */
    showNextImage(){
        if (this.#images.length > 1) {
            this.#imageIndex = (this.#imageIndex + 1) % this.#images.length;
        }
    }

    /**
     * Shows the previous image, wrapping to the last one
     */
    showPreviousImage(){
        const total = this.#images.length;
        if (total > 1) {
            this.#imageIndex = (this.#imageIndex - 1 + total) % total;
        }
    }

    get quantity(){
        return this.#quantity;
    }

    get inStock(){
        return this.#detail?.inStock ?? 0;
    }

    get isOutOfStock(){
        return this.inStock < 1;
    }

    get unitPrice(){
        const { costPrice, markupPercentage } = this.#detail;
        return Math.round(costPrice * (1 + markupPercentage / 100) * 100) / 100;
    }

    get total(){
        return Math.round(this.unitPrice * 100) * this.#quantity / 100;
    }

    /**
     * Loads the selected backend product and resets its presentation state.
     * @returns {Promise<void>}
     */
    async load() {
        this.#detail = null;
        this.#quantity = 0;
        this.#imageIndex = 0;
        this.#images = [];
        this.#recommendations = [];

        this.#detail = await this.#productService.getProductById(this.#productId);
        if (!this.isFound) return;

        const detailImages = [...(this.#detail.detailImages ?? [])]
            .sort((first, second) => first.position - second.position)
            .map(image => image.imageUrl);
        this.#images = [...new Set([this.#detail.imageUrl, ...detailImages].filter(Boolean))];
        this.#quantity = this.isOutOfStock ? 0 : 1;
        this.#recommendations = await this.#recommendationService
            .getRecommendations(this.#productId)
            .catch(() => []);
    }

    /**
     * Changes the select quantity
     * @param {number} quantity, integer number between 1 and the available stock
     * @throws {RangeError} if the quantity is invalid
     */
    setQuantity(quantity){
        if (!Number.isSafeInteger(quantity) || quantity < 1 || quantity > this.inStock){    
            throw new RangeError('Quantity out of range');  
        }else{
            this.#quantity = quantity;
        }
    }

    /**
     * Adds the select quantity to the cart
     * @returns {Promise<void>}
     */
    async addToCart(){
        this.setQuantity(this.#quantity);
        await this.#cartService.addItem(this.#detail.id, this.#quantity);
    }


}