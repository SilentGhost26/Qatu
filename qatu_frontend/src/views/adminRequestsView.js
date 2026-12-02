import '../styles/admin.css';
import { getErrorMessage } from '../services/apiError.js';

function escapeHtml(value) {
    return String(value ?? '').replace(/[&<>"']/g, character => ({
        '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;',
    })[character]);
}

const EMPTY_ICON = `
<svg class="qatu-admin__state-icon" viewBox="0 0 48 48" fill="currentColor" aria-hidden="true">
    <circle cx="24" cy="15" r="8"/>
    <path d="M8 40c0-8 7-13 16-13s16 5 16 13v2H8z"/>
    <path d="M8 8l32 32" stroke="var(--color-background)" stroke-width="8"/>
    <path d="M8 8l32 32" stroke="currentColor" stroke-width="4" fill="none"/>
</svg>`;

const ERROR_ICON = `
<svg class="qatu-admin__state-icon" viewBox="0 0 64 48" fill="currentColor" aria-hidden="true">
    <rect x="6" y="6" width="5" height="38"/>
    <rect x="53" y="6" width="5" height="38"/>
    <rect x="4" y="10" width="56" height="14" fill="none" stroke="currentColor" stroke-width="3"/>
    <path d="M14 24l8-14h5l-8 14zM29 24l8-14h5l-8 14zM44 24l8-14h3l-8 14z"/>
</svg>`;

/**
 * Renders the administrator page: pending salesperson requests and current sellers.
 * Row actions are placeholders until the detail and confirmation modals exist.
 */
export class AdminRequestsView {
    #root;
    #viewModel;
    #onUnavailable;
    #onForbidden;
    #events;
    #processing = false;

    /**
     * @param {HTMLElement} root Page container.
     * @param {import('../viewmodels/adminRequestsViewModel.js').AdminRequestsViewModel} viewModel
     * @param {function(): void} onUnavailable Reports an action not implemented yet.
     * @param {function(): void} onForbidden Leaves the page when the user is not an admin.
     */
    constructor(root, viewModel, onUnavailable, onForbidden) {
        if (!(root instanceof HTMLElement)) {
            throw new TypeError('AdminRequestsView requires a valid HTML mount element.');
        }
        this.#root = root;
        this.#viewModel = viewModel;
        this.#onUnavailable = onUnavailable;
        this.#onForbidden = onForbidden;
    }

    async mount() {
        this.#events?.abort();
        this.#events = new AbortController();
        const { signal } = this.#events;

        this.#root.innerHTML = `
        <main class="qatu-admin" aria-busy="true">
            <div class="qatu-admin__bar">
            </div>

            <p class="qatu-admin__status" role="status" data-admin-loading>Loading requests...</p>

            <div data-admin-content hidden>
                <section class="qatu-admin__section" id="admin-requests" aria-labelledby="admin-requests-title">
                    <h1 id="admin-requests-title">Sellers Request</h1>
                    <div class="qatu-admin__table-wrap" data-requests-table>
                        <table class="qatu-admin__table">
                            <thead>
                                <tr>
                                    <th scope="col">Name</th>
                                    <th scope="col" class="qatu-admin__col-type">Type</th>
                                    <th scope="col">Business Field</th>
                                    <th scope="col">Actions</th>
                                </tr>
                            </thead>
                            <tbody data-requests-body></tbody>
                        </table>
                    </div>
                    <div class="qatu-admin__state-block" data-requests-empty hidden>
                        ${EMPTY_ICON}
                        <p>There are no seller requests.</p>
                    </div>
                    <div class="qatu-admin__state-block" role="alert" data-requests-error hidden>
                        ${ERROR_ICON}
                        <p>Sorry, we were unable to load the requesting users. Please try reloading.</p>
                        <button class="qatu-admin__button" type="button" data-admin-retry>Reload</button>
                    </div>
                    <button class="qatu-admin__button qatu-admin__more" type="button" data-more="requests" hidden>See more</button>
                </section>

                <section class="qatu-admin__section" id="admin-sellers" aria-labelledby="admin-sellers-title">
                    <h2 id="admin-sellers-title">Current Sellers</h2>
                    <div class="qatu-admin__table-wrap" data-sellers-table>
                        <table class="qatu-admin__table">
                            <thead>
                                <tr>
                                    <th scope="col">Name</th>
                                    <th scope="col" class="qatu-admin__col-type">Type</th>
                                    <th scope="col">Business Field</th>
                                    <th scope="col">State</th>
                                    <th scope="col">Actions</th>
                                </tr>
                            </thead>
                            <tbody data-sellers-body></tbody>
                        </table>
                    </div>
                    <div class="qatu-admin__state-block" data-sellers-empty hidden>
                        ${EMPTY_ICON}
                        <p>There are no sellers</p>
                    </div>
                    <div class="qatu-admin__state-block" role="alert" data-sellers-error hidden>
                        ${ERROR_ICON}
                        <p>Sorry, we were unable to load the users. Please try reloading.</p>
                        <button class="qatu-admin__button" type="button" data-admin-retry>Reload</button>
                    </div>
                    <button class="qatu-admin__button qatu-admin__more" type="button" data-more="sellers" hidden>See more</button>
                </section>
            </div>

            <dialog class="qatu-modal" aria-labelledby="admin-modal-title" data-admin-modal></dialog>
        </main>
        `;
        this.#root.addEventListener('click', event => this.#handleClick(event), { signal });

        this.#root.querySelector('[data-admin-modal]').addEventListener('cancel', event => {
            if (this.#processing) event.preventDefault();
        }, { signal });

        await this.#load();
    }

    destroy() {
        this.#events?.abort();
        this.#root.replaceChildren();
    }

    async #load() {
        const { signal } = this.#events;
        const loading = this.#root.querySelector('[data-admin-loading]');
        const content = this.#root.querySelector('[data-admin-content]');

        loading.hidden = false;
        content.hidden = true;
        this.#setBusy(true);

        try {
            await this.#viewModel.load();
            if (signal.aborted) return;
            this.#render();
            content.hidden = false;
        } catch (e) {
            if (signal.aborted) return;
            if (e?.status === 403) {
                this.#onForbidden();
                return;
            }
            this.#renderError();
            content.hidden = false;
        } finally {
            if (!signal.aborted) {
                loading.hidden = true;
                this.#setBusy(false);
            }
        }
    }

    #handleClick(event) {
        if (event.target.matches('[data-admin-modal]')) {
            if (!this.#processing) this.#closeModal();
            return;
        }

        const target = event.target.closest(
            '[data-scroll], [data-more], [data-admin-retry], [data-action], [data-modal-close], [data-modal-save], [data-confirm-yes], [data-confirm-delete]'
        );
        if (!target) return;

        if (target.dataset.scroll) {
            this.#root.querySelector(`#${target.dataset.scroll}`)?.scrollIntoView({ behavior: 'smooth' });
        } else if (target.dataset.more === 'requests') {
            this.#viewModel.showMoreRequests();
            this.#render();
        } else if (target.dataset.more === 'sellers') {
            this.#viewModel.showMoreSellers();
            this.#render();
        } else if ('adminRetry' in target.dataset) {
            this.#load();
        } else if ('modalClose' in target.dataset) {
            this.#closeModal();
        } else if ('modalSave' in target.dataset) {
            // No backend endpoint edits sellers yet: nothing is saved or closed.
            this.#closeModal();
            this.#onUnavailable();
        } else if ('confirmYes' in target.dataset) {
            this.#confirm(target);
        } else if ('confirmDelete' in target.dataset) {
            this.#closeModal();
            this.#onUnavailable();
        } else if (target.dataset.action === 'view' || target.dataset.action === 'edit') {
            const id = target.closest('[data-request-id]')?.dataset.requestId;
            this.#openModal(target.dataset.action, id);
        } else if (['approve', 'reject', 'delete'].includes(target.dataset.action)) {
            const id = target.closest('[data-request-id]')?.dataset.requestId;
            this.#openConfirm(target.dataset.action, id);
        }
    }

    #render() {
        const requests = this.#viewModel.pendingRequests;
        const sellers = this.#viewModel.currentSellers;

        this.#root.querySelector('[data-requests-body]').innerHTML =
            requests.map(item => this.#requestRow(item)).join('');
        this.#root.querySelector('[data-sellers-body]').innerHTML =
            sellers.map(item => this.#sellerRow(item)).join('');

        this.#setSection('requests', requests.length ? 'data' : 'empty');
        this.#setSection('sellers', sellers.length ? 'data' : 'empty');
        this.#root.querySelector('[data-more="requests"]').hidden = !this.#viewModel.hasMoreRequests;
        this.#root.querySelector('[data-more="sellers"]').hidden = !this.#viewModel.hasMoreSellers;
    }

    #renderError() {
        this.#setSection('requests', 'error');
        this.#setSection('sellers', 'error');
        this.#root.querySelector('[data-more="requests"]').hidden = true;
        this.#root.querySelector('[data-more="sellers"]').hidden = true;
    }

    /**
     * Shows one of the three section states: data, empty or error.
     * @param {'requests' | 'sellers'} name Section name.
     * @param {'data' | 'empty' | 'error'} state State to show.
     */
    #setSection(name, state) {
        const part = suffix => this.#root.querySelector(`[data-${name}-${suffix}]`);
        part('table').hidden = state !== 'data';
        part('empty').hidden = state !== 'empty';
        part('error').hidden = state !== 'error';
    }

    #cells(item) {
        const name = item.companyName || 'Individual seller';
        return {
            name: escapeHtml(name),
            label: escapeHtml(name),
            type: `<td class="qatu-admin__col-type">${escapeHtml(item.sellerType)}</td>`,
            field: escapeHtml(item.businessField || '-'),
        };
    }

    #requestRow(item) {
        const c = this.#cells(item);
        return `
        <tr data-request-id="${escapeHtml(item.id)}">
            <td>${c.name}</td>
            ${c.type}
            <td>${c.field}</td>
            <td>
                <div class="qatu-admin__actions">
                    <button class="qatu-admin__icon" type="button" data-action="view" aria-label="View details of ${c.label}">&#128065;&#xFE0E;</button>
                    <button class="qatu-admin__action qatu-admin__action--solid" type="button" data-action="approve" aria-label="Approve ${c.label}">
                        <span class="qatu-admin__action-text">Accept</span><span class="qatu-admin__action-icon" aria-hidden="true">&#10003;</span>
                    </button>
                    <button class="qatu-admin__action qatu-admin__action--solid" type="button" data-action="reject" aria-label="Reject ${c.label}">
                        <span class="qatu-admin__action-text">Reject</span><span class="qatu-admin__action-icon" aria-hidden="true">&#10005;</span>
                    </button>
                </div>
            </td>
        </tr>`;
    }

    #sellerRow(item) {
        const c = this.#cells(item);
        return `
        <tr data-request-id="${escapeHtml(item.id)}">
            <td>${c.name}</td>
            ${c.type}
            <td>${c.field}</td>
            <td><span class="qatu-admin__state"><span class="qatu-admin__dot" aria-hidden="true"></span>Active</span></td>
            <td>
                <div class="qatu-admin__actions">
                    <button class="qatu-admin__icon" type="button" data-action="view" aria-label="View details of ${c.label}">&#128065;&#xFE0E;</button>
                    <button class="qatu-admin__icon" type="button" data-action="edit" aria-label="Edit ${c.label}">&#9998;&#xFE0E;</button>
                    <button class="qatu-admin__icon" type="button" data-action="delete" aria-label="Delete ${c.label}">&#128465;&#xFE0E;</button>
                </div>
            </td>
        </tr>`;
    }

    #setBusy(busy) {
        this.#root.querySelector('.qatu-admin').setAttribute('aria-busy', String(busy));
    }

    #openModal(mode, id) {
        const item = this.#viewModel.findById(id);
        if (!item) return;

        const modal = this.#root.querySelector('[data-admin-modal]');
        modal.innerHTML = mode === 'edit' ? this.#editTemplate(item) : this.#viewTemplate(item);
        modal.showModal();
    }

    #closeModal() {
        this.#root.querySelector('[data-admin-modal]')?.close();
    }

    #field(id, label, value, { editable = false } = {}) {
        return `
            <div class="qatu-modal__field">
                <label for="${id}">${label}</label>
                <input id="${id}" name="${id}" type="text" value="${escapeHtml(value)}" ${editable ? '' : 'readonly'}>
            </div>`;
    }

    #modalValues(item) {
        const capitalize = text => text.charAt(0).toUpperCase() + text.slice(1);
        return {
            name: item.companyName || 'Individual seller',
            type: capitalize(item.sellerType),
            field: item.businessField || '-',
            address: item.address,
            created: new Date(item.createdOn).toLocaleDateString('en-GB'),
            status: capitalize(item.status),
        };
    }

    #viewTemplate(item) {
        const v = this.#modalValues(item);
        return `
        <div class="qatu-modal__panel">
            <header class="qatu-modal__header">
                <h2 id="admin-modal-title">View Information Seller</h2>
                <button class="qatu-modal__close" type="button" data-modal-close aria-label="Close">&times;</button>
            </header>
            <div class="qatu-modal__body">
                ${item.username ? this.#field('modal-username', 'Username', item.username) : ''}
                ${this.#field('modal-name', 'Name', v.name)}
                ${this.#field('modal-type', 'Type', v.type)}
                ${this.#field('modal-field', 'Business Field', v.field)}
                ${this.#field('modal-address', 'Address', v.address)}
                ${this.#field('modal-created', 'Created on', v.created)}
                ${this.#field('modal-status', 'Estate', v.status)}
                <div class="qatu-modal__actions">
                    <button class="qatu-admin__action qatu-admin__action--solid" type="button" data-modal-close>Exit</button>
                </div>
            </div>
        </div>`;
    }

    #editTemplate(item) {
        const v = this.#modalValues(item);
        const isCompany = item.sellerType === 'company';
        return `
        <div class="qatu-modal__panel">
            <header class="qatu-modal__header">
                <h2 id="admin-modal-title">Edit Information Seller</h2>
                <button class="qatu-modal__close" type="button" data-modal-close aria-label="Close">&times;</button>
            </header>
            <form class="qatu-modal__body" onsubmit="return false">
                ${this.#field('modal-name', 'Name', item.companyName ?? '', { editable: true })}
                <div class="qatu-modal__field">
                    <label for="modal-type">Type</label>
                    <select id="modal-type" name="modal-type">
                        <option value="individual" ${isCompany ? '' : 'selected'}>Individual</option>
                        <option value="company" ${isCompany ? 'selected' : ''}>Company</option>
                    </select>
                </div>
                ${this.#field('modal-field', 'Business Field', item.businessField ?? '', { editable: true })}
                ${this.#field('modal-address', 'Address', v.address, { editable: true })}
                ${this.#field('modal-created', 'Created on', v.created)}
                ${this.#field('modal-status', 'Estate', v.status)}
                <div class="qatu-modal__actions">
                    <button class="qatu-admin__action qatu-admin__action--solid" type="button" data-modal-save>Save</button>
                    <button class="qatu-admin__action qatu-admin__action--solid" type="button" data-modal-close>Cancel</button>
                </div>
            </form>
        </div>`;
    }
    
    #openConfirm(action, id) {
        const item = this.#viewModel.findById(id);
        if (!item) return;

        const config = {
            approve: { title: 'Accept Seller', question: 'accept', status: 'accepted' },
            reject: { title: 'Reject Seller', question: 'reject', status: 'rejected' },
            delete: { title: 'Remove Seller', question: 'remove/deactivate' },
        }[action];
        const yesAttributes = action === 'delete'
            ? 'data-confirm-delete'
            : `data-confirm-yes data-request-id="${escapeHtml(id)}" data-status="${config.status}"`;

        const modal = this.#root.querySelector('[data-admin-modal]');
        modal.innerHTML = `
        <div class="qatu-modal__panel">
            <header class="qatu-modal__header">
                <h2 id="admin-modal-title">${config.title}</h2>
                <button class="qatu-modal__close" type="button" data-modal-close aria-label="Close">&times;</button>
            </header>
            <div class="qatu-modal__confirm">
                <span class="qatu-modal__warning" aria-hidden="true">&#9888;&#xFE0E;</span>
                <p>Are you sure you want to ${config.question} the seller?</p>
                <p class="qatu-modal__error" role="alert" data-modal-error hidden></p>
                <div class="qatu-modal__actions">
                    <button class="qatu-admin__action qatu-admin__action--solid" type="button" ${yesAttributes}>Yes</button>
                    <button class="qatu-admin__action qatu-admin__action--solid" type="button" data-modal-close>No</button>
                </div>
            </div>
        </div>`;
        modal.showModal();
    }

    async #confirm(button) {
        const { signal } = this.#events;
        const { requestId, status } = button.dataset;
        const modal = this.#root.querySelector('[data-admin-modal]');
        const buttons = modal.querySelectorAll('button');
        const error = modal.querySelector('[data-modal-error]');

        error.hidden = true;
        this.#processing = true;
        buttons.forEach(control => { control.disabled = true; });

        try {
            await this.#viewModel.updateStatus(requestId, status);
            if (signal.aborted) return;
            this.#closeModal();
            this.#render();
        } catch (e) {
            if (signal.aborted) return;
            error.textContent = getErrorMessage(e, 'Unable to process the request. Try again.');
            error.hidden = false;
            buttons.forEach(control => { control.disabled = false; });
        } finally {
            this.#processing = false;
        }
    }
}