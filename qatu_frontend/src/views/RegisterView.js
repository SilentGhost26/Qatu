/** Renders and handles the account-registration screen. */
export class RegisterView {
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
      name: String(data.get("name") ?? "").trim(),
      email: String(data.get("email") ?? "").trim(),
      password: String(data.get("password") ?? ""),
      confirmPassword: String(data.get("confirmPassword") ?? ""),
    };
  }

  unmount() {
    this.unsubscribe?.();
    this.unsubscribe = null;
    this.root.removeEventListener("submit", this.onSubmit);
    this.root.removeEventListener("click", this.onClick);
    this.visiblePasswords.clear();
  }

  onSubmit(event) {
    if (!(event.target instanceof HTMLFormElement) || !event.target.matches("[data-auth-form]")) return;
    event.preventDefault();
    const data = new FormData(event.target);
    this.viewModel.submit(
      String(data.get("name")).trim(),
      String(data.get("email")).trim(),
      String(data.get("password")),
      String(data.get("confirmPassword")),
    );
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
        toggle.setAttribute("aria-label", `${isVisible ? "Show" : "Hide"} ${toggle.dataset.label}`);
        toggle.setAttribute("aria-pressed", String(!isVisible));
        if (isVisible) this.visiblePasswords.delete(fieldId);
        else this.visiblePasswords.add(fieldId);
      }
      return;
    }

    const action = event.target.closest("[data-action='switch-login']");
    if (action && !action.disabled) {
      this.root.dispatchEvent(new CustomEvent("qatu:navigate-login"));
    }
  }

  render() {
    const { pending, errorMessage, formValues } = this.viewModel.getState();
    const passwordVisible = this.visiblePasswords.has("register-password");
    const confirmPasswordVisible = this.visiblePasswords.has("register-confirm-password");
    this.root.innerHTML = `
      <main class="auth-card auth-layout auth-layout--register" aria-busy="${pending}">
        <header class="auth-heading">
          <span class="auth-heading__icon" aria-hidden="true">+</span>
          <h1>Create your account</h1>
        </header>
        <form class="auth-form-grid" data-auth-form>
          <div class="auth-fields">
            <div class="auth-field">
              <label class="visually-hidden" for="register-name">Name</label>
              <input id="register-name" name="name" type="text" autocomplete="name" placeholder="Enter your name" value="${escapeHtml(formValues.name)}" required />
            </div>
            <div class="auth-field">
              <label class="visually-hidden" for="register-email">Email</label>
              <input id="register-email" name="email" type="email" autocomplete="email" placeholder="Enter your e-mail" value="${escapeHtml(formValues.email)}" required />
            </div>
            <div class="auth-field auth-field--password">
              <label class="visually-hidden" for="register-password">Password</label>
              <div class="auth-password-control">
                <input id="register-password" name="password" type="${passwordVisible ? "text" : "password"}" autocomplete="new-password" minlength="6" placeholder="Create a password" value="${escapeHtml(formValues.password)}" required />
                <button class="auth-password-toggle" type="button" data-action="toggle-password" data-target="register-password" data-label="password" aria-label="${passwordVisible ? "Hide password" : "Show password"}" aria-pressed="${passwordVisible}" ${pending ? "disabled" : ""}>${passwordVisible ? "Hide" : "Show"}</button>
              </div>
            </div>
            <div class="auth-field auth-field--password">
              <label class="visually-hidden" for="register-confirm-password">Confirm password</label>
              <div class="auth-password-control">
                <input id="register-confirm-password" name="confirmPassword" type="${confirmPasswordVisible ? "text" : "password"}" autocomplete="new-password" minlength="6" placeholder="Confirm the password" value="${escapeHtml(formValues.confirmPassword)}" required />
                <button class="auth-password-toggle" type="button" data-action="toggle-password" data-target="register-confirm-password" data-label="password confirmation" aria-label="${confirmPasswordVisible ? "Hide" : "Show"} password confirmation" aria-pressed="${confirmPasswordVisible}" ${pending ? "disabled" : ""}>${confirmPasswordVisible ? "Hide" : "Show"}</button>
              </div>
            </div>
          </div>
          <div class="auth-actions">
            <p class="error-message" role="alert" aria-live="polite">${escapeHtml(errorMessage)}</p>
            <button class="primary-button auth-submit" type="submit" ${pending ? "disabled" : ""}>${pending ? "Creating account..." : "Sign up <span aria-hidden=\"true\">→</span>"}</button>
            <button class="secondary-button" type="button" data-action="switch-login" ${pending ? "disabled" : ""}>Return to log in</button>
          </div>
        </form>
      </main>`;
  }
}

function escapeHtml(value) {
  return String(value).replace(/[&<>"']/g, (character) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[character]);
}
