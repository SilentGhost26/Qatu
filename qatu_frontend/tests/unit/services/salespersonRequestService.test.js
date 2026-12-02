import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createJsonResponse } from '../utils/services-mocks.js';

const { apiRequestMock } = vi.hoisted(() => ({ apiRequestMock: vi.fn() }));
vi.mock('../../../src/services/api.service.js', () => ({ apiRequest: apiRequestMock }));

import { SalespersonRequestService } from '../../../src/services/salespersonRequestService.js';

const responseRequest = {
    id: 'request-1',
    userId: 'user-1',
    sellerType: 'individual',
    address: '123 Main Street',
    companyName: null,
    businessField: null,
    status: 'pending',
    createdOn: '2026-11-25T19:55:40.910Z',
};

describe('SalespersonRequestService', () => {
    let service;

    beforeEach(() => {
        service = new SalespersonRequestService();
        apiRequestMock.mockReset();
    });

    it('getMine - receives authenticated requests - loads and normalizes the user list', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse([
            { ...responseRequest, sellerType: 0, status: 0 },
        ]));

        const requests = await service.getMine();

        expect(apiRequestMock).toHaveBeenCalledWith('salesperson-requests/mine');
        expect(requests[0]).toMatchObject({ sellerType: 'individual', status: 'pending' });
    });

    it('create - receives an individual request - omits company-only fields', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse(responseRequest));

        await service.create({
            sellerType: 'individual',
            address: ' 123 Main Street ',
            companyName: 'Must not be sent',
            businessField: 'Must not be sent',
        });

        expect(apiRequestMock).toHaveBeenCalledWith('salesperson-requests', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ sellerType: 'individual', address: '123 Main Street' }),
        });
    });

    it('create - receives a company request - includes the required company fields', async () => {
        apiRequestMock.mockResolvedValue(createJsonResponse({
            ...responseRequest,
            sellerType: 'company',
            companyName: 'Qatu Store',
            businessField: 'Retail',
        }));

        await service.create({
            sellerType: 'company',
            address: '123 Main Street',
            companyName: ' Qatu Store ',
            businessField: ' Retail ',
        });

        expect(JSON.parse(apiRequestMock.mock.calls[0][1].body)).toEqual({
            sellerType: 'company',
            address: '123 Main Street',
            companyName: 'Qatu Store',
            businessField: 'Retail',
        });
    });
});
