import { httpRequest } from '../api/httpClient';

export const authService = {
  loginCustomer: (email, password) =>
    httpRequest('/api/auth/login', {
      method: 'POST',
      body: { email, password },
      skipAuthRedirect: true,
    }),

  sendEmailOtp: (email) =>
    httpRequest('/api/auth/send-email-otp', {
      method: 'POST',
      body: { email },
      skipAuthRedirect: true,
    }),

  verifyEmailOtp: (email, otpCode) =>
    httpRequest('/api/auth/verify-email-otp', {
      method: 'POST',
      body: { email, otp: otpCode },
      skipAuthRedirect: true,
    }),

  registerCustomer: ({ emailVerificationToken, fullName, phoneNumber, password }) =>
    httpRequest('/api/auth/register', {
      method: 'POST',
      body: { emailVerificationToken, fullName, phoneNumber, password },
      skipAuthRedirect: true,
    }),

  loginAdmin: (email, password) =>
    httpRequest('/api/auth/admin/login', {
      method: 'POST',
      body: { email, password },
      skipAuthRedirect: true,
    }),
};
