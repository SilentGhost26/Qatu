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
        companyName: dto.companyName,
        businessField: dto.businessField,
        status: normalize(dto.status, STATUS_NAMES),
        createdOn: dto.createdOn,
        username: dto.username,
    };
}

export class AdminRequestService {
    async getAll() {
        const response = await apiRequest(`${BASE_PATH}/all`);
        return (await response.json()).map(toRequest);
    }

    async updateStatus(id, status) {
        const response = await apiRequest(`${BASE_PATH}/${encodeURIComponent(id)}`, {
            method: 'PATCH',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ status }),   
        });
        return toRequest(await response.json());
    }
}