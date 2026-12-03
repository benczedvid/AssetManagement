export interface RequestServiceDeskNoteRetryRequest {
  outboxId: string;
  processingOperationId: string;
  comment: string;
}
