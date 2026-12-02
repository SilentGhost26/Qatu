import { defineConfig } from 'vitest/config';

export default defineConfig({
    test: {
        environment: 'jsdom',
        include: ['tests/unit/**/*.test.js'],
        setupFiles: ['tests/unit/setup.js'],
        env: {
            VITE_API_BASE_URL: 'https://api.qatu.test',
        },
        clearMocks: true,
        restoreMocks: true,
        coverage: {
            provider: 'v8',
            reporter: ['text', 'html', 'lcov'],
            reportsDirectory: 'coverage',
            include: [
                'src/services/*.js',
                'src/viewmodels/*.js',
            ],
            exclude: [
                'src/services/firebase.js',
                'src/views/sharedViews.js',
            ]
        },
    },
});
