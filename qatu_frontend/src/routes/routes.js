
/**
 * This file will contain all of the available routes that the system will have
 * This only includes the base URLs for every view, doesn't include custom paths like something/{id}
 */
const baseUrl = import.meta.env.BASE_URL;

export const ROUTES = Object.freeze({
  home: baseUrl,
  products: baseUrl,
  sellers: `${baseUrl}sellers`,
  cart: `${baseUrl}cart`,
  unauthorized: `${baseUrl}unauthorized`,
  orderConfirmation: `${baseUrl}order-confirmation`,
  account: `${baseUrl}account`,
  salespersonRequests: `${baseUrl}salesperson-requests`,
  productDetail: id => `${baseUrl}products/${encodeURIComponent(id)}`,
  login: `${baseUrl}login`,
  register: `${baseUrl}register`,
  admin: `${baseUrl}admin`,
});
