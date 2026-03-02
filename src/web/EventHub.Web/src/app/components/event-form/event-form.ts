import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  ReactiveFormsModule,
  FormBuilder,
  FormGroup,
  Validators,
  AbstractControl,
  ValidationErrors
} from '@angular/forms';
import { EventService } from '../../services/event.service';
import { EventType, CreateEventRequest } from '../../models/event.model';

@Component({
  selector: 'app-event-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './event-form.html',
  styleUrls: ['./event-form.scss']
})
export class EventForm implements OnInit {
  form: FormGroup;
  initializing = signal(true);
  submitting = signal(false);
  successMessage = signal<string | null>(null);
  errorMessage = signal<string | null>(null);

  eventTypes = Object.values(EventType);

  private static readonly notBlank = (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (typeof value !== 'string') {
      return null;
    }

    return value.trim().length > 0 ? null : { blank: true };
  };

  constructor(
    private readonly fb: FormBuilder,
    private readonly eventService: EventService
  ) {
    this.form = this.fb.group({
      userId: ['', [Validators.required, EventForm.notBlank, Validators.maxLength(200)]],
      type: ['', [Validators.required]],
      description: ['', [Validators.required, EventForm.notBlank, Validators.maxLength(2000)]]
    });
  }

  ngOnInit(): void {
    this.initializeForm();
  }

  private initializeForm(): void {
    Promise.resolve().finally(() => this.initializing.set(false));
  }

  get userId() {
    return this.form.get('userId')!;
  }

  get type() {
    return this.form.get('type')!;
  }

  get description() {
    return this.form.get('description')!;
  }

  getEventTypeLabel(type: EventType): string {
    return type.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  onSubmit(): void {
    if (this.submitting()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.successMessage.set(null);
    this.errorMessage.set(null);

    const request: CreateEventRequest = {
      userId: this.userId.value.trim(),
      type: this.type.value,
      description: this.description.value.trim()
    };

    this.eventService.createEvent(request).subscribe({
      next: (response) => {
        this.successMessage.set(
          `Event created successfully (ID: ${response.id})`
        );
        this.form.reset({
          userId: '',
          type: '',
          description: ''
        });
        this.form.markAsPristine();
        this.form.markAsUntouched();
        this.submitting.set(false);
      },
      error: (err) => {
        if (err.userMessage) {
          this.errorMessage.set(err.userMessage);
        } else if (err.status === 400 && err.error?.errors) {
          const messages = Object.values(err.error.errors).flat().join('; ');
          this.errorMessage.set(`Validation error: ${messages}`);
        } else if (err.status === 400 && err.error?.detail) {
          this.errorMessage.set(err.error.detail);
        } else {
          this.errorMessage.set(
            'Failed to create event. Please try again.'
          );
        }
        this.submitting.set(false);
      }
    });
  }
}
