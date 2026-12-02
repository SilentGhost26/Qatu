const defaultState = {
  pending: false,
  errorMessage: "",
  formValues: {
    name: "",
    email: "",
    password: "",
    confirmPassword: "",
  },
};

/**
 * Creates the registration form state and delegates account creation.
 * @param {import('../services/registrationService.js').RegistrationService} registrationService The registration flow.
 * @returns {object} The registration state and form actions.
 */
export function createRegisterViewModel(registrationService) {
  let state = {
    ...defaultState,
    formValues: { ...defaultState.formValues },
  };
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
          name: formValues.name ?? state.formValues.name,
          email: formValues.email ?? state.formValues.email,
          password: formValues.password ?? state.formValues.password,
          confirmPassword: formValues.confirmPassword ?? state.formValues.confirmPassword,
        },
      };
      notify();
    },
    async submit(name, email, password, confirmPassword) {
      if (state.pending) return;
      state = {
        ...state,
        formValues: { name, email, password, confirmPassword },
      };
      if (password !== confirmPassword) {
        state = {
          ...state,
          errorMessage: "Error: Passwords do not match.",
        };
        notify();
        return;
      }
      state = {
        ...state,
        pending: true,
        errorMessage: "",
      };
      notify();
      try {
        await registrationService.register(name, email, password);
      } catch (error) {
        const authCode = error && typeof error === "object" ? error.code : undefined;
        state = {
          ...state,
          errorMessage:
            authCode === "auth/email-already-in-use"
              ? "Error: Email already used"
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
