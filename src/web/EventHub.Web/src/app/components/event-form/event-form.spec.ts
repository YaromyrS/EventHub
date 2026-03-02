import { FormBuilder } from '@angular/forms';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { EventForm } from './event-form';
import { CreateEventResponse, EventType } from '../../models/event.model';

describe('EventForm', () => {
  let createEventMock: ReturnType<typeof vi.fn>;
  let component: EventForm;

  beforeEach(() => {
    createEventMock = vi.fn();
    component = new EventForm(new FormBuilder(), {
      createEvent: createEventMock
    } as any);
    component.ngOnInit();
  });

  it('should create form with required controls', () => {
    expect(component.form.get('userId')).toBeTruthy();
    expect(component.form.get('type')).toBeTruthy();
    expect(component.form.get('description')).toBeTruthy();
    expect(component.form.invalid).toBe(true);
  });

  it('should reject whitespace-only userId and description', () => {
    component.form.setValue({
      userId: '   ',
      type: EventType.Click,
      description: '   '
    });

    expect(component.form.invalid).toBe(true);
    expect(component.userId.errors?.['blank']).toBe(true);
    expect(component.description.errors?.['blank']).toBe(true);
  });

  it('should submit valid form and reset values', () => {
    const response: CreateEventResponse = {
      id: 'event-1',
      message: 'accepted'
    };

    createEventMock.mockReturnValue(of(response));

    component.form.setValue({
      userId: 'user-1',
      type: EventType.Click,
      description: 'Button clicked'
    });

    component.onSubmit();

    expect(createEventMock).toHaveBeenCalledWith({
      userId: 'user-1',
      type: EventType.Click,
      description: 'Button clicked'
    });

    expect(component.successMessage()).toContain('Event created successfully');
    expect(component.form.value).toEqual({
      userId: '',
      type: '',
      description: ''
    });
    expect(component.submitting()).toBe(false);
  });

  it('should show user-friendly message from normalized network error', () => {
    createEventMock.mockReturnValue(
      throwError(() => ({
        status: 0,
        userMessage: 'Unable to reach the server. Check your connection and try again.'
      }))
    );

    component.form.setValue({
      userId: 'user-2',
      type: EventType.PageView,
      description: 'Page viewed'
    });

    component.onSubmit();

    expect(component.errorMessage()).toBe('Unable to reach the server. Check your connection and try again.');
    expect(component.submitting()).toBe(false);
  });
});
