import { apiRequest } from './api.service.js';

const BASE_PATH = 'salesperson-requests';
const STATUS_NAMES = ['pending', 'accepted', 'rejected'];
const SELLER_TYPES = ['individual', 'company'];

function normalize(value, names) {
    return typeof value === 'number' ? names[value] : String(value).toLowerCase();
}

function toRequest(dto) {
    return {
        id: dto.id,
        userId: dto.userId,
        sellerType: normalize(dto.sellerType, SELLER_TYPES),
        address: dto.address,
        companyName: dto.companyName ?? null,
        businessField: dto.businessField ?? null,
        status: normalize(dto.status, STATUS_NAMES),
        createdOn: dto.createdOn,
    };
}

/** Provides the authenticated user's salesperson request operations. */
export class SalespersonRequestService {
    /**
     * Loads the requests linked to the authenticated user.
     * @returns {Promise<object[]>} Normalized requests.
     */
    async getMine() {
        const response = await apiRequest(`${BASE_PATH}/mine`);
        const body = await response.json();
        return Array.isArray(body) ? body.map(toRequest) : [];
    }

    /**
     * Creates a request for the authenticated user. Individual requests omit
     * company-only fields so that the payload follows the backend contract.
     * @param {{sellerType: 'individual'|'company', address: string, companyName?: string, businessField?: string}} values
     * @returns {Promise<object>} The newly created request.
     */
    async create(values) {
        const payload = {
            sellerType: values.sellerType,
            address: values.address.trim(),
        };

        if (values.sellerType === 'company') {
            payload.companyName = values.companyName.trim();
            payload.businessField = values.businessField.trim();
        }

        const response = await apiRequest(BASE_PATH, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload),
        });

        return toRequest(await response.json());
    }
}
