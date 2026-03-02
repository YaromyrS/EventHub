import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { errorInterceptor } from './error.interceptor';

describe('errorInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting()
      ]
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should attach userMessage for network errors', () => {
    let capturedError: any = null;

    httpClient.get('/api/events').subscribe({
      error: (error) => {
        capturedError = error;
      }
    });

    const req = httpMock.expectOne('/api/events');
    req.error(new ProgressEvent('error'));

    expect(capturedError?.userMessage).toBe('Unable to reach the server. Check your connection and try again.');
  });

  it('should rethrow non-network errors unchanged', () => {
    let capturedStatus: number | undefined;

    httpClient.get('/api/events').subscribe({
      error: (error) => {
        capturedStatus = error.status;
      }
    });

    const req = httpMock.expectOne('/api/events');
    req.flush({ detail: 'bad request' }, { status: 400, statusText: 'Bad Request' });

    expect(capturedStatus).toBe(400);
  });
});
