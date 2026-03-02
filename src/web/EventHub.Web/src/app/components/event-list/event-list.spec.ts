import { TestBed } from '@angular/core/testing';
import { of, Subject } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { EventList } from './event-list';
import { EventType } from '../../models/event.model';

describe('EventList', () => {
  const pagedResult = {
    items: [
      {
        id: 'id-1',
        userId: 'user-1',
        type: EventType.Click,
        description: 'desc',
        createdAt: new Date().toISOString()
      }
    ],
    totalCount: 1,
    page: 1,
    pageSize: 20
  };

  const setup = () => {
    const eventCreated$ = new Subject<void>();
    const getEvents = vi.fn().mockReturnValue(of(pagedResult));
    let component!: EventList;

    TestBed.runInInjectionContext(() => {
      component = new EventList({
        eventCreated$,
        getEvents
      } as any);
    });

    component.ngOnInit();

    return {
      component,
      getEvents,
      eventCreated$
    };
  };

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should expose page size options as 10, 20, 50', () => {
    const { component } = setup();
    expect(component.pageSizeOptions).toEqual([10, 20, 50]);
  });

  it('should reload immediately on type/date filter changes', () => {
    const { component, getEvents } = setup();

    const initialCalls = getEvents.mock.calls.length;

    component.onTypeChange(EventType.Purchase);
    component.onFromDateChange('2026-01-01T00:00');
    component.onToDateChange('2026-01-31T23:59');

    expect(getEvents.mock.calls.length).toBe(initialCalls + 3);
  });

  it('should debounce userId filter refresh by 300ms', () => {
    vi.useFakeTimers();
    const { component, getEvents } = setup();

    const initialCalls = getEvents.mock.calls.length;

    component.onUserIdChange('user-99');
    vi.advanceTimersByTime(299);
    expect(getEvents.mock.calls.length).toBe(initialCalls);

    vi.advanceTimersByTime(1);
    expect(getEvents.mock.calls.length).toBe(initialCalls + 1);
  });
});
