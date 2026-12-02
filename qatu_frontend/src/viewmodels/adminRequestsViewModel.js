import { ApiError } from '../services/apiError.js';

const REQUESTS_STEP = 5;
const SELLERS_STEP = 5;

/**
 * Prepares salesperson requests (pending) and current sellers (accepted)
 * for the admin view. "See more" is resolved client-side over the full list.
 */
export class AdminRequestsViewModel {
    #service;
    #isAdmin;
    #requests = [];
    #requestsLimit = REQUESTS_STEP;
    #sellersLimit = SELLERS_STEP;

    /**
     * @param {import('../services/adminRequestService.js').AdminRequestService} service
     * @param {() => Promise<boolean>} isAdmin Checks the current user's role.
     */
    constructor(service, isAdmin) {
        this.#service = service;
        this.#isAdmin = isAdmin;
    }

    get #pending() {
        return this.#requests.filter(r => r.status === 'pending');
    }

    get #accepted() {
        return this.#requests.filter(r => r.status === 'accepted');
    }

    get pendingRequests() {
        return this.#pending.slice(0, this.#requestsLimit);
    }

    get currentSellers() {
        return this.#accepted.slice(0, this.#sellersLimit);
    }

    get hasMoreRequests() {
        return this.#pending.length > this.#requestsLimit;
    }

    get hasMoreSellers() {
        return this.#accepted.length > this.#sellersLimit;
    }

    /**
     * Loads all requests from the backend.
     * @throws {ApiError} If the user is not an admin or the request fails.
     */
    async load() {
        if (!(await this.#isAdmin())) {
            throw new ApiError('You do not have permission to access this resource.', 403);
        }
        const requests = await this.#service.getAll();
        this.#requests = requests.sort((a, b) => new Date(b.createdOn) - new Date(a.createdOn));
    }

    showMoreRequests() {
        this.#requestsLimit += REQUESTS_STEP;
    }

    showMoreSellers() {
        this.#sellersLimit += SELLERS_STEP;
    }

    /**
     * Finds a loaded request by id.
     * @param {string} id Request identifier.
     * @returns {object | undefined} The matching request, if loaded.
     */
    findById(id) {
        return this.#requests.find(request => request.id === id);
    }

    /**
     * Sends a new status for a pending request and stores the backend result.
     * @param {string} id Request identifier.
     * @param {'accepted' | 'rejected'} status New status.
     * @throws {ApiError} If the request is no longer pending or the backend fails.
     */
    async updateStatus(id, status) {
        const current = this.findById(id);
        if (!current || current.status !== 'pending') {
            throw new ApiError('This request was already processed.', 409);
        }
        const updated = await this.#service.updateStatus(id, status);
        this.#requests = this.#requests.map(request => request.id === id ? updated : request);
    }
}