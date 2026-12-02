
import { ContentView } from '../views/contentView.js';
import { ContentViewModel } from '../viewmodels/contentViewModel.js';

import { CartView } from '../views/cartView.js';
import { CartViewModel } from '../viewmodels/cartViewModel.js';
import { OrderConfirmationView } from '../views/orderConfirmationView.js';
import { OrderConfirmationViewModel } from '../viewmodels/orderConfirmationViewModel.js';

import { ProductDetailView } from '../views/productDetailView.js';
import { ProductDetailViewModel } from '../viewmodels/productDetailViewModel.js';

import { AdminRequestsView } from '../views/adminRequestsView.js';
import { AdminRequestsViewModel } from '../viewmodels/adminRequestsViewModel.js';
import { SalespersonRequestsView } from '../views/salespersonRequestsView.js';
import { SalespersonRequestsViewModel } from '../viewmodels/salespersonRequestsViewModel.js';

import {
    cartService,
    productCatalogService,
    productService,
    recommendationService,
    sellerProductService,
    registrationService,
    adminRequestService,
    salespersonRequestService
} from '../compositions.js';

import {
    showNotification,
    showNotImplemented
} from '../views/notification.js';

import { getSession, isAdmin, observeAuthState } from '../services/auth.service.js';
import { setForbiddenHandler } from '../services/api.service.js';
import { createLoginViewModel } from '../viewmodels/LoginViewModel.js';
import { createRegisterViewModel } from '../viewmodels/RegisterViewModel.js';
import { createHomeViewModel } from '../viewmodels/HomeViewModel.js';
import { LoginView } from '../views/LoginView.js';
import { RegisterView } from '../views/RegisterView.js';
import { HomeView } from '../views/HomeView.js';
import { UnauthorizedView } from '../views/unauthorizedView.js';
import { SellerProfileView } from '../views/sellerProfileView.js';
import { SellerProfileViewModel } from '../viewmodels/sellerProfileViewModel.js';

import { ROUTES } from './routes.js';

const contentRoot = document.querySelector('#content-root');
const loginView = new LoginView(contentRoot, createLoginViewModel(registrationService));
const registerView = new RegisterView(contentRoot, createRegisterViewModel(registrationService));
const accountView = new HomeView(contentRoot, createHomeViewModel());

/**
 * Resolves an application route to its pathname.
 * @param {string} route Application route.
 * @returns {string} Resolved pathname.
 */
function getPathname(route) {
    return new URL(route, window.location.origin).pathname;
}

/** Matches the product detail route and captures the product id. */
const productDetailPattern = new RegExp(
    `^${getPathname(`${ROUTES.products}products/`)}([^/]+)/?$`
);

function getOrderConfirmationStorageKey() {
    return `qatu:last-order-confirmation:${currentUser?.uid ?? 'guest'}`;
}

function getSavedOrderConfirmation() {
    try {
        return JSON.parse(sessionStorage.getItem(getOrderConfirmationStorageKey()) ?? 'null');
    } catch {
        return null;
    }
}

/**
 * Creates the product detail View for the given product id.
 * @param {string} productId Product identifier from the URL.
 * @returns {ProductDetailView} Detail View.
 */
function createProductDetailView(productId) {
    const viewModel = new ProductDetailViewModel(
        productService,
        cartService,
        productId,
        recommendationService
    );

    return new ProductDetailView(
        contentRoot,
        viewModel,
        showNotification,
        navigate
    );
}

/**
 * Creates routed Views with their ViewModels and shared dependencies.
 * Routes are public unless authenticated is true or roles lists allowed token roles.
 */
const routes = new Map([
    [
        getPathname(ROUTES.home),
        {
            createView: () => {
                const viewModel = new ContentViewModel(
                    navigate,
                    showNotImplemented,
                    productCatalogService,
                    showNotification,
                    cartService,
                    showNotification
                );

                return new ContentView(contentRoot, viewModel);
            },
        },
    ],
    [
        getPathname(ROUTES.cart),
        {
            roles: ['Customer'],
            createView: () => {
                const viewModel = new CartViewModel(cartService);

                return new CartView(
                    contentRoot,
                    viewModel,
                    showNotification,
                    order => {
                        try {
                            sessionStorage.setItem(getOrderConfirmationStorageKey(), JSON.stringify(order));
                        } catch {}
                        navigate(ROUTES.orderConfirmation, { state: { order } });
                    }
                );
            },
        },
    ],
    [
        getPathname(ROUTES.sellers),
        {
            roles: ['Salesperson'],
            createView: () => {
                const viewModel = new SellerProfileViewModel(sellerProductService, showNotification, productCatalogService);
                viewModel.setUser(currentUser);
                return new SellerProfileView(contentRoot, viewModel);
            },
        },
    ],
    [
        getPathname(ROUTES.orderConfirmation),
        {
            roles: ['Customer'],
            createView: () => {
                const viewModel = new OrderConfirmationViewModel(
                    window.history.state?.order ?? getSavedOrderConfirmation(),
                );
                return new OrderConfirmationView(contentRoot, viewModel);
            },
        },
    ],
    [getPathname(ROUTES.unauthorized), { createView: () => new UnauthorizedView(contentRoot) }],
    [getPathname(ROUTES.login), { createView: () => loginView }],
    [getPathname(ROUTES.register), { createView: () => registerView }],
    [
        getPathname(ROUTES.account),
        {
            authenticated: true,
            createView: () => {
                accountView.setUser(currentUser, currentRoles);
                return accountView;
            },
        },
    ],
    [
        getPathname(ROUTES.salespersonRequests),
        {
            roles: ['Customer', 'Salesperson'],
            authenticated: true,
            createView: () => {
                const viewModel = new SalespersonRequestsViewModel(
                    salespersonRequestService,
                    { isSalesperson: currentRoles.includes('Salesperson') },
                );
                return new SalespersonRequestsView(contentRoot, viewModel, showNotification);
            },
        },
    ],
    [
        getPathname(ROUTES.admin),
        {
            roles: ['Admin'],
            authenticated: true,
            createView: () => {
                const viewModel = new AdminRequestsViewModel(
                    adminRequestService,
                    isAdmin
                );

                return new AdminRequestsView(
                    contentRoot,
                    viewModel,
                    showNotImplemented,
                    () => navigate(ROUTES.home, { replace: true })
                );
            },
        },
    ],
]);

let activeView = null;
let routerStarted = false;
let currentUser = null;
let currentRoles = [];
let unsubscribeAuth = null;
let navigationVersion = 0;
let initialRouteChecked = false;

function destroyActiveView() {
    if (typeof activeView?.destroy === 'function') {
        activeView.destroy();
    } else {
        activeView?.unmount?.();
    }
}

function navigateToAuthView(view, route) {
    const formValues = activeView?.getFormValues?.();
    if (formValues) view.setFormValues(formValues);
    navigate(route);
}

function handleNavigateRegister() {
    navigateToAuthView(registerView, ROUTES.register);
}

function handleNavigateLogin() {
    navigateToAuthView(loginView, ROUTES.login);
}

function handleAuthState() {
    return router();
}

function handleForbidden() {
    if (window.location.pathname !== getPathname(ROUTES.unauthorized)) {
        return navigate(ROUTES.unauthorized, { replace: true });
    }
}

function handleAuthError(error) {
    loginView.setError(error.message);
    navigate(ROUTES.login, { replace: true });
}

/**
 * Replaces the active View using the current pathname.
 * @returns {Promise<void>} Resolves after the new View mounts.
 */
async function router() {
    const version = ++navigationVersion;
    const path = window.location.pathname;
    const productMatch = path.match(productDetailPattern);

    let route = productMatch
        ? { createView: () => createProductDetailView(decodeURIComponent(productMatch[1])) }
        : routes.get(path) ?? routes.get(getPathname(ROUTES.home));

    let session;
    try {
        session = await getSession();
    } catch {
        if (version !== navigationVersion) return;
        loginView.setError('Unable to verify your session. Please sign in again.');
        window.history.replaceState({}, '', ROUTES.login);
        route = routes.get(getPathname(ROUTES.login));
        session = { user: null, roles: [] };
    }

    if (version !== navigationVersion) return;
    currentUser = session.user;
    currentRoles = session.roles;
    window.dispatchEvent(new CustomEvent('qatu:session-change', { detail: { roles: currentRoles } }));

    if (!initialRouteChecked) {
        initialRouteChecked = true;
        const isHome = path === getPathname(ROUTES.home);
        if (isHome && session.roles.includes('Admin')) {
            return navigate(ROUTES.admin, { replace: true });
        }
    }

    if ((route.authenticated || route.roles?.length) && !currentUser) {
        return navigate(ROUTES.login, { replace: true });
    }

    if (route.roles?.length && !route.roles.some((role) => session.roles.includes(role))) {
        if (path === getPathname(ROUTES.sellers) && session.roles.includes('Customer')) {
            window.history.replaceState({}, '', ROUTES.home);
            showNotImplemented();
            return;
        }
        return navigate(ROUTES.unauthorized, { replace: true });
    }

    if (currentUser && [ROUTES.login, ROUTES.register].some((url) => path === getPathname(url))) {
        return navigate(session.roles.includes('Admin') ? ROUTES.admin : ROUTES.account, { replace: true });
    }

    destroyActiveView();

    activeView = route.createView();
    const isAuthScreen =
        activeView === loginView ||
        activeView === registerView;
    contentRoot.classList.toggle('auth-page', isAuthScreen);
    contentRoot.classList.toggle('account-page', activeView === accountView);
    document.body.classList.toggle('auth-page', isAuthScreen);

    const isAdminUser = session.roles.includes('Admin');
    document.body.classList.toggle(
        'admin-page',
        activeView instanceof AdminRequestsView ||
        (activeView === accountView && isAdminUser)
    );

    await activeView.mount();
}

/**
 * Opens an implemented route without reloading, or reports an unavailable action.
 * External destinations use normal browser navigation.
 * @param {string} route Destination URL or application route.
 * @param {{replace?: boolean, state?: object}} [options] History navigation options and route data.
 * @returns {Promise<void> | undefined} Mount completion for an implemented local route.
 */
function navigate(route, { replace = false, state = {} } = {}) {
    const targetUrl = new URL(route, window.location.origin);

    if (targetUrl.origin !== window.location.origin) {
        window.location.assign(targetUrl.href);
        return;
    }

    if (
        !routes.has(targetUrl.pathname) &&
        !productDetailPattern.test(targetUrl.pathname)
    ) {
        showNotImplemented();
        return;
    }

    if (replace) {
        window.history.replaceState(state, '', targetUrl.href);
    } else {
        window.history.pushState(state, '', targetUrl.href);
    }

    return router();

}

/**
 * Intercepts application links while preserving modified clicks and downloads.
 * @param {MouseEvent} event Link click event.
 */
function handleDocumentClick(event) {
    if (event.defaultPrevented) return;

    if (
        event.button !== 0 ||
        event.ctrlKey ||
        event.metaKey ||
        event.shiftKey ||
        event.altKey
    ) {
        return;
    }

    if (!(event.target instanceof Element)) return;

    const link = event.target.closest('a[data-route]');

    if (
        !link ||
        link.target === '_blank' ||
        link.hasAttribute('download')
    ) {
        return;
    }

    const route = link.dataset.route ?? link.getAttribute('href');

    if (!route) return;

    event.preventDefault();
    navigate(route);
}

/**
 * Starts history and link handling, then mounts the initial View.
 * @returns {Promise<void>} Resolves after the initial View mounts.
 * @throws {Error} If the content mount element is missing.
 */
export function startRouter() {
    if (!contentRoot) {
        throw new Error(
            'Router requires an element with id "content-root".'
        );
    }

    if (!routerStarted) {
        window.addEventListener('popstate', router);
        document.addEventListener('click', handleDocumentClick);
        contentRoot.addEventListener('qatu:navigate-register', handleNavigateRegister);
        contentRoot.addEventListener('qatu:navigate-login', handleNavigateLogin);

        routerStarted = true;
        setForbiddenHandler(handleForbidden);
        unsubscribeAuth = observeAuthState(handleAuthState, handleAuthError);
    }

    return router();
}

/**
 * Removes router listeners and destroys the active View.
 */
export function stopRouter() {
    if (!routerStarted) return;

    window.removeEventListener('popstate', router);
    document.removeEventListener('click', handleDocumentClick);
    contentRoot.removeEventListener('qatu:navigate-register', handleNavigateRegister);
    contentRoot.removeEventListener('qatu:navigate-login', handleNavigateLogin);

    setForbiddenHandler(null);
    navigationVersion++;
    unsubscribeAuth?.();
    unsubscribeAuth = null;
    destroyActiveView();
    activeView = null;
    currentRoles = [];
    initialRouteChecked = false;
    contentRoot.classList.remove('auth-page');
    contentRoot.classList.remove('account-page');
    document.body.classList.remove('auth-page');
    document.body.classList.remove('admin-page');
    routerStarted = false;
}

export default navigate;
