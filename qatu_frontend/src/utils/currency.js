const locale = import.meta.env.VITE_LOCALE || 'es-CO';
const currency = (import.meta.env.VITE_CURRENCY || 'USD').toUpperCase();

const formatter = new Intl.NumberFormat(locale, {
    style: 'currency',
    currency,
    maximumFractionDigits: 2,
});

/** Formats product prices using the market configured for this deployment. */
export function formatPrice(value) {
    const amount = Number(value);
    return formatter.format(Number.isFinite(amount) ? amount : 0);
}
