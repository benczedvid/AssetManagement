import { ApplicationRole } from '../../auth/data-access/models/application-role';

export interface ApplicationUserListItem {
  readonly id: string;
  readonly displayName: string;
  readonly mail: string | null;
  readonly role: ApplicationRole;
  readonly storeNumber: string | null;
  readonly department: string | null;
  readonly jobTitle: string | null;
  readonly mobilePhone: string | null;
  readonly isActive: boolean;
  readonly lastLoginAtUtc: string | null;
}
