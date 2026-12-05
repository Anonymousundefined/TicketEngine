import { createContext, useContext, useState, useEffect, useCallback } from 'react';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    const saved = localStorage.getItem('te_user');
    return saved ? JSON.parse(saved) : null;
  });

  const login = useCallback((authResponse) => {
    localStorage.setItem('te_token', authResponse.accessToken);
    localStorage.setItem('te_user', JSON.stringify(authResponse));
    setUser(authResponse);
  }, []);

  const logout = useCallback(() => {
    localStorage.removeItem('te_token');
    localStorage.removeItem('te_user');
    setUser(null);
  }, []);

  useEffect(() => {
    const handleUnauthorized = () => logout();
    window.addEventListener('te:unauthorized', handleUnauthorized);
    return () => window.removeEventListener('te:unauthorized', handleUnauthorized);
  }, [logout]);

  return (
    <AuthContext.Provider value={{ user, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  return useContext(AuthContext);
}
