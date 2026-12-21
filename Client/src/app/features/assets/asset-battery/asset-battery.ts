import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { AssetApi } from '../data-access/asset-api';
import {
  AssetBatteryDay,
  AssetBatteryResponse,
  BATTERY_CHARGING_STATE_LABELS,
  BATTERY_DECOMMISSION_LABELS,
  BATTERY_HEALTH_LABELS,
  BATTERY_POWER_SOURCE_LABELS,
  BatteryCycleCountSource,
} from '../models/asset-battery';

/** The selectable chart periods, in days. */
export const BATTERY_PERIODS = [30, 90, 365] as const;

export type BatteryPeriod = (typeof BATTERY_PERIODS)[number];

interface ChartPoint {
  readonly x: number;
  readonly y: number;
  readonly label: string;
}

/** The size of the SVG chart in its own units; it scales to the width of the card. */
const CHART = { width: 640, height: 220, left: 36, right: 12, top: 12, bottom: 28 } as const;

/**
 * The battery section of the asset details page: the latest status reported by the
 * device agent app and a chart of the battery health and the daily charge range.
 *
 * The chart is drawn as plain SVG, so no chart library is needed.
 */
@Component({
  selector: 'app-asset-battery',
  standalone: true,
  imports: [DatePipe, DecimalPipe],
  templateUrl: './asset-battery.html',
})
export class AssetBattery {
  private readonly assetApi = inject(AssetApi);

  readonly assetId = input.required<string>();

  readonly periods = BATTERY_PERIODS;
  readonly period = signal<BatteryPeriod>(90);
  readonly data = signal<AssetBatteryResponse | null>(null);
  readonly isLoading = signal(false);
  readonly loadError = signal<string | null>(null);

  readonly chart = CHART;
  readonly gridLines = [0, 25, 50, 75, 100].map((value) => ({ value, y: this.toY(value) }));

  readonly latest = computed(() => this.data()?.latest ?? null);
  readonly days = computed(() => this.data()?.days ?? []);
  readonly hasHealthPercent = computed(() => this.days().some((day) => day.healthPercent !== null));

  readonly healthPoints = computed(() =>
    this.toPoints(this.days(), (day) => day.healthPercent, (value) => `Akku állapot: ${value}%`),
  );

  readonly levelBand = computed(() => {
    const points = this.days()
      .filter((day) => day.minimumLevelPercent !== null && day.maximumLevelPercent !== null)
      .map((day) => ({
        x: this.toX(day.date),
        top: this.toY(day.maximumLevelPercent!),
        bottom: this.toY(day.minimumLevelPercent!),
      }));

    if (points.length === 0) {
      return null;
    }

    const upper = points.map((point) => `${point.x},${point.top}`);
    const lower = [...points].reverse().map((point) => `${point.x},${point.bottom}`);

    return [...upper, ...lower].join(' ');
  });

  readonly minimumLevelPoints = computed(() =>
    this.toPoints(this.days(), (day) => day.minimumLevelPercent, (value) => `Napi legalacsonyabb töltöttség: ${value}%`),
  );

  readonly xLabels = computed(() => {
    const days = this.period();
    const today = this.today();

    return [days - 1, Math.floor((days - 1) / 2), 0].map((offset) => {
      const date = this.addDays(today, -offset);

      return { x: this.toX(date), text: date.slice(5).replace('-', '.') + '.' };
    });
  });

  readonly chargingStateLabels = BATTERY_CHARGING_STATE_LABELS;
  readonly powerSourceLabels = BATTERY_POWER_SOURCE_LABELS;
  readonly healthLabels = BATTERY_HEALTH_LABELS;
  readonly decommissionLabels = BATTERY_DECOMMISSION_LABELS;

  constructor() {
    effect(() => this.load(this.assetId(), this.period()));
  }

  selectPeriod(period: BatteryPeriod): void {
    this.period.set(period);
  }

  reload(): void {
    this.load(this.assetId(), this.period());
  }

  cycleCountNote(source: BatteryCycleCountSource | null): string {
    switch (source) {
      case 'Vendor':
        return 'gyártói adat';
      case 'Android':
        return 'Android adat';
      case 'Estimated':
        return 'becsült: összes töltés / névleges kapacitás';
      default:
        return '';
    }
  }

  /** Adds the UTC marker to a server time that was sent without it. */
  utc(value: string): string {
    return /[zZ]|[+-]\d{2}:\d{2}$/.test(value) ? value : `${value}Z`;
  }

  polyline(points: readonly ChartPoint[]): string {
    return points.map((point) => `${point.x},${point.y}`).join(' ');
  }

  private load(assetId: string, days: number): void {
    this.isLoading.set(true);
    this.loadError.set(null);

    this.assetApi.getBattery(assetId, days).subscribe({
      next: (response) => {
        this.data.set(response);
        this.isLoading.set(false);
      },
      error: () => {
        this.loadError.set('Az akkumulátor-adatok betöltése nem sikerült.');
        this.isLoading.set(false);
      },
    });
  }

  private toPoints(
    days: readonly AssetBatteryDay[],
    value: (day: AssetBatteryDay) => number | null,
    label: (value: number) => string,
  ): ChartPoint[] {
    return days
      .filter((day) => value(day) !== null)
      .map((day) => ({
        x: this.toX(day.date),
        y: this.toY(value(day)!),
        label: `${day.date.replaceAll('-', '.')}. – ${label(value(day)!)}`,
      }));
  }

  private toX(date: string): number {
    const days = this.period();
    const first = this.addDays(this.today(), -(days - 1));
    const index = (Date.parse(date) - Date.parse(first)) / 86_400_000;
    const plotWidth = CHART.width - CHART.left - CHART.right;

    return CHART.left + (days <= 1 ? 0 : (index / (days - 1)) * plotWidth);
  }

  private toY(percent: number): number {
    const plotHeight = CHART.height - CHART.top - CHART.bottom;

    return CHART.top + plotHeight - (Math.max(0, Math.min(100, percent)) / 100) * plotHeight;
  }

  /** Today's date (yyyy-MM-dd) in Budapest, the time zone of the daily series. */
  private today(): string {
    return new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Budapest' }).format(new Date());
  }

  private addDays(date: string, days: number): string {
    const value = new Date(`${date}T00:00:00Z`);
    value.setUTCDate(value.getUTCDate() + days);

    return value.toISOString().slice(0, 10);
  }
}
