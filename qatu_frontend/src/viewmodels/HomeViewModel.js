import { logout } from "../services/auth.service.js";

export function createHomeViewModel() {
  let state = { user: null, roles: [], pending: false, errorMessage: "" };
  const listeners = new Set();

  function notify() {
    for (const listener of listeners) listener({ ...state });
  }

  return {
    getState: () => ({ ...state }),
    subscribe(listener) {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    setUser(user, roles = []) {
      state = { ...state, user, roles: [...roles], errorMessage: "" };
      notify();
    },
    async signOut() {
      if (state.pending) return;
      state = { ...state, pending: true, errorMessage: "" };
      notify();
      try {
        await logout();
      } catch (error) {
        state = {
          ...state,
          errorMessage: error instanceof Error ? error.message : "Could not sign out.",
        };
      } finally {
        state = { ...state, pending: false };
        notify();
      }
    },
  };
}
