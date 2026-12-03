import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../environments/environment';

import { ApplicationUserListItem } from '../models/application-user-list-item';
import { ApplicationUserDetails } from '../models/application-user-details';

@Injectable({
  providedIn: 'root',
})
export class ApplicationUsersApi {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.api.baseUrl}/users`;

  getList(): Observable<ApplicationUserListItem[]> {
    return this.http.get<ApplicationUserListItem[]>(
      this.baseUrl,
    );
  }

  /** Every user, including the inactive ones, for asset assignment (requires Assets.Manage). */
  getAssignable(): Observable<ApplicationUserListItem[]> {
    return this.http.get<ApplicationUserListItem[]>(
      `${this.baseUrl}/assignable`,
    );
  }

  /** A user with the assets assigned to the user (requires Users.Manage). */
  getDetails(userId: string): Observable<ApplicationUserDetails> {
    return this.http.get<ApplicationUserDetails>(
      `${this.baseUrl}/${userId}`,
    );
  }

  /** Every user, including the inactive ones (requires Users.Manage). */
  getAllIncludingInactive(): Observable<ApplicationUserListItem[]> {
    return this.http.get<ApplicationUserListItem[]>(
      `${this.baseUrl}/all`,
    );
  }
}