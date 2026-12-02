import { apiRequest } from './api.service.js';

/** Product management requests scoped to the authenticated salesperson. */
export class SellerProductService {
    async getMyProducts() {
        const response = await apiRequest('products/mine');
        const products = await response.json();
        if (!Array.isArray(products)) throw new TypeError('The seller products API returned an invalid response.');
        return products;
    }

    async createProduct(product) {
        const body = new FormData();
        for (const [key, value] of Object.entries(product)) {
            if (value === undefined || value === null || value === '') continue;
            if (key === 'mainImage') body.append('MainImage', value);
            else if (key === 'detailImages') {
                for (const image of value) if (image) body.append('DetailImages', image);
            } else body.append(key[0].toUpperCase() + key.slice(1), String(value));
        }
        const response = await apiRequest('products', { method: 'POST', body });
        return response.json();
    }

    async updateProduct(productId, product) {
        const response = await apiRequest(`products/${encodeURIComponent(productId)}`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(product),
        });
        return response.json();
    }

    async deleteProduct(productId) {
        await apiRequest(`products/${encodeURIComponent(productId)}`, { method: 'DELETE' });
    }
}
