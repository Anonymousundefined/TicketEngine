import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Phone, KeyRound, UserPlus, Mail, Lock, CheckCircle2, AlertCircle } from 'lucide-react';
import { authService } from '../../services/authService';
import { useAuth } from '../../context/AuthContext';

export function CustomerAuthPage() {
  const [mode, setMode] = useState('login');
  const [signupStep, setSignupStep] = useState(1); // 1: Verify Email OTP, 2: Account & Mobile Details
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [infoMessage, setInfoMessage] = useState('');

  // Password Login state
  const [loginEmail, setLoginEmail] = useState('');
  const [loginPassword, setLoginPassword] = useState('');

  // Step 1: Real Email OTP Verification state
  const [regEmail, setRegEmail] = useState('');
  const [emailOtpSent, setEmailOtpSent] = useState(false);
  const [emailOtpCode, setEmailOtpCode] = useState('');
  const [emailVerificationToken, setEmailVerificationToken] = useState('');

  // Step 2: Account & Mobile Number state
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('+91');
  const [regPassword, setRegPassword] = useState('');

  const { login } = useAuth();
  const navigate = useNavigate();

  const resetSignupFlow = () => {
    setSignupStep(1);
    setEmailOtpSent(false);
    setEmailOtpCode('');
    setEmailVerificationToken('');
    setError('');
    setInfoMessage('');
  };

  const handlePasswordLogin = async (e) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      const res = await authService.loginCustomer(loginEmail, loginPassword);
      login(res.data);
      navigate('/events');
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  // Step 1A: Send Real Email OTP via Brevo
  const handleSendEmailOtp = async (e) => {
    e.preventDefault();
    setError('');
    setInfoMessage('');
    setLoading(true);
    try {
      const res = await authService.sendEmailOtp(regEmail);
      setInfoMessage(res.data.message || `6-digit verification code sent to ${regEmail}`);
      setEmailOtpSent(true);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  // Step 1B: Verify Real Email OTP
  const handleVerifyEmailOtp = async (e) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      const res = await authService.verifyEmailOtp(regEmail, emailOtpCode);
      setEmailVerificationToken(res.data.emailVerificationToken);
      setInfoMessage('');
      setSignupStep(2);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  // Step 2: Complete Account Creation with Mobile Number
  const handleCompleteRegistration = async (e) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      const res = await authService.registerCustomer({
        emailVerificationToken,
        fullName,
        phoneNumber,
        password: regPassword,
      });
      login(res.data);
      navigate('/events');
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-[calc(100vh-4rem)] bg-slate-950 flex items-center justify-center px-4 py-10">
      <div className="w-full max-w-md bg-slate-900/80 border border-slate-800 rounded-2xl p-6 sm:p-8 shadow-2xl">
        <h1 className="text-2xl font-bold text-white text-center">
          {mode === 'login' ? 'Welcome Back' : 'Create Verified Account'}
        </h1>
        <p className="text-slate-400 text-sm text-center mt-1">
          {mode === 'login'
            ? 'Sign in to manage and book event tickets'
            : 'Verify your email address and complete your profile'}
        </p>

        {/* Mode Switcher */}
        <div className="grid grid-cols-2 bg-slate-950 p-1 rounded-xl border border-slate-800 mt-6">
          <button
            type="button"
            onClick={() => { setMode('login'); setError(''); setInfoMessage(''); }}
            className={`py-2 text-sm font-medium rounded-lg transition cursor-pointer ${
              mode === 'login' ? 'bg-indigo-600 text-white shadow' : 'text-slate-400 hover:text-white'
            }`}
          >
            Sign In
          </button>
          <button
            type="button"
            onClick={() => { setMode('signup'); resetSignupFlow(); }}
            className={`py-2 text-sm font-medium rounded-lg transition cursor-pointer ${
              mode === 'signup' ? 'bg-indigo-600 text-white shadow' : 'text-slate-400 hover:text-white'
            }`}
          >
            Create Account
          </button>
        </div>

        {error && (
          <div className="mt-5 flex items-start gap-2.5 bg-rose-500/10 border border-rose-500/30 text-rose-300 text-sm p-3.5 rounded-xl">
            <AlertCircle className="w-4 h-4 mt-0.5 shrink-0" />
            <span>{error}</span>
          </div>
        )}

        {/* RETURNING USER PASSWORD LOGIN */}
        {mode === 'login' && (
          <form onSubmit={handlePasswordLogin} className="mt-6 space-y-4">
            <div>
              <label className="block text-xs font-medium text-slate-400 mb-1.5">
                Email Address
              </label>
              <div className="relative">
                <Mail className="w-4 h-4 text-slate-500 absolute left-3.5 top-3.5" />
                <input
                  type="email"
                  required
                  value={loginEmail}
                  onChange={(e) => setLoginEmail(e.target.value)}
                  placeholder="you@example.com"
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-3 sm:py-2.5 text-white text-base sm:text-sm focus:outline-none focus:border-indigo-500"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-medium text-slate-400 mb-1.5">
                Password
              </label>
              <div className="relative">
                <Lock className="w-4 h-4 text-slate-500 absolute left-3.5 top-3.5" />
                <input
                  type="password"
                  required
                  value={loginPassword}
                  onChange={(e) => setLoginPassword(e.target.value)}
                  placeholder="••••••••"
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-3 sm:py-2.5 text-white text-base sm:text-sm focus:outline-none focus:border-indigo-500"
                />
              </div>
            </div>

            <button
              type="submit"
              disabled={loading}
              className="w-full bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold py-3 rounded-xl shadow-lg shadow-indigo-600/20 transition cursor-pointer text-sm"
            >
              {loading ? 'Signing in...' : 'Sign In'}
            </button>
          </form>
        )}

        {/* 2-STEP SIGNUP: 1. REAL EMAIL OTP -> 2. ACCOUNT & MOBILE */}
        {mode === 'signup' && (
          <div className="mt-6">
            <div className="flex items-center justify-between text-xs text-slate-400 mb-6 px-2">
              <span className={signupStep >= 1 ? 'text-indigo-400 font-semibold' : ''}>1. Verify Email</span>
              <span className="h-px flex-1 bg-slate-800 mx-3" />
              <span className={signupStep >= 2 ? 'text-indigo-400 font-semibold' : ''}>2. Account &amp; Mobile</span>
            </div>

            {/* STEP 1: REAL EMAIL OTP VERIFICATION (VIA BREVO) */}
            {signupStep === 1 && !emailOtpSent && (
              <form onSubmit={handleSendEmailOtp} className="space-y-4">
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">
                    Email Address
                  </label>
                  <div className="relative">
                    <Mail className="w-4 h-4 text-slate-500 absolute left-3.5 top-3.5" />
                    <input
                      type="email"
                      required
                      value={regEmail}
                      onChange={(e) => setRegEmail(e.target.value)}
                      placeholder="you@gmail.com"
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-3 sm:py-2.5 text-white text-base sm:text-sm focus:outline-none focus:border-indigo-500"
                    />
                  </div>
                </div>
                <button
                  type="submit"
                  disabled={loading}
                  className="w-full bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold py-3 rounded-xl shadow-lg shadow-indigo-600/20 transition cursor-pointer text-sm"
                >
                  {loading ? 'Sending Verification Code...' : 'Send Verification Code'}
                </button>
              </form>
            )}

            {signupStep === 1 && emailOtpSent && (
              <form onSubmit={handleVerifyEmailOtp} className="space-y-4">
                <div className="flex items-center gap-2 bg-indigo-500/10 border border-indigo-500/30 text-indigo-300 text-xs p-3 rounded-xl">
                  <Mail className="w-4 h-4 shrink-0" />
                  <span>{infoMessage || `Enter the 6-digit code sent to ${regEmail}`}</span>
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">
                    6-Digit Verification Code
                  </label>
                  <div className="relative">
                    <KeyRound className="w-4 h-4 text-slate-500 absolute left-3.5 top-3.5" />
                    <input
                      type="text"
                      required
                      maxLength={6}
                      value={emailOtpCode}
                      onChange={(e) => setEmailOtpCode(e.target.value)}
                      placeholder="123456"
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-3 sm:py-2.5 text-white font-mono tracking-widest text-base sm:text-sm focus:outline-none focus:border-indigo-500"
                    />
                  </div>
                </div>
                <div className="flex gap-2">
                  <button
                    type="button"
                    onClick={() => { setEmailOtpSent(false); setError(''); setInfoMessage(''); }}
                    className="px-4 py-3 bg-slate-800 hover:bg-slate-700 text-slate-300 text-sm rounded-xl transition cursor-pointer"
                  >
                    Change Email
                  </button>
                  <button
                    type="submit"
                    disabled={loading}
                    className="flex-1 bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold py-3 rounded-xl transition cursor-pointer text-sm"
                  >
                    {loading ? 'Verifying...' : 'Verify Email'}
                  </button>
                </div>
              </form>
            )}

            {/* STEP 2: COMPLETE ACCOUNT & MOBILE NUMBER */}
            {signupStep === 2 && (
              <form onSubmit={handleCompleteRegistration} className="space-y-4">
                <div className="flex items-center gap-2 bg-emerald-500/10 border border-emerald-500/30 text-emerald-300 text-xs p-3 rounded-xl">
                  <CheckCircle2 className="w-4 h-4 shrink-0" />
                  <span><strong>{regEmail}</strong> verified! Complete your details below.</span>
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">
                    Full Name
                  </label>
                  <div className="relative">
                    <UserPlus className="w-4 h-4 text-slate-500 absolute left-3.5 top-3.5" />
                    <input
                      type="text"
                      required
                      value={fullName}
                      onChange={(e) => setFullName(e.target.value)}
                      placeholder="Anmol Mishra"
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-3 sm:py-2.5 text-white text-base sm:text-sm focus:outline-none focus:border-indigo-500"
                    />
                  </div>
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">
                    Mobile Number
                  </label>
                  <div className="relative">
                    <Phone className="w-4 h-4 text-slate-500 absolute left-3.5 top-3.5" />
                    <input
                      type="tel"
                      required
                      value={phoneNumber}
                      onChange={(e) => setPhoneNumber(e.target.value)}
                      placeholder="+919876543210"
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-3 sm:py-2.5 text-white text-base sm:text-sm focus:outline-none focus:border-indigo-500"
                    />
                  </div>
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">
                    Password
                  </label>
                  <div className="relative">
                    <Lock className="w-4 h-4 text-slate-500 absolute left-3.5 top-3.5" />
                    <input
                      type="password"
                      required
                      minLength={6}
                      value={regPassword}
                      onChange={(e) => setRegPassword(e.target.value)}
                      placeholder="Minimum 6 characters"
                      className="w-full bg-slate-950 border border-slate-800 rounded-xl pl-10 pr-4 py-3 sm:py-2.5 text-white text-base sm:text-sm focus:outline-none focus:border-indigo-500"
                    />
                  </div>
                </div>
                <button
                  type="submit"
                  disabled={loading}
                  className="w-full bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold py-3 rounded-xl transition cursor-pointer text-sm"
                >
                  {loading ? 'Creating Account...' : 'Create Account'}
                </button>
              </form>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
