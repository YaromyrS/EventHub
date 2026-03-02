import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { of } from 'rxjs';
import { EventService } from './event.service';
import { CreateEventRequest, EventType } from '../models/event.model';

describe('EventService', () => {
  let service: EventService;
  let httpClientMock: {
    post: ReturnType<typeof vi.fn>;
    get: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    httpClientMock = {
      post: vi.fn(),
      get: vi.fn()
    };

    service = new EventService(httpClientMock as any);
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it('should create event and emit eventCreated notification', () => {
    const request: CreateEventRequest = {
      userId: 'user-1',
      type: EventType.Click,
      description: 'clicked'
    };

    let notified = false;
    service.eventCreated$.subscribe(() => {
      notified = true;
    });

    httpClientMock.post.mockReturnValue(of({ id: 'evt-1', message: 'ok' }));

    let actualResponseId = '';
    service.createEvent(request).subscribe((response) => {
      actualResponseId = response.id;
    });

    expect(httpClientMock.post).toHaveBeenCalledWith('/api/events', request);

    expect(actualResponseId).toBe('evt-1');
    expect(notified).toBe(true);
  });

  it('should throw on invalid create event response shape', () => {
    const request: CreateEventRequest = {
      userId: 'user-1',
      type: EventType.PageView,
      description: 'viewed'
    };

    httpClientMock.post.mockReturnValue(of({ id: 42 }));

    let thrownMessage = '';
    service.createEvent(request).subscribe({
      error: (error: Error) => {
        thrownMessage = error.message;
      }
    });

    expect(thrownMessage).toBe('Unexpected response format from create event API.');
  });

  it('should send filter values as query params for getEvents', () => {
    httpClientMock.get.mockReturnValue(of({ items: [], totalCount: 0, page: 2, pageSize: 50 }));

    service.getEvents({
      type: EventType.Purchase,
      userId: 'user-2',
      fromDate: '2026-01-01T00:00',
      toDate: '2026-01-02T00:00',
      sortBy: 'userId',
      sortDescending: false,
      page: 2,
      pageSize: 50
    }).subscribe();

    const getCall = httpClientMock.get.mock.calls[0];
    expect(getCall[0]).toBe('/api/events');

    const params = getCall[1].params;
    expect(params.get('type')).toBe('Purchase');
    expect(params.get('userId')).toBe('user-2');
    expect(params.get('fromDate')).toBe('2026-01-01T00:00');
    expect(params.get('toDate')).toBe('2026-01-02T00:00');
    expect(params.get('sortBy')).toBe('userId');
    expect(params.get('sortDescending')).toBe('false');
    expect(params.get('page')).toBe('2');
    expect(params.get('pageSize')).toBe('50');
  });
});
