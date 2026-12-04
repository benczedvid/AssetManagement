import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../../environments/environment';
import { InventoriesApi } from './inventories-api';

describe('InventoriesApi', () => {
  let service: InventoriesApi;
  let httpTesting: HttpTestingController;
  const baseUrl = `${environment.api.baseUrl}/inventories`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(InventoriesApi);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTesting.verify());

  it('sends only the given list filters', () => {
    service.getList({ storeId: 's1', status: 'Submitted', type: null }).subscribe();

    const request = httpTesting.expectOne(r => r.url === baseUrl);
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('storeId')).toBe('s1');
    expect(request.request.params.get('status')).toBe('Submitted');
    expect(request.request.params.has('type')).toBeFalse();
    request.flush({ items: [] });
  });

  it('requests the preview of a store', () => {
    service.getPreview('s1').subscribe();

    const request = httpTesting.expectOne(r => r.url === `${baseUrl}/preview`);
    expect(request.request.params.get('storeId')).toBe('s1');
    request.flush({});
  });

  it('starts an inventory with POST', () => {
    service.start({ storeId: 's1', type: 'It', assetTypes: null, dueDate: '2026-12-31', note: null }).subscribe();

    const request = httpTesting.expectOne(baseUrl);
    expect(request.request.method).toBe('POST');
    expect(request.request.body.dueDate).toBe('2026-12-31');
    request.flush({});
  });

  it('sends a scanned code', () => {
    service.scan('i1', '10234').subscribe();

    const request = httpTesting.expectOne(`${baseUrl}/i1/scan`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ code: '10234' });
    request.flush({});
  });

  it('marks an item with PUT and removes one with DELETE', () => {
    service.markItem('i1', 'it1', { result: 'Found', note: null }).subscribe();
    service.removeUnexpectedItem('i1', 'it2').subscribe();

    const mark = httpTesting.expectOne(`${baseUrl}/i1/items/it1`);
    expect(mark.request.method).toBe('PUT');
    mark.flush({});

    const remove = httpTesting.expectOne(`${baseUrl}/i1/items/it2`);
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
  });

  it('posts the review actions', () => {
    service.submit('i1').subscribe();
    service.approve('i1').subscribe();
    service.reopen('i1').subscribe();
    service.cancel('i1').subscribe();

    for (const action of ['submit', 'approve', 'reopen', 'cancel']) {
      const request = httpTesting.expectOne(`${baseUrl}/i1/${action}`);
      expect(request.request.method).toBe('POST');
      request.flush({});
    }
  });
});
