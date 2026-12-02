import { describe, expect, it } from 'vitest';
import { ApiError, getErrorMessage } from '../../../src/services/apiError.js';

describe('ApiError', () => {
    it('constructor - receives message and status - creates a typed API error', () => {
        const error = new ApiError('Not found', 404);

        expect(error).toBeInstanceOf(Error);
        expect(error).toMatchObject({ name: 'ApiError', message: 'Not found', status: 404 });
    });

    it('getErrorMessage - receives an ApiError - returns the service message', () => {
        const error = new ApiError('Conflict', 409);

        expect(getErrorMessage(error, 'Fallback')).toBe('Conflict');
    });

    it('getErrorMessage - receives an unknown error - returns the fallback message', () => {
        expect(getErrorMessage(new Error('Internal'), 'Fallback')).toBe('Fallback');
    });
});
