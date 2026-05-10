import { defineConfig } from 'orval';

export default defineConfig({
  api: {
    input: './openapi.json',
    output: {
      target: './src/api/generated/endpoints.ts',
      schemas: './src/api/generated/models',
      client: 'react-query',
      httpClient: 'fetch',
      baseUrl: 'http://localhost:5095',
      override: {
        useTypeOverInterfaces: true,
        query: { useQuery: true, signal: true },
      },
    },
  },
  apiZod: {
    input: './openapi.json',
    output: {
      target: './src/api/generated/zod/index.ts',
      client: 'zod',
    },
  },
});
