import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { ServiceDeskApi } from '../data-access/service-desk-api';
import { ServiceDeskSyncOperationItem } from '../models/get-service-desk-sync-operations-response';
import { ServiceDeskReconciliationOperation, ServiceDeskReconciliationOutcome } from '../models/resolve-service-desk-reconciliation-request';
import { ServiceDeskDashboard } from './service-desk-dashboard';

describe('ServiceDeskDashboard', () => {
  let component: ServiceDeskDashboard;
  let fixture: ComponentFixture<ServiceDeskDashboard>;
  let api: jasmine.SpyObj<ServiceDeskApi>;

  const failedNote: ServiceDeskSyncOperationItem = {
    outboxId: 'o1',
    serviceCaseId: 's1',
    serviceCaseEventId: 'e1',
    operationType: 'NoteCreation',
    status: 'Failed',
    processingOperationId: 'p1',
    externalIdentifier: null,
    createdAtUtc: '2026-12-01T10:00:00Z',
    processingStartedAtUtc: null,
    processedAtUtc: '2026-12-01T10:05:00Z',
    error: 'Timeout',
    serviceCaseNumber: 'SC-1',
  };

  beforeEach(async () => {
    api = jasmine.createSpyObj<ServiceDeskApi>('ServiceDeskApi', ['getOperations', 'resolveReconciliation', 'requestNoteRetry']);
    api.getOperations.and.returnValue(of({ items: [failedNote] }));
    api.requestNoteRetry.and.returnValue(of({ outboxId: 'o1', requestedAtUtc: '2026-12-03T00:00:00Z' }));
    api.resolveReconciliation.and.returnValue(of({
      operation: ServiceDeskReconciliationOperation.NoteCreation,
      outboxId: 'o1',
      outcome: ServiceDeskReconciliationOutcome.Failed,
      verifiedAtUtc: '2026-12-03T00:00:00Z',
    }));

    await TestBed.configureTestingModule({
      imports: [ServiceDeskDashboard],
      providers: [
        { provide: ServiceDeskApi, useValue: api },
      ],
    })
    .compileComponents();

    fixture = TestBed.createComponent(ServiceDeskDashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('offers resend only for failed notes without an external identifier', () => {
    expect(component.canRetry(failedNote)).toBeTrue();
    expect(component.canRetry({ ...failedNote, status: 'RequiresReconciliation' })).toBeFalse();
    expect(component.canRetry({ ...failedNote, externalIdentifier: 'N-1' })).toBeFalse();
    expect(component.canRetry({ ...failedNote, processingOperationId: null })).toBeFalse();
    expect(component.canRetry({ ...failedNote, operationType: 'RequestCreation' })).toBeFalse();
  });

  it('renders the resend button for a failed note', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Újraküldés');
  });

  it('does not request a resend without a comment', () => {
    component.openRetry(failedNote);
    component.retryComment = '   ';
    component.submitRetry();

    expect(api.requestNoteRetry).not.toHaveBeenCalled();
  });

  it('requests a resend and reloads the operations', () => {
    component.openRetry(failedNote);
    component.retryComment = ' ServiceDesk újra elérhető ';
    component.submitRetry();

    expect(api.requestNoteRetry).toHaveBeenCalledWith({
      outboxId: 'o1',
      processingOperationId: 'p1',
      comment: 'ServiceDesk újra elérhető',
    });
    expect(component.retryOperation()).toBeNull();
    expect(api.getOperations).toHaveBeenCalledTimes(2);
  });

  it('reconciles a note as failed so it can be resent', () => {
    const note = { ...failedNote, status: 'RequiresReconciliation' as const };

    component.openReconciliation(note);
    component.reconciliationOutcome = ServiceDeskReconciliationOutcome.Failed;
    component.verificationComment = 'Nem jött létre';
    component.submitReconciliation();

    expect(api.resolveReconciliation).toHaveBeenCalledWith(jasmine.objectContaining({
      operation: ServiceDeskReconciliationOperation.NoteCreation,
      outcome: ServiceDeskReconciliationOutcome.Failed,
      serviceDeskNoteId: null,
      serviceDeskRequestId: null,
    }));
  });

  it('requires the note identifier when a note is reconciled as completed', () => {
    const note = { ...failedNote, status: 'RequiresReconciliation' as const };

    component.openReconciliation(note);
    component.reconciliationOutcome = ServiceDeskReconciliationOutcome.Completed;
    component.verificationComment = 'Létrejött';
    component.submitReconciliation();
    expect(api.resolveReconciliation).not.toHaveBeenCalled();

    component.verifiedNoteId = 'N-42';
    component.submitReconciliation();
    expect(api.resolveReconciliation).toHaveBeenCalledWith(jasmine.objectContaining({
      operation: ServiceDeskReconciliationOperation.NoteCreation,
      serviceDeskNoteId: 'N-42',
    }));
  });
});
