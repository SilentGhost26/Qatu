import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
    auth: { authStateReady: vi.fn(), currentUser: null },
    createUser: vi.fn(), signIn: vi.fn(), updateProfile: vi.fn(), signOut: vi.fn(), onIdTokenChanged: vi.fn(),
}));
vi.mock('firebase/auth', () => ({
    createUserWithEmailAndPassword: mocks.createUser,
    signInWithEmailAndPassword: mocks.signIn,
    updateProfile: mocks.updateProfile,
    signOut: mocks.signOut,
    onIdTokenChanged: mocks.onIdTokenChanged,
}));
vi.mock('../../../src/services/firebase.js', () => ({ auth: mocks.auth }));

import { getIdToken, getSession, login, logout, observeAuthState, register } from '../../../src/services/auth.service.js';

describe('auth.service', () => {
    beforeEach(() => {
        mocks.auth.currentUser = null;
        mocks.auth.authStateReady.mockResolvedValue(undefined);
    });

    it('register - receives valid credentials - creates user and updates display name', async () => {
        const user = { uid: 'user-1' };
        mocks.createUser.mockResolvedValue({ user });

        await expect(register('Luis', 'luis@example.com', 'secret1')).resolves.toBe(user);
        expect(mocks.updateProfile).toHaveBeenCalledWith(user, { displayName: 'Luis' });
    });

    it('login - receives valid credentials - returns the authenticated user', async () => {
        const user = { uid: 'user-1' };
        mocks.signIn.mockResolvedValue({ user });

        await expect(login('luis@example.com', 'secret1')).resolves.toBe(user);
    });

    it('logout - runs with an active session - delegates to Firebase', async () => {
        mocks.signOut.mockResolvedValue(undefined);

        await logout();

        expect(mocks.signOut).toHaveBeenCalledWith(mocks.auth);
    });

    it('getIdToken - runs with an authenticated user - returns the token', async () => {
        mocks.auth.currentUser = { getIdToken: vi.fn().mockResolvedValue('token') };

        await expect(getIdToken()).resolves.toBe('token');
    });

    it('getSession - receives a string role claim - maps the role into a list', async () => {
        const user = { getIdTokenResult: vi.fn().mockResolvedValue({ claims: { role: 'Customer' } }) };
        mocks.auth.currentUser = user;

        await expect(getSession()).resolves.toEqual({ user, roles: ['Customer'] });
    });

    it('observeAuthState - receives observer callbacks - returns the Firebase unsubscribe function', () => {
        const unsubscribe = vi.fn();
        const callback = vi.fn();
        const onError = vi.fn();
        mocks.onIdTokenChanged.mockReturnValue(unsubscribe);

        expect(observeAuthState(callback, onError)).toBe(unsubscribe);
        expect(mocks.onIdTokenChanged).toHaveBeenCalledWith(mocks.auth, callback, onError);
    });

    it('getIdToken - runs without an authenticated user - rejects with an authentication error', async () => {
        await expect(getIdToken()).rejects.toThrow('You must be logged in');
    });

    it('register - Firebase rejects user creation - propagates the error without updating the profile', async () => {
        const error = new Error('Email invalid');
        mocks.createUser.mockRejectedValue(error);

        await expect(register('Luis', 'invalid', 'secret1')).rejects.toBe(error);
        expect(mocks.updateProfile).not.toHaveBeenCalled();
    });

    it('getSession - runs without a user - returns the empty session boundary state', async () => {
        await expect(getSession()).resolves.toEqual({ user: null, roles: [] });
    });

    it('getSession - receives mixed role claims - keeps only string roles', async () => {
        const user = { getIdTokenResult: vi.fn().mockResolvedValue({ claims: { role: ['Customer', 3, null] } }) };
        mocks.auth.currentUser = user;

        await expect(getSession()).resolves.toEqual({ user, roles: ['Customer'] });
    });
});
