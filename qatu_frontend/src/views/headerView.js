const productsIconUrl = new URL('../assets/producto.png', import.meta.url).href;
const sellersIconUrl = new URL('../assets/vendedores.png', import.meta.url).href;
import '../styles/components/header.css';

import { ROUTES } from '../routes/routes.js';
export class HeaderView {
  #root;
  #viewModel;
  #unsubscribe;
  #rolesListener;
  #lastSellerState;

  constructor(root, viewModel) {
    if (!(root instanceof HTMLElement)) {
      throw new TypeError('HeaderView requires a valid HTML mount element.');
    }

    this.#root = root;
    this.#viewModel = viewModel;
  }

  mount() {
    this.#renderLayout();
    this.#bindEvents();
    this.#unsubscribe = this.#viewModel.subscribe(() => this.#render());
    this.#rolesListener = event => this.#viewModel.setRoles(event.detail?.roles);
    window.addEventListener('qatu:session-change', this.#rolesListener);
  }

  destroy() {
    this.#unsubscribe?.();
    if (this.#rolesListener) window.removeEventListener('qatu:session-change', this.#rolesListener);
    this.#root.replaceChildren();
  }

  #renderLayout() {
    const seller = this.#viewModel.isSeller;
    this.#lastSellerState = seller;
    this.#root.innerHTML = `
      <header class="site-header">
        <div class="header-container">
          <div class="header-top">
            <a href="${seller ? ROUTES.sellers : ROUTES.home}" class="brand" data-route="${seller ? ROUTES.sellers : ROUTES.home}" aria-label="Qatu, ${seller ? 'seller dashboard' : 'home'}">
              <span class="brand-logo" aria-hidden="true"></span>
              <span class="brand-name">Qatu</span>
            </a>

            ${seller ? '<span class="header-context">Seller workspace</span>' : `<form class="search-form" role="search">
              <button type="submit" class="search-button" aria-label="Search">
                &#128269;&#xFE0E;
              </button>
              <input type="search" name="search" placeholder="Search..." aria-label="Search products" spellcheck="false">
            </form>`}

            <a href="#${ROUTES.account}" class="user-link" data-route="${ROUTES.account}" aria-label="My account">
              <span class="user-icon" aria-hidden="true">&#128100;&#xFE0E;</span>
            </a>
          </div>

          ${seller ? '' : `<nav class="admin-nav" aria-label="Admin sections">
            <a href="${ROUTES.admin}#admin-sellers" data-admin-link="admin-sellers">&#128100;&#xFE0E; Current Sellers</a>
            <a href="${ROUTES.admin}#admin-requests" data-admin-link="admin-requests">&#10010;&#xFE0E; Sellers Request</a>
          </nav>`}

          <nav class="navbar" aria-label="${seller ? 'Seller navigation' : 'Main navigation'}">
            <div class="navbar-container">
              ${seller ? `<div class="navbar-main">
                <div class="navbar-home"><a href="${ROUTES.sellers}" data-route="${ROUTES.sellers}">Manage products</a></div>
                <div class="navbar-news"><a href="${ROUTES.salespersonRequests}" data-route="${ROUTES.salespersonRequests}">Requests</a></div>
              </div>` : `<div class="navbar-main">
                <div class="navbar-home">
                  <img class="img-size" src="${productsIconUrl}" alt="">
                  <a href="${ROUTES.products}" data-route="${ROUTES.products}">Products</a>
                </div>

                <div class="navbar-news">
                  <img class="img-size" src="${sellersIconUrl}" alt="">
                  <a href="#${ROUTES.sellers}" data-route="${ROUTES.sellers}">Sellers</a>
                </div>
              </div>`}

              ${seller ? '' : `<div class="navbar-actions">
                <a href="${ROUTES.cart}" class="cart-icon" data-route="${ROUTES.cart}" aria-label="Cart">
                  &#128722;&#xFE0E;
                </a>
                <a href="${ROUTES.cart}" class="cart-button" data-route="${ROUTES.cart}">View Cart</a>
              </div>`}
            </div>
          </nav>
        </div>
      </header>
    `;
  }

  #bindEvents() {
    this.#root.addEventListener('input', (event) => {
      if (event.target.name !== 'search') return;
      this.#viewModel.updateSearchQuery(event.target.value);
    });

    this.#root.addEventListener('submit', (event) => {
      if (!event.target.matches('.search-form')) return;
      event.preventDefault();
      this.#viewModel.submitSearch();
    });

      this.#root.addEventListener('click', async (event) => {
      const adminLink = event.target.closest('[data-admin-link]');
      if (adminLink) {
        event.preventDefault();
        const sectionId = adminLink.dataset.adminLink;
        const adminPath = new URL(ROUTES.admin, window.location.origin).pathname;

        if (window.location.pathname !== adminPath) {
          await this.#viewModel.navigateTo(ROUTES.admin);
        }
        document.getElementById(sectionId)?.scrollIntoView({ behavior: 'smooth' });
        return;
      }

      const routeLink = event.target.closest('[data-route]');
      if (!routeLink) return;
      event.preventDefault();
      this.#viewModel.navigateTo(routeLink.dataset.route);
    })
  }

  #render() {
    const searchInput = this.#root.querySelector('input[name="search"]');
    if (searchInput) searchInput.value = this.#viewModel.searchString;
    if (this.#lastSellerState !== this.#viewModel.isSeller) {
      this.#lastSellerState = this.#viewModel.isSeller;
      this.#renderLayout();
    }
  }
}
