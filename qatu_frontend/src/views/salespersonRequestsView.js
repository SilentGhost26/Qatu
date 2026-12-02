import '../styles/salespersonRequests.css';
import { getErrorMessage } from '../services/apiError.js';
import { ROUTES } from '../routes/routes.js';

function escapeHtml(value) {
    return String(value ?? '').replace(/[&<>"']/g, character => ({
        '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;',
    })[character]);
}

function capitalize(value) {
    const text = String(value ?? '');
    return text ? text.charAt(0).toUpperCase() + text.slice(1) : '-';
}

const STATE_ICON = `
<svg class="qatu-salesperson-requests__state-icon" viewBox="0 0 64 40" fill="none" stroke="currentColor" stroke-width="4" stroke-linecap="round" aria-hidden="true">
    <path d="M4 3v34M60 3v34"/>
    <path d="M14 26l5-12M26 26l5-12M38 26l5-12M50 26l5-12"/>
</svg>`;

/** Renders the authenticated user's salesperson request history and creation form. */
export class SalespersonRequestsView {
    #root;
    #viewModel;
    #notify;
    #events;
    #submitting = false;
    #loaded = false;

    /**
     * @param {HTMLElement} root Page container.
     * @param {import('../viewmodels/salespersonRequestsViewModel.js').SalespersonRequestsViewModel} viewModel
     * @param {(message: string) => void} notify Success notification handler.
     */
    constructor(root, viewModel, notify) {
        if (!(root instanceof HTMLElement)) {
            throw new TypeError('SalespersonRequestsView requires a valid HTML mount element.');
        }
        this.#root = root;
        this.#viewModel = viewModel;
        this.#notify = notify;
    }

    async mount() {
        this.#events?.abort();
        this.#events = new AbortController();
        const { signal } = this.#events;

        this.#root.innerHTML = `
        <main class="qatu-salesperson-requests" aria-busy="true">
            <a class="qatu-salesperson-requests__back" href="${ROUTES.account}" data-route="${ROUTES.account}" aria-label="Back to profile">
                <span aria-hidden="true">&larr;</span> Profile
            </a>

            <header class="qatu-salesperson-requests__header">
                <div>
                    <p class="qatu-salesperson-requests__eyebrow">Qatu</p>
                    <h1>Salesperson requests</h1>
                    <p>Review your requests to become a salesperson.</p>
                </div>
                <button class="qatu-salesperson-requests__button" type="button" data-create-request disabled hidden>Create request</button>
            </header>

            <p class="qatu-salesperson-requests__notice" role="status" data-salesperson-notice hidden>You are already a salesperson.</p>
            <p class="qatu-salesperson-requests__hint" role="status" data-create-hint hidden></p>
            <p class="qatu-salesperson-requests__loading" role="status" data-requests-loading>Loading requests...</p>

            <section aria-live="polite" data-requests-content hidden>
                <div class="qatu-salesperson-requests__table-wrap" data-requests-table hidden>
                    <table class="qatu-salesperson-requests__table">
                        <thead>
                            <tr>
                                <th scope="col">Type</th>
                                <th scope="col">Company</th>
                                <th scope="col">Business field</th>
                                <th scope="col">Address</th>
                                <th scope="col">Status</th>
                                <th scope="col">Created on</th>
                            </tr>
                        </thead>
                        <tbody data-requests-body></tbody>
                    </table>
                </div>

                <div class="qatu-salesperson-requests__state" data-requests-empty hidden>
                    ${STATE_ICON}
                    <h2>No requests have been created</h2>
                    <p>Your salesperson requests will appear here.</p>
                </div>

                <div class="qatu-salesperson-requests__state" role="alert" data-requests-error hidden>
                    ${STATE_ICON}
                    <h2>Unable to load requests</h2>
                    <p data-requests-error-message>Please try again later.</p>
                    <button class="qatu-salesperson-requests__button" type="button" data-requests-retry>Reload</button>
                </div>
            </section>

            <dialog class="qatu-salesperson-modal" aria-labelledby="salesperson-modal-title" data-request-modal>
                <div class="qatu-salesperson-modal__panel">
                    <header class="qatu-salesperson-modal__header">
                        <h2 id="salesperson-modal-title">Create salesperson request</h2>
                        <button class="qatu-salesperson-modal__close" type="button" data-modal-close aria-label="Close">&times;</button>
                    </header>
                    <form class="qatu-salesperson-modal__body" data-request-form>
                        <div class="qatu-salesperson-modal__field">
                            <label for="request-seller-type">Seller type</label>
                            <select id="request-seller-type" name="sellerType" required data-seller-type>
                                <option value="individual">Individual</option>
                                <option value="company">Company</option>
                            </select>
                        </div>
                        <div class="qatu-salesperson-modal__field">
                            <label for="request-address">Address</label>
                            <input id="request-address" name="address" type="text" autocomplete="street-address" maxlength="250" required>
                        </div>
                        <div data-company-fields hidden>
                            <div class="qatu-salesperson-modal__field">
                                <label for="request-company-name">Company name</label>
                                <input id="request-company-name" name="companyName" type="text" autocomplete="organization" maxlength="150">
                            </div>
                            <div class="qatu-salesperson-modal__field">
                                <label for="request-business-field">Business field</label>
                                <input id="request-business-field" name="businessField" type="text" maxlength="150">
                            </div>
                        </div>
                        <p class="qatu-salesperson-modal__error" role="alert" data-modal-error hidden></p>
                        <div class="qatu-salesperson-modal__actions">
                            <button class="qatu-salesperson-requests__button" type="submit" data-modal-submit>Create request</button>
                            <button class="qatu-salesperson-requests__button qatu-salesperson-requests__button--secondary" type="button" data-modal-close>Cancel</button>
                        </div>
                    </form>
                </div>
            </dialog>
        </main>`;

        this.#root.addEventListener('click', event => this.#handleClick(event), { signal });
        this.#root.querySelector('[data-seller-type]').addEventListener(
            'change', () => this.#syncCompanyFields(), { signal });
        this.#root.querySelector('[data-request-form]').addEventListener(
            'submit', event => this.#submit(event), { signal });
        this.#root.querySelector('[data-request-modal]').addEventListener('cancel', event => {
            if (this.#submitting) event.preventDefault();
        }, { signal });

        this.#renderRoleState();
        await this.#load();
    }

    destroy() {
        this.#events?.abort();
        this.#root.replaceChildren();
    }

    async #load() {
        const { signal } = this.#events;
        const loading = this.#root.querySelector('[data-requests-loading]');
        const content = this.#root.querySelector('[data-requests-content]');

        loading.hidden = false;
        content.hidden = true;
        this.#loaded = false;
        this.#renderCreationState();
        this.#setBusy(true);

        try {
            await this.#viewModel.load();
            if (signal.aborted) return;
            this.#loaded = true;
            this.#renderList();
        } catch (error) {
            if (signal.aborted) return;
            this.#showLoadError(error);
        } finally {
            if (!signal.aborted) {
                loading.hidden = true;
                content.hidden = false;
                this.#setBusy(false);
                this.#renderCreationState();
            }
        }
    }

    #handleClick(event) {
        if (!(event.target instanceof Element)) return;

        if (event.target.matches('[data-request-modal]') && !this.#submitting) {
            this.#closeModal();
            return;
        }

        const target = event.target.closest(
            '[data-create-request], [data-modal-close], [data-requests-retry]',
        );
        if (!target) return;

        if ('createRequest' in target.dataset && !target.disabled) {
            this.#openModal();
        } else if ('modalClose' in target.dataset && !this.#submitting) {
            this.#closeModal();
        } else if ('requestsRetry' in target.dataset) {
            this.#load();
        }
    }

    #renderRoleState() {
        this.#root.querySelector('[data-salesperson-notice]').hidden = !this.#viewModel.isSalesperson;
        this.#root.querySelector('[data-create-request]').hidden = this.#viewModel.isSalesperson;
    }

    #renderCreationState() {
        this.#renderRoleState();
        if (this.#viewModel.isSalesperson) return;

        const button = this.#root.querySelector('[data-create-request]');
        const hint = this.#root.querySelector('[data-create-hint]');
        button.disabled = !this.#loaded || !this.#viewModel.canCreate;
        hint.textContent = this.#viewModel.creationBlockedMessage;
        hint.hidden = !this.#loaded || !this.#viewModel.creationBlockedMessage;
    }

    #renderList() {
        const requests = this.#viewModel.requests;
        this.#root.querySelector('[data-requests-body]').innerHTML = requests
            .map(request => this.#row(request))
            .join('');
        this.#setListState(requests.length ? 'table' : 'empty');
    }

    #row(request) {
        const date = new Date(request.createdOn);
        const createdOn = Number.isNaN(date.valueOf()) ? '-' : date.toLocaleDateString('en-GB');
        return `
        <tr>
            <td>${escapeHtml(capitalize(request.sellerType))}</td>
            <td>${escapeHtml(request.companyName || '-')}</td>
            <td>${escapeHtml(request.businessField || '-')}</td>
            <td>${escapeHtml(request.address)}</td>
            <td><span class="qatu-salesperson-requests__status qatu-salesperson-requests__status--${escapeHtml(request.status)}">${escapeHtml(capitalize(request.status))}</span></td>
            <td>${escapeHtml(createdOn)}</td>
        </tr>`;
    }

    #showLoadError(error) {
        this.#root.querySelector('[data-requests-error-message]').textContent =
            getErrorMessage(error, 'Please try again later.');
        this.#setListState('error');
    }

    #setListState(state) {
        this.#root.querySelector('[data-requests-table]').hidden = state !== 'table';
        this.#root.querySelector('[data-requests-empty]').hidden = state !== 'empty';
        this.#root.querySelector('[data-requests-error]').hidden = state !== 'error';
    }

    #openModal() {
        const form = this.#root.querySelector('[data-request-form]');
        form.reset();
        this.#root.querySelector('[data-modal-error]').hidden = true;
        this.#syncCompanyFields();
        this.#root.querySelector('[data-request-modal]').showModal();
    }

    #closeModal() {
        this.#root.querySelector('[data-request-modal]')?.close();
    }

    #syncCompanyFields() {
        const isCompany = this.#root.querySelector('[data-seller-type]').value === 'company';
        const companyFields = this.#root.querySelector('[data-company-fields]');
        companyFields.hidden = !isCompany;
        companyFields.querySelectorAll('input').forEach(input => {
            input.required = isCompany;
            if (!isCompany) input.value = '';
        });
    }

    async #submit(event) {
        event.preventDefault();
        if (this.#submitting) return;

        const { signal } = this.#events;
        const form = event.currentTarget;
        const formData = new FormData(form);
        const values = {
            sellerType: formData.get('sellerType'),
            address: formData.get('address'),
        };
        if (values.sellerType === 'company') {
            values.companyName = formData.get('companyName');
            values.businessField = formData.get('businessField');
        }

        const errorElement = this.#root.querySelector('[data-modal-error]');
        const controls = form.querySelectorAll('button, input, select');
        errorElement.hidden = true;
        this.#submitting = true;
        controls.forEach(control => { control.disabled = true; });

        try {
            await this.#viewModel.create(values);
            if (signal.aborted) return;
            this.#closeModal();
            this.#renderList();
            this.#renderCreationState();
            this.#notify('Salesperson request created.');
        } catch (error) {
            if (signal.aborted) return;
            errorElement.textContent = getErrorMessage(
                error,
                'Unable to create the request. Please try again.',
            );
            errorElement.hidden = false;
        } finally {
            this.#submitting = false;
            if (!signal.aborted) controls.forEach(control => { control.disabled = false; });
        }
    }

    #setBusy(busy) {
        this.#root.querySelector('.qatu-salesperson-requests')
            .setAttribute('aria-busy', String(busy));
    }
}
