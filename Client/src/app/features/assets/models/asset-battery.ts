/** Whether the battery is charging (Android BatteryManager.EXTRA_STATUS). */
export type BatteryChargingState = 'Unknown' | 'Charging' | 'Discharging' | 'NotCharging' | 'Full';

/** The power source the device is plugged into. */
export type BatteryPowerSource = 'Unknown' | 'None' | 'Ac' | 'Usb' | 'Wireless' | 'Dock';

/** The general battery health reported by Android. */
export type BatteryHealth = 'Unknown' | 'Good' | 'Overheat' | 'Dead' | 'OverVoltage' | 'Failure' | 'Cold';

/** The Zebra decommission status of the battery. */
export type BatteryDecommissionStatus = 'Good' | 'Decommissioned' | 'Unknown';

/** Where the cycle count comes from. */
export type BatteryCycleCountSource = 'Vendor' | 'Android' | 'Estimated';

/** One battery reading sent by the device agent app. */
export interface AssetBatteryReading {
  readonly recordedAtUtc: string;
  readonly receivedAtUtc: string;
  readonly levelPercent: number | null;
  readonly chargingState: BatteryChargingState;
  readonly powerSource: BatteryPowerSource;
  readonly health: BatteryHealth;
  readonly temperatureCelsius: number | null;
  readonly voltageMillivolts: number | null;
  readonly healthPercent: number | null;
  readonly cycleCount: number | null;
  readonly cycleCountSource: BatteryCycleCountSource | null;
  readonly ratedCapacityMah: number | null;
  readonly presentCapacityMah: number | null;
  readonly presentChargeMah: number | null;
  readonly decommissionStatus: BatteryDecommissionStatus | null;
  readonly batterySerialNumber: string | null;
  readonly batteryPartNumber: string | null;
  readonly batteryManufactureDate: string | null;
  readonly deviceManufacturer: string | null;
  readonly deviceModel: string | null;
  readonly agentVersion: string | null;
}

/** The battery data of one day. */
export interface AssetBatteryDay {
  /** The day, yyyy-MM-dd (Budapest time). */
  readonly date: string;
  readonly readingCount: number;
  readonly minimumLevelPercent: number | null;
  readonly maximumLevelPercent: number | null;
  readonly healthPercent: number | null;
  readonly cycleCount: number | null;
  readonly maximumTemperatureCelsius: number | null;
}

/** GET /assets/{id}/battery */
export interface AssetBatteryResponse {
  readonly assetId: string;
  readonly latest: AssetBatteryReading | null;
  readonly days: readonly AssetBatteryDay[];
}

export const BATTERY_CHARGING_STATE_LABELS: Readonly<Record<BatteryChargingState, string>> = {
  Unknown: 'Ismeretlen',
  Charging: 'Töltődik',
  Discharging: 'Használatban (merül)',
  NotCharging: 'Nem töltődik',
  Full: 'Feltöltve',
};

export const BATTERY_POWER_SOURCE_LABELS: Readonly<Record<BatteryPowerSource, string>> = {
  Unknown: 'Ismeretlen',
  None: 'Nincs csatlakoztatva',
  Ac: 'Hálózati töltő / bölcső',
  Usb: 'USB',
  Wireless: 'Vezeték nélküli',
  Dock: 'Dokkoló',
};

export const BATTERY_HEALTH_LABELS: Readonly<Record<BatteryHealth, string>> = {
  Unknown: 'Ismeretlen',
  Good: 'Jó',
  Overheat: 'Túlmelegedett',
  Dead: 'Tönkrement',
  OverVoltage: 'Túlfeszültség',
  Failure: 'Hiba',
  Cold: 'Túl hideg',
};

export const BATTERY_DECOMMISSION_LABELS: Readonly<Record<BatteryDecommissionStatus, string>> = {
  Good: 'Megfelelő',
  Decommissioned: 'Cserére szorul',
  Unknown: 'Ismeretlen',
};
