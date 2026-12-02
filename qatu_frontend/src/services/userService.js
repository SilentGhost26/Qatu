import { apiRequest } from './api.service.js';

/** Registers the authenticated Firebase user in Qatu. */
export class UserService {
    /**
     * Creates or resumes a profile using the complete authenticated email as its username.
     * Uses the email local part as the name when the Firebase profile has no display name.
     * @param {{name?: string|null, email: string}} profile The name and authenticated email.
     * @returns {Promise<object>} The persisted Qatu user.
     * @throws {Error} If authentication, the request, or response parsing fails.
     */
    async register({ name, email }) {
        const username = email.trim();
        const response = await apiRequest('users/register', {
            method: 'POST',
            redirectOnForbidden: false,
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ name: name?.trim() || username.split('@')[0], username }),
        });

        return response.json();
    }
}
