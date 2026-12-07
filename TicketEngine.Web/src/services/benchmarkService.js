import { httpRequest } from '../api/httpClient';

export const benchmarkService = {
  getAll: () => httpRequest('/api/admin/benchmarks'),
  create: (payload) =>
    httpRequest('/api/admin/benchmarks', {
      method: 'POST',
      body: payload,
    }),
  remove: (id) =>
    httpRequest(`/api/admin/benchmarks/${id}`, {
      method: 'DELETE',
    }),
};
