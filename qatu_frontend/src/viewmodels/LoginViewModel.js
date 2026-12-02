const defaultState = {
  pending: false,
  errorMessage: "",
  formValues: {
    email: "",
    password: "",
  },
};

/**
 * Creates the login form state and delegates account authentication.
 * @param {import('../services/registrationService.js').RegistrationService} registrationService The account flow.
 * @returns {object} The login state and form actions.
 */
export function createLoginViewModel(registrationService) {
  let state = { ...defaultState };
  const listeners = new Set();

  function notify() {
    for (const listener of listeners) listener({ ...state, formValues: { ...state.formValues } });
  }

  return {
    getState: () => ({ ...state, formValues: { ...state.formValues } }),
    subscribe(listener) {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    setError(errorMessage) {
      state = { ...state, errorMessage };
      notify();
    },
    setFormValues(formValues) {
      state = {
        ...state,
        formValues: {
          email: formValues.email ?? state.formValues.email,
          password: formValues.password ?? state.formValues.password,
        },
      };
      notify();
    },
    async submit(email, password) {
      if (state.pending) return;
      state = {
        ...state,
        pending: true,
        errorMessage: "",
        formValues: {
          email,
          password,
        },
      };
      notify();
      try {
        await registrationService.login(email, password);
      } catch (error) {
        const authCode = error && typeof error === "object" ? error.code : undefined;
        state = {
          ...state,
          errorMessage:
            ["auth/invalid-credential", "auth/user-not-found", "auth/wrong-password"].includes(authCode)
              ? "Error: Wrong email or password"
              : error instanceof Error
              ? error.message
              : "Could not complete authentication.",
        };
      } finally {
        state = { ...state, pending: false };
        notify();
      }
    },
  };
}
