import React, { createContext, useContext, useState } from 'react';

interface AuthState {
  isLoading: boolean;
  isAuthenticated: boolean;
  username: string | null;
}

interface AuthContextType extends AuthState {
  token: () => string | undefined;
  login: (username?: string) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextType | null>(null);

const STORAGE_KEY = 'truemarketplace_user';

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [state, setState] = useState<AuthState>(() => {
    const saved = localStorage.getItem(STORAGE_KEY);
    return {
      isLoading: false,
      isAuthenticated: !!saved,
      username: saved ?? null,
    };
  });

  function login(username = 'demo') {
    localStorage.setItem(STORAGE_KEY, username);
    setState({ isLoading: false, isAuthenticated: true, username });
  }

  function logout() {
    localStorage.removeItem(STORAGE_KEY);
    setState({ isLoading: false, isAuthenticated: false, username: null });
  }

  return (
    <AuthContext.Provider
      value={{
        ...state,
        token: () => `demo-${state.username}`,
        login,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextType {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be inside AuthProvider');
  return ctx;
}
