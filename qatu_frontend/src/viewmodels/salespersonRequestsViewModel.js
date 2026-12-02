import { ApiError } from '../services/apiError.js';

const COOLDOWN_DAYS = 30;
const DAY_IN_MILLISECONDS = 24 * 60 * 60 * 1000;

/** Coordinates the current user's salesperson request list and creation rules. */
export class SalespersonRequestsViewModel {
    #service;
    #isSalesperson;
    #now;
    #requests = [];

    /**
     * @param {import('../services/salespersonRequestService.js').SalespersonRequestService} service
     * @param {{isSalesperson?: boolean, now?: () => number}} [options]
     */
    constructor(service, { isSalesperson = false, now = Date.now } = {}) {
        this.#service = service;
        this.#isSalesperson = isSalesperson;
        this.#now = now;
    }

    get requests() {
        return this.#requests.map(request => ({ ...request }));
    }

    get isSalesperson() {
        // An accepted request also protects users whose refreshed role claim has
        // not reached the current Firebase session yet.
        return this.#isSalesperson || this.#requests.some(request => request.status === 'accepted');
    }

    get hasPendingRequest() {
        return this.#requests.some(request => request.status === 'pending');
    }

    get cooldownEndsAt() {
        const newestTimestamp = Math.max(
            ...this.#requests
                .map(request => Date.parse(request.createdOn))
                .filter(Number.isFinite),
            Number.NEGATIVE_INFINITY,
        );

        if (!Number.isFinite(newestTimestamp)) return null;
        const cooldownEnd = newestTimestamp + COOLDOWN_DAYS * DAY_IN_MILLISECONDS;
        return cooldownEnd > this.#now() ? new Date(cooldownEnd) : null;
    }

    get canCreate() {
        return !this.isSalesperson && !this.hasPendingRequest && !this.cooldownEndsAt;
    }

    get creationBlockedMessage() {
        if (this.isSalesperson) return 'You are already a salesperson.';
        if (this.hasPendingRequest) return 'You already have a pending salesperson request.';

        const cooldownEnd = this.cooldownEndsAt;
        if (!cooldownEnd) return '';

        return `You can only create one request every 30 days. You can submit another request on ${cooldownEnd.toLocaleDateString('en-GB')}.`;
    }

    /** Loads and orders the authenticated user's requests from newest to oldest. */
    async load() {
        const requests = await this.#service.getMine();
        this.#requests = requests.sort((left, right) =>
            new Date(right.createdOn) - new Date(left.createdOn));
    }

    /**
     * Validates and creates a request, then immediately adds the backend result
     * to the visible list.
     * @param {{sellerType: string, address: string, companyName?: string, businessField?: string}} values
     */
    async create(values) {
        if (!this.canCreate) {
            throw new ApiError(this.creationBlockedMessage, 409);
        }

        const sellerType = values.sellerType;
        const address = values.address?.trim();
        if (!['individual', 'company'].includes(sellerType)) {
            throw new ApiError('Choose a valid seller type.', 400);
        }
        if (!address) {
            throw new ApiError('Address is required.', 400);
        }
        if (sellerType === 'company' && !values.companyName?.trim()) {
            throw new ApiError('Company name is required for companies.', 400);
        }
        if (sellerType === 'company' && !values.businessField?.trim()) {
            throw new ApiError('Business field is required for companies.', 400);
        }

        const created = await this.#service.create({ ...values, address });
        this.#requests = [created, ...this.#requests]
            .sort((left, right) => new Date(right.createdOn) - new Date(left.createdOn));
    }
}
