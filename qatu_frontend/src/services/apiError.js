export class ApiError extends Error {
    constructor(message, status) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
    }
}

export function getErrorMessage(error, fallback) {
    return error instanceof ApiError ? error.message : fallback;
}