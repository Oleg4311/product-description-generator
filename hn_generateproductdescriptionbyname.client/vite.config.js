import { fileURLToPath, URL } from 'node:url';

import { defineConfig } from 'vite';
import plugin from '@vitejs/plugin-react';
import { env } from 'process';

// https://vitejs.dev/config/
export default defineConfig({
    plugins: [plugin()],
    resolve: {
        alias: {
            '@': fileURLToPath(new URL('./src', import.meta.url))
        }
    },
    server: {
        proxy: {
            '^/SearchResult/': {
                target: env.API_URL || 'http://localhost:5229'
            }
        },
        port: Number(env.CLIENT_PORT) || 5173,
        host: 'localhost'
    }
})
