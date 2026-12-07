import { PackageDetails } from '../models/package-details';

/** A package in the "Created" state, for component tests that need a packageDetails input. */
export function createPackageDetails(overrides: Partial<PackageDetails> = {}): PackageDetails {
  return {
    id: 'package-1',
    packageNumber: 'CS-0001',
    status: 'Created',
    sourceStoreId: 'store-hq',
    sourceStoreNumber: '000',
    sourceStoreName: 'Központ',
    destinationStoreId: 'store-101',
    destinationStoreNumber: '101',
    destinationStoreName: 'Budaörs',
    courierUserId: null,
    courierUserName: null,
    comment: null,
    createdAtUtc: '2026-01-01T08:00:00Z',
    createdByUserId: 'user-1',
    dispatchedAtUtc: null,
    dispatchedByUserId: null,
    receivedAtUtc: null,
    receivedByUserId: null,
    cancelledAtUtc: null,
    cancelledByUserId: null,
    items: [],
    events: [],
    ...overrides,
  };
}
