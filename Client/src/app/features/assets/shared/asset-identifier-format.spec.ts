import {
  formatMacAddress,
  IMEI_PATTERN,
  MAC_ADDRESS_PATTERN,
  normalizeStoredMacAddress,
} from './asset-identifier-format';

describe('asset identifier format', () => {
  it('accepts only the AA:BB:CC:DD:EE:FF form or an empty MAC address', () => {
    expect(MAC_ADDRESS_PATTERN.test('74:5D:22:3A:76:C7')).toBeTrue();
    expect(MAC_ADDRESS_PATTERN.test('')).toBeTrue();
    expect(MAC_ADDRESS_PATTERN.test('74:5D:22:3A:76')).toBeFalse();
    expect(MAC_ADDRESS_PATTERN.test('74-5D-22-3A-76-C7')).toBeFalse();
    expect(MAC_ADDRESS_PATTERN.test('74:5d:22:3a:76:c7')).toBeFalse();
  });

  it('accepts exactly 15 digits or an empty IMEI', () => {
    expect(IMEI_PATTERN.test('356938035643809')).toBeTrue();
    expect(IMEI_PATTERN.test('')).toBeTrue();
    expect(IMEI_PATTERN.test('35693803564380')).toBeFalse();
    expect(IMEI_PATTERN.test('35693803564380A')).toBeFalse();
  });

  it('formats typed text into colon-separated upper-case pairs', () => {
    expect(formatMacAddress('745d223a76c7')).toBe('74:5D:22:3A:76:C7');
    expect(formatMacAddress('74-5d-22')).toBe('74:5D:22');
    expect(formatMacAddress('74:5D:22:3A:76:C7:99')).toBe('74:5D:22:3A:76:C7');
  });

  it('normalizes a stored MAC address only when it is a MAC address', () => {
    expect(normalizeStoredMacAddress('74-5d-22-3a-76-c7')).toBe('74:5D:22:3A:76:C7');
    expect(normalizeStoredMacAddress(null)).toBe('');
    expect(normalizeStoredMacAddress('N/A')).toBe('N/A');
  });
});
