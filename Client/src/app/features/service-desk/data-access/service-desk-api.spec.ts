import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../../environments/environment';
import {
  ServiceDeskReconciliationOperation,
  ServiceDeskReconciliationOutcome,
} from '../models/resolve-service-desk-reconciliation-request';
import { ServiceDeskApi } from './service-desk-api';

describe('ServiceDeskApi', () => {
  let service: ServiceDeskApi;
  let httpTesting: HttpTestingController;
  const baseUrl = `${environment.api.baseUrl}/service-desk`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(ServiceDeskApi);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTesting.verify());

  it('resolves a reconciliation with POST to operations/reconcile', () => {
    const body = {
      operation: ServiceDeskReconciliationOperation.NoteCreation,
      outboxId: 'o1',
      processingOperationId: 'p1',
      outcome: ServiceDeskReconciliationOutcome.Failed,
      serviceDeskRequestId: null,
      verificationComment: 'ellenőrizve',
      serviceDeskNoteId: null,
    };

    service.resolveReconciliation(body).subscribe();

    const request = httpTesting.expectOne(`${baseUrl}/operations/reconcile`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    request.flush({});
  });

  it('requests a note retry with POST to notes/retry', () => {
    const body = { outboxId: 'o1', processingOperationId: 'p1', comment: 'újra' };

    service.requestNoteRetry(body).subscribe();

    const request = httpTesting.expectOne(`${baseUrl}/notes/retry`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    request.flush({ outboxId: 'o1', requestedAtUtc: '2026-12-03T00:00:00Z' });
  });
});
