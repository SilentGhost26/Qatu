/** Renders and handles the sign-in screen. */
export class LoginView {
  constructor(root, viewModel) {
    this.root = root;
    this.viewModel = viewModel;
    this.unsubscribe = null;
    this.visiblePasswords = new Set();
    this.onSubmit = this.onSubmit.bind(this);
    this.onClick = this.onClick.bind(this);
  }

  mount() {
    this.unsubscribe = this.viewModel.subscribe(() => this.render());
    this.root.addEventListener("submit", this.onSubmit);
    this.root.addEventListener("click", this.onClick);
    this.render();
  }

  setFormValues(values) {
    this.viewModel.setFormValues(values);
  }

  /** Reads the current fields before the router replaces this view. */
  getFormValues() {
    const form = this.root.querySelector("[data-auth-form]");
    if (!form) return null;

    const data = new FormData(form);
    return {
      email: String(data.get("email") ?? "").trim(),
      password: String(data.get("password") ?? ""),
    };
  }

  unmount() {
    this.unsubscribe?.();
    this.unsubscribe = null;
    this.root.removeEventListener("submit", this.onSubmit);
    this.root.removeEventListener("click", this.onClick);
    this.visiblePasswords.clear();
  }

  setError(message) {
    this.viewModel.setError(message);
  }

  onSubmit(event) {
    if (!(event.target instanceof HTMLFormElement) || !event.target.matches("[data-auth-form]")) return;
    event.preventDefault();
    const data = new FormData(event.target);
    this.viewModel.submit(String(data.get("email")).trim(), String(data.get("password")));
  }

  onClick(event) {
    if (!(event.target instanceof Element)) return;
    const toggle = event.target.closest("[data-action='toggle-password']");
    if (toggle && !toggle.disabled) {
      const fieldId = toggle.dataset.target;
      const input = this.root.querySelector(`#${fieldId}`);
      if (input instanceof HTMLInputElement) {
        const isVisible = input.type === "text";
        input.type = isVisible ? "password" : "text";
        toggle.textContent = isVisible ? "Show" : "Hide";
        toggle.setAttribute("aria-label", `${isVisible ? "Show" : "Hide"} password`);
        toggle.setAttribute("aria-pressed", String(!isVisible));
        if (isVisible) this.visiblePasswords.delete(fieldId);
        else this.visiblePasswords.add(fieldId);
      }
      return;
    }

    const action = event.target.closest("[data-action='switch-register']");
    if (action && !action.disabled) {
      this.root.dispatchEvent(new CustomEvent("qatu:navigate-register"));
    }
  }

  render() {
    const { pending, errorMessage, formValues } = this.viewModel.getState();
    const passwordVisible = this.visiblePasswords.has("password");
    this.root.innerHTML = `
      <main class="auth-card auth-layout auth-layout--login" aria-busy="${pending}">
        <header class="auth-heading">
          <span class="auth-heading__icon" aria-hidden="true">+</span>
          <h1>Log into your account</h1>
        </header>
        <form class="auth-form-grid" data-auth-form>
          <div class="auth-fields">
            <div class="auth-field">
              <label class="visually-hidden" for="login-email">Email</label>
              <input id="login-email" name="email" type="email" autocomplete="email" placeholder="Enter your e-mail" value="${escapeHtml(formValues.email)}" required />
            </div>
            <div class="auth-field auth-field--password">
              <label class="visually-hidden" for="login-password">Password</label>
              <div class="auth-password-control">
                <input id="login-password" name="password" type="${passwordVisible ? "text" : "password"}" autocomplete="current-password" minlength="6" placeholder="Create a password" value="${escapeHtml(formValues.password)}" required />
                <button class="auth-password-toggle" type="button" data-action="toggle-password" data-target="login-password" aria-label="${passwordVisible ? "Hide password" : "Show password"}" aria-pressed="${passwordVisible}" ${pending ? "disabled" : ""}>${passwordVisible ? "Hide" : "Show"}</button>
              </div>
            </div>
          </div>
          <div class="auth-actions">
            <p class="error-message" role="alert" aria-live="polite">${escapeHtml(errorMessage)}</p>
            <button class="primary-button auth-submit" type="submit" ${pending ? "disabled" : ""}>${pending ? "Logging in..." : "Log in <span aria-hidden=\"true\">→</span>"}</button>
            <button class="secondary-button" type="button" data-action="switch-register" ${pending ? "disabled" : ""}>Sign up</button>
          </div>
        </form>
      </main>`;
  }
}

function escapeHtml(value) {
  return String(value).replace(/[&<>"']/g, (character) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[character]);
}
