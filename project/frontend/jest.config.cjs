module.exports = {
  testEnvironment: 'jsdom',
  testMatch: ['<rootDir>/tests/**/*.test.js'],
  moduleNameMapper: {
    '^@assets/(.*)$': '<rootDir>/assets/$1',
    '^@/(.*)$': '<rootDir>/app/$1',
    '^vuetify/locale$': '<rootDir>/tests/stubs/vuetify-locale.js'
  },
  collectCoverageFrom: [
    'assets/js/**/*.js',
    'app/services/**/*.js'
  ],
  coverageThreshold: { global: { lines: 70 } },
  coverageReporters: ['lcov', 'json-summary', 'text-summary']
};
