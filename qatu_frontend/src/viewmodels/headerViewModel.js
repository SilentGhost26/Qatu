export class HeaderViewModel {
  #searchString = '';
  #listeners = new Set();
  #onNavigate;
  #onUnavailable;
  #roles = [];
  /**
   * Connects header actions with application navigation and feedback.
   * @param {function(string): void} router Opens an application route.
   * @param {function(): void} onUnavailable Reports an unavailable action.
   */
  constructor(router, onUnavailable) {
    this.#onNavigate = router;
    this.#onUnavailable = onUnavailable;
  }

  get searchString() {
    return this.#searchString
  }

  get isSeller() {
    return this.#roles.includes('Salesperson');
  }

  setRoles(roles) {
    this.#roles = Array.isArray(roles) ? roles : [];
    this.#notify();
  }

  subscribe(listener) {
    this.#listeners.add(listener);
    listener();
    return () => this.#listeners.delete(listener);
  }

  /**
   * Updates the current search text without performing a search.
   * @param {string} searchQuery Text entered in the search field.
   */
  updateSearchQuery(searchQuery) {
    this.#searchString = searchQuery;
    this.#notify();
  }

  /**
   * Reports that searching is not implemented yet.
   */
  submitSearch() {
    this.#onUnavailable();
  }

  #notify() {
    this.#listeners.forEach(fn => fn());
  }

  navigateTo(route) {
    return this.#onNavigate(route);
  }
}
