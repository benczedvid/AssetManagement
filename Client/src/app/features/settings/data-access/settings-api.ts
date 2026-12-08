import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  MdmSynchronizationStatus,
  SettingChangesPage,
  SettingSection,
  SettingSectionSummary,
  UpdateSettingSectionRequest,
} from './settings-models';

@Injectable({
  providedIn: 'root',
})
export class SettingsApi {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.api.baseUrl}/settings`;

  private readonly mdmUrl = `${environment.api.baseUrl}/mdm`;

  getSections(): Observable<SettingSectionSummary[]> {
    return this.http.get<SettingSectionSummary[]>(`${this.baseUrl}/sections`);
  }

  getSection(name: string): Observable<SettingSection> {
    return this.http.get<SettingSection>(`${this.baseUrl}/sections/${encodeURIComponent(name)}`);
  }

  updateSection(name: string, request: UpdateSettingSectionRequest): Observable<SettingSection> {
    return this.http.put<SettingSection>(`${this.baseUrl}/sections/${encodeURIComponent(name)}`, request);
  }

  runNow(name: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/sections/${encodeURIComponent(name)}/run`, null);
  }

  getMdmSynchronizationStatus(): Observable<MdmSynchronizationStatus> {
    return this.http.get<MdmSynchronizationStatus>(`${this.mdmUrl}/synchronization`);
  }

  /** Runs the Intune synchronization now and returns the new state when it finishes. */
  runMdmSynchronization(): Observable<MdmSynchronizationStatus> {
    return this.http.post<MdmSynchronizationStatus>(`${this.mdmUrl}/synchronization/run`, null);
  }

  getChanges(section: string | null, page: number, pageSize: number): Observable<SettingChangesPage> {
    let params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize);

    if (section) {
      params = params.set('section', section);
    }

    return this.http.get<SettingChangesPage>(`${this.baseUrl}/changes`, { params });
  }
}
