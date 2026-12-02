import { test as setup } from '@playwright/test';
import { prepareSession, readAccount } from './support/auth.js';

const accounts = ['customer-a', 'customer-b'];

setup.beforeAll(() => {
    const emails = accounts.map(account => readAccount(account).email.toLowerCase());
    if (new Set(emails).size !== accounts.length) {
        throw new Error('Use different email addresses for the two customer test accounts.');
    }
});

setup('prepare seller-a session', async ({ browser, baseURL }) => {
    await prepareSession(browser, baseURL, 'seller-a', ['Salesperson']);
});

for (const account of accounts) {
    setup(`prepare ${account} session`, async ({ browser, baseURL }) => {
        await prepareSession(browser, baseURL, account, ['Customer']);
    });
}
