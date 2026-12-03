import { inject } from '@angular/core';
import { RedirectFunction, Routes } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { permissionGuard } from '../auth/guards/permission.guard';
import { APPLICATION_PERMISSIONS } from '../auth/authorization/application-permission';
import { CurrentUserApi } from '../auth/current-user-api';

/** Opens the first list the current user is allowed to see. */
const redirectToFirstAllowedList: RedirectFunction = () => {
  const currentUserApi = inject(CurrentUserApi);
  const pick = () =>
    currentUserApi.hasPermission(APPLICATION_PERMISSIONS.employeesReadAll)
      ? 'employees'
      : 'application-users';

  if (currentUserApi.currentUser()) {
    return pick();
  }

  return currentUserApi.getOrCreateCurrentUser().pipe(
    map(pick),
    // The child route guard redirects to the forbidden page if needed.
    catchError(() => of('employees')),
  );
};

export const usersRoutes: Routes = [
  {
    path: '',
    loadComponent: () => import('./users-layout/users-layout').then(component => component.UsersLayout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: redirectToFirstAllowedList,
      },
      {
        path: 'employees',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.employeesReadAll,
          ],
        },
        loadComponent: () =>
          import('../employees/employee-list/employee-list').then(component => component.EmployeeList),
      },
      {
        path: 'application-users',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.usersManage,
          ],
        },
        loadComponent: () =>
          import('./application-user-list/application-user-list').then(component => component.ApplicationUserList),
      },
      {
        path: 'application-users/:id',
        canActivate: [permissionGuard],
        data: {
          permissions: [
            APPLICATION_PERMISSIONS.usersManage,
          ],
        },
        loadComponent: () =>
          import('./application-user-details/application-user-details').then(component => component.ApplicationUserDetailsPage),
      },
    ],
  },
];
