import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from './context/AuthContext';
import { Navbar } from './components/Navbar';
import { ProtectedRoute } from './components/ProtectedRoute';
import { CustomerAuthPage } from './pages/customer/CustomerAuthPage';
import { EventsPage } from './pages/customer/EventsPage';
import { SeatSelectionPage } from './pages/customer/SeatSelectionPage';
import { MyBookingsPage } from './pages/customer/MyBookingsPage';
import { AdminLoginPage } from './pages/admin/AdminLoginPage';
import { AdminDashboardPage } from './pages/admin/AdminDashboardPage';

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <div className="min-h-screen bg-slate-950 text-white">
          <Navbar />
          <Routes>
            <Route path="/" element={<Navigate to="/events" replace />} />
            <Route path="/login" element={<CustomerAuthPage />} />
            <Route path="/events" element={<EventsPage />} />
            <Route path="/events/:eventId" element={<SeatSelectionPage />} />
            <Route
              path="/my-bookings"
              element={
                <ProtectedRoute requiredRole="Customer">
                  <MyBookingsPage />
                </ProtectedRoute>
              }
            />

            {/* Isolated Admin Portal */}
            <Route path="/admin/login" element={<AdminLoginPage />} />
            <Route
              path="/admin/dashboard"
              element={
                <ProtectedRoute requiredRole="Admin">
                  <AdminDashboardPage />
                </ProtectedRoute>
              }
            />
          </Routes>
        </div>
      </BrowserRouter>
    </AuthProvider>
  );
}
