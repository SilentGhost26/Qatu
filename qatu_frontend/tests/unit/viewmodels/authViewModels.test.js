import { beforeEach, describe, expect, it, vi } from 'vitest';

const authMocks = vi.hoisted(() => ({ login: vi.fn(), register: vi.fn(), logout: vi.fn() }));
vi.mock('../../../src/services/auth.service.js', () => authMocks);

import { createHomeViewModel } from '../../../src/viewmodels/HomeViewModel.js';
import { createLoginViewModel } from '../../../src/viewmodels/LoginViewModel.js';
import { createRegisterViewModel } from '../../../src/viewmodels/RegisterViewModel.js';

describe('authentication viewmodels', () => {
    beforeEach(() => {
        authMocks.login.mockResolvedValue({ uid: 'user-1' });
        authMocks.register.mockResolvedValue({ uid: 'user-1' });
        authMocks.logout.mockResolvedValue(undefined);
    });

    it('LoginViewModel.submit - receives credentials - communicates with the service and clears pending', async () => {
        const viewModel = createLoginViewModel(authMocks);

        await viewModel.submit('luis@example.com', 'secret1');

        expect(authMocks.login).toHaveBeenCalledWith('luis@example.com', 'secret1');
        expect(viewModel.getState()).toMatchObject({ pending: false, errorMessage: '' });
    });

    it('RegisterViewModel.submit - receives matching passwords - communicates with the service', async () => {
        const viewModel = createRegisterViewModel(authMocks);

        await viewModel.submit('Luis', 'luis@example.com', 'secret1', 'secret1');

        expect(authMocks.register).toHaveBeenCalledWith('Luis', 'luis@example.com', 'secret1');
        expect(viewModel.getState().pending).toBe(false);
    });

    it('HomeViewModel.setUser - receives a user - stores the user and notifies an independent state copy', () => {
        const viewModel = createHomeViewModel();
        const listener = vi.fn();
        viewModel.subscribe(listener);
        const user = { email: 'luis@example.com' };

        viewModel.setUser(user);

        expect(listener).toHaveBeenCalledWith({ user, roles: [], pending: false, errorMessage: '' });
    });

    it('HomeViewModel.signOut - runs with an active session - delegates and restores pending state', async () => {
        const viewModel = createHomeViewModel();

        await viewModel.signOut();

        expect(authMocks.logout).toHaveBeenCalledOnce();
        expect(viewModel.getState().pending).toBe(false);
    });

    it('LoginViewModel.submit - receives invalid credentials - maps the known Firebase error', async () => {
        authMocks.login.mockRejectedValue({ code: 'auth/invalid-credential' });
        const viewModel = createLoginViewModel(authMocks);

        await viewModel.submit('bad@example.com', 'badpass');

        expect(viewModel.getState().errorMessage).toBe('Error: Wrong email or password');
    });

    it('RegisterViewModel.submit - receives different passwords - rejects before service communication', async () => {
        const viewModel = createRegisterViewModel(authMocks);

        await viewModel.submit('Luis', 'luis@example.com', 'secret1', 'different');

        expect(authMocks.register).not.toHaveBeenCalled();
        expect(viewModel.getState().errorMessage).toBe('Error: Passwords do not match.');
    });

    it('RegisterViewModel.submit - receives a used email - maps the known Firebase error', async () => {
        authMocks.register.mockRejectedValue({ code: 'auth/email-already-in-use' });
        const viewModel = createRegisterViewModel(authMocks);

        await viewModel.submit('Luis', 'luis@example.com', 'secret1', 'secret1');

        expect(viewModel.getState().errorMessage).toBe('Error: Email already used');
    });

    it('HomeViewModel.signOut - receives a service error - stores the failure and restores pending state', async () => {
        authMocks.logout.mockRejectedValue(new Error('Network unavailable'));
        const viewModel = createHomeViewModel();

        await viewModel.signOut();

        expect(viewModel.getState()).toMatchObject({ pending: false, errorMessage: 'Network unavailable' });
    });

    it('LoginViewModel.setFormValues - receives partial data - preserves the password boundary value', () => {
        const viewModel = createLoginViewModel(authMocks);
        viewModel.setFormValues({ password: 'secret1' });

        viewModel.setFormValues({ email: 'luis@example.com' });

        expect(viewModel.getState().formValues).toEqual({ email: 'luis@example.com', password: 'secret1' });
    });

    it('RegisterViewModel.getState - returned state is mutated - preserves the internal form boundary state', () => {
        const viewModel = createRegisterViewModel(authMocks);
        const state = viewModel.getState();

        state.formValues.name = 'Changed';

        expect(viewModel.getState().formValues.name).toBe('');
    });
});
