import { Address } from "../../../../shared/models/address-model";

export interface UpdateStoreRequest {
  readonly name: string;
  readonly address: Address;
}
