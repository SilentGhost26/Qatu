/**
 * Product data matching the backend Product entity, excluding navigation collections.
 * Percentage values use whole percentages: 25 means 25 percent.
 *
 * @typedef {Object} Product
 * @property {string} id
 * @property {string} productCode
 * @property {string} productName
 * @property {number} category Backend ProductCategory value; 0 represents General.
 * @property {string|null} imageUrl
 * @property {number} costPrice
 * @property {number} markupPercentage Increase relative to cost.
 * @property {number} profitMarginPercentage Profit relative to the selling price.
 * @property {number} inStock
 * @property {string} createdOn ISO 8601 timestamp.
 * @property {string|null} editedOn
 * @property {boolean} deleted
 */

export {};
