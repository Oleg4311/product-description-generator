import { createSlice, createAsyncThunk } from '@reduxjs/toolkit';

// Запросы идут на тот же адрес, что и страница: в разработке их проксирует Vite.
async function getJson(path) {
    let response;
    try {
        response = await fetch(path);
    } catch {
        throw new Error('Сервер недоступен');
    }

    const body = await response.json().catch(() => null);
    if (!response.ok) {
        throw new Error(body?.detail || `Ошибка запроса (${response.status})`);
    }
    if (body === null) {
        throw new Error('Сервер вернул не JSON');
    }
    return body;
}

export const buildSearchPath = ({ query, category }) => {
    const params = new URLSearchParams({ query: query.trim() });
    if (category) {
        params.set('category', category);
    }
    return `/SearchResult/GetSearchResult?${params}`;
};

// Режим сервера и список категорий справочника - загружаются при открытии страницы
export const fetchStatusAsync = createAsyncThunk('data/fetchStatus', async () => {
    const [status, categories] = await Promise.all([
        getJson('/SearchResult/Status'),
        getJson('/SearchResult/GetCategories'),
    ]);
    return { mode: status.mode, categories };
});

// Асинхронный thunk для загрузки характеристик товара
export const fetchDataAsync = createAsyncThunk(
    'data/fetchData',
    async (request, { rejectWithValue }) => {
        try {
            return await getJson(buildSearchPath(request));
        } catch (error) {
            return rejectWithValue(error.message);
        }
    }
);

const initialState = {
    result: null,
    status: 'idle', // 'idle', 'loading', 'succeeded', 'failed'
    error: null,
    requestId: null, // идентификатор последнего запроса
    mode: null, // 'stub' | 'live'
    categories: [],
    statusError: null,
};

export const dataSlice = createSlice({
    name: 'data',
    initialState,
    reducers: {},
    extraReducers: (builder) => {
        builder
            .addCase(fetchStatusAsync.fulfilled, (state, action) => {
                state.mode = action.payload.mode;
                state.categories = action.payload.categories;
                state.statusError = null;
            })
            .addCase(fetchStatusAsync.rejected, (state, action) => {
                state.statusError = action.error.message;
            })
            .addCase(fetchDataAsync.pending, (state, action) => {
                state.status = 'loading';
                state.requestId = action.meta.requestId;
                state.result = null;
                state.error = null;
            })
            .addCase(fetchDataAsync.fulfilled, (state, action) => {
                // Ответ на устаревший запрос не должен затирать новый
                if (action.meta.requestId !== state.requestId) return;
                state.status = 'succeeded';
                state.result = action.payload;
            })
            .addCase(fetchDataAsync.rejected, (state, action) => {
                if (action.meta.requestId !== state.requestId) return;
                state.status = 'failed';
                state.error = action.payload;
            });
    },
});

export default dataSlice.reducer;
