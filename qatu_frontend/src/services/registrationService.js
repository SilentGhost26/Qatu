import { register, login, logout, runAuthFlow } from './auth.service.js';

/** Coordinates Firebase authentication and Qatu profile registration. */
export class RegistrationService {
    #userService;
    /**
     * @param {import('./userService.js').UserService} userService The shared profile service.
     */
    constructor(userService) {
        this.#userService = userService;
    }

    /**
     * Creates or recovers an account before making its refreshed session available to routes.
     * @param {string} name The user's name.
     * @param {string} email The account email.
     * @param {string} password The Firebase account password.
     * @returns {Promise<import('firebase/auth').User>} The registered Firebase user.
     * @throws {Error} If identity creation, profile registration, or token refresh fails.
     */
    register(name, email, password) {
        return runAuthFlow(this.#authenticate.bind(this), this.#createOrRecover.bind(this), name, email, password);
    }

    /**
     * Signs in and completes the Qatu profile before publishing the refreshed session.
     * @param {string} email The account email.
     * @param {string} password The Firebase account password.
     * @returns {Promise<import('firebase/auth').User>} The authenticated Firebase user.
     * @throws {Error} If authentication, profile registration, or token refresh fails.
     */
    login(email, password) {
        return runAuthFlow(this.#authenticate.bind(this), login, email, password);
    }

    async #createOrRecover(name, email, password) {
        try {
            return await register(name, email, password);
        } catch (error) {
            if (error?.code !== 'auth/email-already-in-use') throw error;
            return login(email, password);
        }
    }

    async #authenticate(operation, ...args) {
        try {
            const user = await operation(...args);
            await this.#userService.register({ name: user.displayName, email: user.email });
            await user.getIdToken(true);
            return user;
        } catch (error) {
            try {
                await logout();
            } finally {
                throw error;
            }
        }
    }
}
