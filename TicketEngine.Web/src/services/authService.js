import { httpRequest } from '../api/httpClient';

export const authService = {
  loginCustomer: (email, password) =>
    httpRequest('/api/auth/login', {
      method: 'POST',
      body: { email, password },
      skipAuthRedirect: true,
    }),

  sendOtp: (phoneNumber) =>
    httpRequest('/api/auth/send-otp', {
      method: 'POST',
      body: { phoneNumber },
      skipAuthRedirect: true,
    }),

  verifyOtp: (phoneNumber, otpCode) =>
    httpRequest('/api/auth/verify-otp', {
      method: 'POST',
      body: { phoneNumber, otp: otpCode },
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

  registerCustomer: ({ registrationToken, emailVerificationToken, fullName, email, password }) =>
    httpRequest('/api/auth/register', {
      method: 'POST',
      body: { registrationToken, emailVerificationToken, fullName, email, password },
      skipAuthRedirect: true,
    }),

  loginAdmin: (email, password) =>
    httpRequest('/api/auth/admin/login', {
      method: 'POST',
      body: { email, password },
      skipAuthRedirect: true,
    }),
};
