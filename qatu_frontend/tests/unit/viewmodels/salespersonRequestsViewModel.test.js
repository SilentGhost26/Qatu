import { beforeEach, describe, expect, it, vi } from 'vitest';
import { SalespersonRequestsViewModel } from '../../../src/viewmodels/salespersonRequestsViewModel.js';

const NOW = Date.parse('2026-11-25T12:00:00.000Z');

function createRequest(overrides = {}) {
    return {
        id: 'request-1',
        userId: 'user-1',
        sellerType: 'individual',
        address: '123 Main Street',
        companyName: null,
        businessField: null,
        status: 'rejected',
        createdOn: '2026-10-01T12:00:00.000Z',
        ...overrides,
    };
}

describe('SalespersonRequestsViewModel', () => {
    let service;

    beforeEach(() => {
        service = {
            getMine: vi.fn().mockResolvedValue([]),
            create: vi.fn().mockResolvedValue(createRequest({
                id: 'request-new',
                status: 'pending',
                createdOn: '2026-11-25T12:00:00.000Z',
            })),
        };
    });

    it('load - receives requests - sorts them from newest to oldest', async () => {
        service.getMine.mockResolvedValue([
            createRequest({ id: 'old', createdOn: '2026-09-01T12:00:00.000Z' }),
            createRequest({ id: 'new', createdOn: '2026-10-01T12:00:00.000Z' }),
        ]);
        const viewModel = new SalespersonRequestsViewModel(service, { now: () => NOW });

        await viewModel.load();

        expect(viewModel.requests.map(request => request.id)).toEqual(['new', 'old']);
    });

    it('canCreate - has a pending request - blocks another request', async () => {
        service.getMine.mockResolvedValue([createRequest({ status: 'pending' })]);
        const viewModel = new SalespersonRequestsViewModel(service, { now: () => NOW });
        await viewModel.load();

        expect(viewModel.canCreate).toBe(false);
        expect(viewModel.creationBlockedMessage).toContain('pending');
    });

    it('canCreate - last request is less than 30 days old - reports the cooldown', async () => {
        service.getMine.mockResolvedValue([
            createRequest({ createdOn: '2026-11-10T12:00:00.000Z' }),
        ]);
        const viewModel = new SalespersonRequestsViewModel(service, { now: () => NOW });
        await viewModel.load();

        expect(viewModel.canCreate).toBe(false);
        expect(viewModel.creationBlockedMessage).toContain('30 days');
    });

    it('canCreate - current user is a salesperson - blocks creation regardless of history', async () => {
        const viewModel = new SalespersonRequestsViewModel(service, {
            isSalesperson: true,
            now: () => NOW,
        });
        await viewModel.load();

        expect(viewModel.canCreate).toBe(false);
        expect(viewModel.creationBlockedMessage).toBe('You are already a salesperson.');
    });

    it('isSalesperson - request was accepted before the role token refreshed - blocks creation', async () => {
        service.getMine.mockResolvedValue([createRequest({ status: 'accepted' })]);
        const viewModel = new SalespersonRequestsViewModel(service, { now: () => NOW });

        await viewModel.load();

        expect(viewModel.isSalesperson).toBe(true);
        expect(viewModel.canCreate).toBe(false);
    });

    it('create - receives valid company data - delegates and immediately updates the list', async () => {
        const viewModel = new SalespersonRequestsViewModel(service, { now: () => NOW });
        await viewModel.load();

        await viewModel.create({
            sellerType: 'company',
            address: '123 Main Street',
            companyName: 'Qatu Store',
            businessField: 'Retail',
        });

        expect(service.create).toHaveBeenCalledWith({
            sellerType: 'company',
            address: '123 Main Street',
            companyName: 'Qatu Store',
            businessField: 'Retail',
        });
        expect(viewModel.requests[0]).toMatchObject({ id: 'request-new', status: 'pending' });
        expect(viewModel.canCreate).toBe(false);
    });

    it('create - receives an incomplete company request - rejects before calling the service', async () => {
        const viewModel = new SalespersonRequestsViewModel(service, { now: () => NOW });
        await viewModel.load();

        await expect(viewModel.create({
            sellerType: 'company',
            address: '123 Main Street',
            companyName: '',
            businessField: 'Retail',
        })).rejects.toMatchObject({ status: 400, message: 'Company name is required for companies.' });
        expect(service.create).not.toHaveBeenCalled();
    });
});
