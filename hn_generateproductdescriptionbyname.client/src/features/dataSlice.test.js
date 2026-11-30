// Сервер подменён заглушкой fetch, данные вымышленные.
import { configureStore } from '@reduxjs/toolkit';
import { afterEach, describe, expect, it, vi } from 'vitest';
import reducer, { buildSearchPath, fetchDataAsync, fetchStatusAsync } from './dataSlice';

const createStore = () => configureStore({ reducer: { data: reducer } });
const json = (body, status = 200) => new Response(JSON.stringify(body), { status });

afterEach(() => vi.unstubAllGlobals());

describe('buildSearchPath', () => {
    it('encodes the product name and omits an empty category', () => {
        expect(buildSearchPath({ query: ' a&b ' })).toBe('/SearchResult/GetSearchResult?query=a%26b');
    });

    it('passes the chosen category', () => {
        expect(buildSearchPath({ query: 'a', category: 'b c' }))
            .toBe('/SearchResult/GetSearchResult?query=a&category=b+c');
    });
});

describe('dataSlice', () => {
    it('stores the result from a relative GET request', async () => {
        const fetchMock = vi.fn().mockResolvedValue(json({ query: 'a' }));
        vi.stubGlobal('fetch', fetchMock);
        const store = createStore();

        await store.dispatch(fetchDataAsync({ query: 'a' }));

        expect(fetchMock).toHaveBeenCalledWith('/SearchResult/GetSearchResult?query=a');
        expect(store.getState().data).toMatchObject({ status: 'succeeded', result: { query: 'a' } });
    });

    it('shows the problem detail sent by the server', async () => {
        vi.stubGlobal('fetch', vi.fn().mockResolvedValue(json({ detail: 'Сервис поиска недоступен.' }, 502)));
        const store = createStore();

        await store.dispatch(fetchDataAsync({ query: 'a' }));

        expect(store.getState().data).toMatchObject({ status: 'failed', error: 'Сервис поиска недоступен.' });
    });

    it('reports an unreachable server', async () => {
        vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('network')));
        const store = createStore();

        await store.dispatch(fetchDataAsync({ query: 'a' }));

        expect(store.getState().data.error).toBe('Сервер недоступен');
    });

    it('ignores a late answer to an older request', async () => {
        let answerFirst;
        vi.stubGlobal('fetch', vi.fn()
            .mockReturnValueOnce(new Promise((resolve) => { answerFirst = resolve; }))
            .mockResolvedValueOnce(json({ query: 'second' })));
        const store = createStore();

        const first = store.dispatch(fetchDataAsync({ query: 'first' }));
        await store.dispatch(fetchDataAsync({ query: 'second' }));
        answerFirst(json({ query: 'first' }));
        await first;

        expect(store.getState().data.result.query).toBe('second');
    });

    it('loads the server mode and categories', async () => {
        vi.stubGlobal('fetch', vi.fn((path) => Promise.resolve(
            json(path.endsWith('Status') ? { mode: 'stub' } : ['A', 'B']))));
        const store = createStore();

        await store.dispatch(fetchStatusAsync());

        expect(store.getState().data).toMatchObject({ mode: 'stub', categories: ['A', 'B'] });
    });
});
