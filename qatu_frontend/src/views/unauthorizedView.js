import { ROUTES } from '../routes/routes.js';
import '../styles/unauthorized.css';

/** Displays the access-denied page without requesting protected data. */
export class UnauthorizedView {
    /**
     * @param {HTMLElement} root Container where the page is rendered.
     */
    constructor(root) {
        this.root = root;
    }

    /** Renders the access-denied message and a link to the public catalog. */
    mount() {
        this.root.innerHTML = `
            <section class="qatu-unauthorized" aria-labelledby="unauthorized-title">
                <p>403</p>
                <h1 id="unauthorized-title">Access denied</h1>
                <p>You do not have permission to access this page or resource.</p>
                <a href="${ROUTES.home}" data-route="${ROUTES.home}">Return to the store</a>
            </section>`;
    }
}
