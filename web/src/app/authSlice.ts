import { createSlice, type PayloadAction } from '@reduxjs/toolkit';
import type { UserSession } from '../types';

interface AuthState {
  user: UserSession | null;
  initialized: boolean;
}

const initialState: AuthState = { user: null, initialized: false };

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    setUser: (state, action: PayloadAction<UserSession | null>) => {
      state.user = action.payload;
      state.initialized = true;
    },
    logout: (state) => {
      state.user = null;
      state.initialized = true;
    },
  },
});

export const { setUser, logout } = authSlice.actions;
export default authSlice.reducer;
