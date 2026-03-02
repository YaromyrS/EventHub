import { HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';

interface AppHttpError {
  status?: number;
  error?: unknown;
  detail?: string;
  errors?: Record<string, string[]>;
  userMessage?: string;
}

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  return next(req).pipe(
    catchError((error) => {
      if (error.status === 0) {
        console.error('Network error — API may be unreachable:', error);
        const networkError: AppHttpError = {
          ...error,
          userMessage: 'Unable to reach the server. Check your connection and try again.'
        };
        return throwError(() => networkError);
      } else {
        console.error(`HTTP error ${error.status}:`, error.error);
      }
      return throwError(() => error);
    })
  );
};
