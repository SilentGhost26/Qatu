import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../src/services/apiError.js';
import { SalespersonRequestsView } from '../../src/views/salespersonRequestsView.js';

function createViewModel(overrides = {}) {
    return {
        requests: [],
        isSalesperson: false,
        canCreate: true,
        creationBlockedMessage: '',
        load: vi.fn().mockResolvedValue(undefined),
        create: vi.fn().mockResolvedValue(undefined),
        ...overrides,
    };
}

describe('SalespersonRequestsView', () => {
    beforeEach(() => {
        HTMLDialogElement.prototype.showModal = function showModal() {
            this.open = true;
        };
        HTMLDialogElement.prototype.close = function close() {
            this.open = false;
        };
    });

    afterEach(() => {
        delete HTMLDialogElement.prototype.showModal;
        delete HTMLDialogElement.prototype.close;
    });

    it('creation form - changes seller type - shows and requires company-only fields', async () => {
        const root = document.createElement('div');
        const viewModel = createViewModel();
        const view = new SalespersonRequestsView(root, viewModel, vi.fn());
        await view.mount();

        root.querySelector('[data-create-request]').click();
        const companyFields = root.querySelector('[data-company-fields]');
        const sellerType = root.querySelector('[data-seller-type]');
        expect(companyFields.hidden).toBe(true);

        sellerType.value = 'company';
        sellerType.dispatchEvent(new Event('change'));

        expect(companyFields.hidden).toBe(false);
        expect(root.querySelector('[name="companyName"]').required).toBe(true);
        expect(root.querySelector('[name="businessField"]').required).toBe(true);
    });

    it('load - backend fails - renders the detailed error and keeps creation disabled', async () => {
        const root = document.createElement('div');
        const viewModel = createViewModel({
            load: vi.fn().mockRejectedValue(new ApiError('Request service unavailable.', 503)),
        });
        const view = new SalespersonRequestsView(root, viewModel, vi.fn());

        await view.mount();

        expect(root.querySelector('[data-requests-error]').hidden).toBe(false);
        expect(root.querySelector('[data-requests-error-message]').textContent)
            .toBe('Request service unavailable.');
        expect(root.querySelector('[data-create-request]').disabled).toBe(true);
    });

    it('salesperson role - loads request history - shows the role notice and no create button', async () => {
        const root = document.createElement('div');
        const viewModel = createViewModel({ isSalesperson: true, canCreate: false });
        const view = new SalespersonRequestsView(root, viewModel, vi.fn());

        await view.mount();

        expect(root.querySelector('[data-salesperson-notice]').hidden).toBe(false);
        expect(root.querySelector('[data-create-request]').hidden).toBe(true);
    });
});
