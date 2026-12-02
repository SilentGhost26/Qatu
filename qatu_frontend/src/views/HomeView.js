import { ROUTES } from "../routes/routes.js";

export class HomeView {
  constructor(root, viewModel) {
    this.root = root;
    this.viewModel = viewModel;
    this.unsubscribe = null;
    this.onClick = this.onClick.bind(this);
  }

  mount() {
    this.unsubscribe = this.viewModel.subscribe(() => this.render());
    this.root.addEventListener("click", this.onClick);
    this.render();
  }

  unmount() {
    this.unsubscribe?.();
    this.unsubscribe = null;
    this.root.removeEventListener("click", this.onClick);
  }

  setUser(user, roles = []) {
    this.viewModel.setUser(user, roles);
  }

  onClick(event) {
    if (!(event.target instanceof Element)) return;
    const button = event.target.closest("[data-action='logout']");
    if (button && !button.disabled) this.viewModel.signOut();
  }

  render() {
    const { user, roles, pending, errorMessage } = this.viewModel.getState();
    const canViewRequests = roles.some(role => role === "Customer" || role === "Salesperson");
    this.root.innerHTML = `
      <main class="auth-card" aria-busy="${pending}">
        <p class="eyebrow">Qatu</p>
        <h1>Signed in</h1>
        <p class="supporting-text">Signed in as</p>
        <p class="user-email">${escapeHtml(user?.email ?? "Authenticated user")}</p>
        <p class="error-message" role="alert" aria-live="polite">${escapeHtml(errorMessage)}</p>
        ${canViewRequests ? `<a class="primary-button account-link-button" href="${ROUTES.salespersonRequests}" data-route="${ROUTES.salespersonRequests}">Request salesperson</a>` : ""}
        <button class="primary-button" type="button" data-action="logout" ${pending ? "disabled" : ""}>${pending ? "Signing out..." : "Sign out"}</button>
      </main>`;
  }
}

function escapeHtml(value) {
  return String(value).replace(/[&<>"']/g, (character) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[character]);
}
