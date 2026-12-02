import { ProductCatalogService } from './services/productCatalogService.js';

import { CartService } from './services/cartService.js';
import { SellerProductService } from './services/sellerProductService.js';
import { UserService } from './services/userService.js';
import { RegistrationService } from './services/registrationService.js';
import { AdminRequestService } from './services/adminRequestService.js';
import { RecommendationService } from './services/recommendationService.js';
import { SalespersonRequestService } from './services/salespersonRequestService.js';

/** Shares authenticated user registration across account flows. */
export const userService = new UserService();

/** Shares the complete registration flow across account screens. */
export const registrationService = new RegistrationService(userService);

/** Shares the cart service across routed views. */
export const cartService = new CartService();
export const adminRequestService = new AdminRequestService();
export const salespersonRequestService = new SalespersonRequestService();

/** Shares backend product queries across catalog and detail views. */
export const productCatalogService = new ProductCatalogService();
export const productService = productCatalogService;


/** Shares backend recommendations across product detail views. */
export const recommendationService = new RecommendationService();

/** Authenticated product management for the signed-in salesperson. */
export const sellerProductService = new SellerProductService();
