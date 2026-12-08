/** The outcome of a request to ring a device through the MDM system. */
export type MdmRingOutcome = 'Sent' | 'NotConfigured' | 'DeviceNotFound' | 'NotSupported' | 'Failed';

/** The result of ringing the device of an asset (POST /assets/{id}/mdm/ring). */
export interface RingAssetDeviceResponse {
  readonly assetId: string;
  readonly provider: string;
  readonly outcome: MdmRingOutcome;
  /** A message that can be shown to the user as it is. */
  readonly message: string;
  readonly deviceName: string | null;
  readonly operatingSystem: string | null;
  readonly requestedAtUtc: string;
}
