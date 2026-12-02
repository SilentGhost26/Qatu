import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../../src/services/apiError.js';
import { createJsonResponse } from '../utils/services-mocks.js';

const { getIdTokenMock } = vi.hoisted(() => ({ getIdTokenMock: vi.fn() }));
vi.mock('../../../src/services/auth.service.js', () => ({ getIdToken: getIdTokenMock }));

import { apiRequest, setForbiddenHandler } from '../../../src/services/api.service.js';

describe('api.service', () => {
    beforeEach(() => {
        getIdTokenMock.mockResolvedValue('token-1');
        vi.stubGlobal('fetch', vi.fn());
        setForbiddenHandler(null);
    });

    it('apiRequest - receives a successful authenticated response - sends bearer token and returns response', async () => {
        const response = createJsonResponse({ ok: true });
        fetch.mockResolvedValue(response);

        const result = await apiRequest('/products', { method: 'GET', headers: { Accept: 'application/json' } });

        expect(result).toBe(response);
        const [url, options] = fetch.mock.calls[0];
        expect(url).toBe('https://api.qatu.test/products');
        expect(options.headers.get('Authorization')).toBe('Bearer token-1');
        expect(options.headers.get('Accept')).toBe('application/json');
    });

    it('apiRequest - receives a public request - skips token and returns response', async () => {
        fetch.mockResolvedValue(createJsonResponse([]));

        await apiRequest('products', { authenticated: false });

        expect(getIdTokenMock).not.toHaveBeenCalled();
    });

    it('apiRequest - cannot obtain the authentication token - maps failure to unauthorized ApiError', async () => {
        getIdTokenMock.mockRejectedValue(new Error('Expired'));

        await expect(apiRequest('carts')).rejects.toMatchObject({
            name: 'ApiError', status: 401, message: 'User authentication is required.',
        });
        expect(fetch).not.toHaveBeenCalled();
    });

    it('apiRequest - receives a 401 response - returns a session ApiError', async () => {
        fetch.mockResolvedValue(createJsonResponse({}, { ok: false, status: 401 }));

        await expect(apiRequest('carts')).rejects.toEqual(
            new ApiError('Invalid or expired session. Please sign in again.', 401),
        );
    });

    it('apiRequest - receives an unauthorized backend message - preserves the real response', async () => {
        fetch.mockResolvedValue(createJsonResponse(
            { message: 'Authentication token is invalid' },
            { ok: false, status: 401 },
        ));

        await expect(apiRequest('salesperson-requests/mine')).rejects.toMatchObject({
            status: 401, message: 'Authentication token is invalid',
        });
    });

    it('apiRequest - receives a 403 response - invokes handler and returns permission ApiError', async () => {
        const handler = vi.fn().mockResolvedValue(undefined);
        setForbiddenHandler(handler);
        fetch.mockResolvedValue(createJsonResponse({}, { ok: false, status: 403 }));

        await expect(apiRequest('orders')).rejects.toMatchObject({ status: 403 });
        expect(handler).toHaveBeenCalledOnce();
    });

    it('apiRequest - receives a backend validation error - exposes the first validation message', async () => {
        fetch.mockResolvedValue(createJsonResponse(
            { errors: { quantity: ['Quantity is invalid'] } },
            { ok: false, status: 422 },
        ));

        await expect(apiRequest('carts/items')).rejects.toMatchObject({
            status: 422, message: 'Quantity is invalid',
        });
    });

    it('apiRequest - receives an unreadable error body - returns the status fallback', async () => {
        fetch.mockResolvedValue({
            ok: false, status: 500, json: vi.fn().mockRejectedValue(new SyntaxError('Invalid JSON')),
        });

        await expect(apiRequest('products')).rejects.toMatchObject({
            status: 500, message: 'Server error: 500',
        });
    });

    it('apiRequest - receives an empty path - rejects before authentication', async () => {
        await expect(apiRequest('  ')).rejects.toThrow(TypeError);
        expect(getIdTokenMock).not.toHaveBeenCalled();
    });
});
