import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from './context/AuthContext';
import { IntroSplash } from './components/IntroSplash';
import { Navbar } from './components/Navbar';
import { Footer } from './components/Footer';
import { ProtectedRoute } from './components/ProtectedRoute';
import { CustomerAuthPage } from './pages/customer/CustomerAuthPage';
import { EventsPage } from './pages/customer/EventsPage';
import { SeatSelectionPage } from './pages/customer/SeatSelectionPage';
import { MyBookingsPage } from './pages/customer/MyBookingsPage';
import { AdminLoginPage } from './pages/admin/AdminLoginPage';
import { AdminDashboardPage } from './pages/admin/AdminDashboardPage';
import { TermsPage, PrivacyPage, RefundPolicyPage, ContactPage } from './pages/legal/LegalPages';

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <div className="min-h-screen flex flex-col bg-slate-950 text-white">
          <IntroSplash />
          <Navbar />
          <main className="flex-1">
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

              {/* Mandatory Compliance Pages for Payment Gateway KYC */}
              <Route path="/terms" element={<TermsPage />} />
              <Route path="/privacy" element={<PrivacyPage />} />
              <Route path="/refund-policy" element={<RefundPolicyPage />} />
              <Route path="/contact" element={<ContactPage />} />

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
          </main>
          <Footer />
        </div>
      </BrowserRouter>
    </AuthProvider>
  );
}
