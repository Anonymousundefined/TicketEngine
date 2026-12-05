import { useState } from 'react';
import { Link, useNavigate, useLocation } from 'react-router-dom';
import { Ticket, ShieldCheck, LogOut, User, Menu, X } from 'lucide-react';
import { useAuth } from '../context/AuthContext';

export function Navbar() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [mobileOpen, setMobileOpen] = useState(false);

  const handleLogout = () => {
    const wasAdmin = user?.role === 'Admin';
    setMobileOpen(false);
    logout();
    navigate(wasAdmin ? '/admin/login' : '/login');
  };

  const closeMenu = () => setMobileOpen(false);
  const isActive = (path) => location.pathname === path;

  return (
    <nav className="bg-slate-950/80 backdrop-blur-xl border-b border-slate-800/80 sticky top-0 z-50">
      <div className="max-w-6xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between">
        <Link
          to={user?.role === 'Admin' ? '/admin/dashboard' : '/events'}
          onClick={closeMenu}
          className="flex items-center gap-2.5 font-bold text-lg tracking-tight text-white"
        >
          <div className="bg-gradient-to-br from-indigo-500 to-violet-600 p-2 rounded-xl shadow-lg shadow-indigo-500/20">
            <Ticket className="w-4 h-4 text-white" />
          </div>
          <span>TicketEngine</span>
          {user?.role === 'Admin' && (
            <span className="text-[11px] font-semibold tracking-wide bg-amber-500/15 text-amber-300 border border-amber-500/30 px-2 py-0.5 rounded-md">
              ADMIN
            </span>
          )}
        </Link>

        {/* Desktop & Tablet Navigation */}
        <div className="hidden md:flex items-center gap-2 text-sm">
          {!user && (
            <>
              <Link
                to="/events"
                className={`px-3.5 py-2 rounded-lg transition ${
                  isActive('/events')
                    ? 'bg-slate-900 text-white font-medium'
                    : 'text-slate-400 hover:text-white'
                }`}
              >
                Events
              </Link>
              <Link
                to="/admin/login"
                className="px-3.5 py-2 rounded-lg text-slate-400 hover:text-slate-200 flex items-center gap-1.5 transition"
              >
                <ShieldCheck className="w-4 h-4" />
                <span>Admin</span>
              </Link>
              <Link
                to="/login"
                className="ml-2 bg-indigo-600 hover:bg-indigo-500 text-white font-medium px-4 py-2 rounded-xl shadow-md shadow-indigo-600/20 transition"
              >
                Sign In
              </Link>
            </>
          )}

          {user?.role === 'Customer' && (
            <>
              <Link
                to="/events"
                className={`px-3.5 py-2 rounded-lg transition ${
                  isActive('/events')
                    ? 'bg-slate-900 text-white font-medium'
                    : 'text-slate-400 hover:text-white'
                }`}
              >
                Events
              </Link>
              <Link
                to="/my-bookings"
                className={`px-3.5 py-2 rounded-lg transition ${
                  isActive('/my-bookings')
                    ? 'bg-slate-900 text-white font-medium'
                    : 'text-slate-400 hover:text-white'
                }`}
              >
                My Tickets
              </Link>
              <div className="flex items-center gap-2 text-slate-300 border-l border-slate-800 ml-2 pl-4">
                <div className="w-7 h-7 rounded-full bg-indigo-500/20 border border-indigo-500/30 flex items-center justify-center">
                  <User className="w-3.5 h-3.5 text-indigo-300" />
                </div>
                <span className="font-medium max-w-[140px] truncate">{user.fullName}</span>
              </div>
              <button
                onClick={handleLogout}
                className="ml-2 p-2 rounded-lg text-slate-400 hover:text-rose-400 hover:bg-slate-900 transition cursor-pointer"
                title="Sign Out"
              >
                <LogOut className="w-4 h-4" />
              </button>
            </>
          )}

          {user?.role === 'Admin' && (
            <>
              <Link
                to="/admin/dashboard"
                className={`px-3.5 py-2 rounded-lg transition ${
                  isActive('/admin/dashboard')
                    ? 'bg-slate-900 text-white font-medium'
                    : 'text-slate-400 hover:text-white'
                }`}
              >
                Dashboard
              </Link>
              <span className="text-slate-400 border-l border-slate-800 ml-2 pl-4 max-w-[200px] truncate">
                {user.email}
              </span>
              <button
                onClick={handleLogout}
                className="ml-2 p-2 rounded-lg text-slate-400 hover:text-rose-400 hover:bg-slate-900 transition cursor-pointer"
                title="Sign Out"
              >
                <LogOut className="w-4 h-4" />
              </button>
            </>
          )}
        </div>

        {/* Mobile Menu Button */}
        <button
          type="button"
          onClick={() => setMobileOpen((prev) => !prev)}
          aria-label="Toggle Menu"
          className="md:hidden p-2 rounded-xl text-slate-300 hover:text-white hover:bg-slate-900 transition cursor-pointer"
        >
          {mobileOpen ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
        </button>
      </div>

      {/* Mobile Dropdown */}
      {mobileOpen && (
        <div className="md:hidden bg-slate-950 border-t border-slate-800 px-4 py-4 space-y-2 text-sm">
          {!user && (
            <>
              <Link
                to="/events"
                onClick={closeMenu}
                className="block px-3.5 py-2.5 rounded-xl text-slate-200 hover:bg-slate-900 font-medium"
              >
                Events
              </Link>
              <Link
                to="/login"
                onClick={closeMenu}
                className="block px-3.5 py-2.5 rounded-xl bg-indigo-600 text-white font-semibold text-center"
              >
                Sign In
              </Link>
              <Link
                to="/admin/login"
                onClick={closeMenu}
                className="flex items-center gap-2 px-3.5 py-2.5 rounded-xl text-slate-400 hover:bg-slate-900"
              >
                <ShieldCheck className="w-4 h-4" />
                <span>Admin Portal</span>
              </Link>
            </>
          )}

          {user?.role === 'Customer' && (
            <>
              <div className="px-3.5 py-2 flex items-center gap-2 text-xs text-slate-400 border-b border-slate-800/80 pb-3">
                <User className="w-4 h-4 text-indigo-400" />
                <span className="text-slate-200 font-medium">{user.fullName}</span>
              </div>
              <Link
                to="/events"
                onClick={closeMenu}
                className="block px-3.5 py-2.5 rounded-xl text-slate-200 hover:bg-slate-900 font-medium"
              >
                Events
              </Link>
              <Link
                to="/my-bookings"
                onClick={closeMenu}
                className="block px-3.5 py-2.5 rounded-xl text-slate-200 hover:bg-slate-900 font-medium"
              >
                My Tickets
              </Link>
              <button
                onClick={handleLogout}
                className="w-full flex items-center gap-2 px-3.5 py-2.5 rounded-xl text-rose-400 hover:bg-slate-900 font-medium cursor-pointer"
              >
                <LogOut className="w-4 h-4" />
                <span>Sign Out</span>
              </button>
            </>
          )}

          {user?.role === 'Admin' && (
            <>
              <div className="px-3.5 py-2 text-xs text-slate-400 border-b border-slate-800/80 pb-3 truncate">
                {user.email}
              </div>
              <Link
                to="/admin/dashboard"
                onClick={closeMenu}
                className="block px-3.5 py-2.5 rounded-xl text-slate-200 hover:bg-slate-900 font-medium"
              >
                Dashboard
              </Link>
              <button
                onClick={handleLogout}
                className="w-full flex items-center gap-2 px-3.5 py-2.5 rounded-xl text-rose-400 hover:bg-slate-900 font-medium cursor-pointer"
              >
                <LogOut className="w-4 h-4" />
                <span>Sign Out</span>
              </button>
            </>
          )}
        </div>
      )}
    </nav>
  );
}
