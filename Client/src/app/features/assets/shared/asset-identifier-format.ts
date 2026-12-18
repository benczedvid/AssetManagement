/**
 * Formats of the hardware identifiers of an asset. They match the server-side
 * validation in AssetManagement.Domain/Entities/Assets/AssetIdentifierFormat.cs.
 */

/** Empty, or six upper-case hexadecimal pairs separated by colons, e.g. AA:BB:CC:DD:EE:FF. */
export const MAC_ADDRESS_PATTERN = /^$|^([0-9A-F]{2}:){5}[0-9A-F]{2}$/;

/** Empty, or exactly 15 digits. */
export const IMEI_PATTERN = /^$|^\d{15}$/;

/**
 * Turns typed or pasted text into the AA:BB:CC:DD:EE:FF form: keeps only the
 * hexadecimal characters (at most 12), upper-cases them and puts a colon after every pair.
 */
export function formatMacAddress(value: string): string {
  const hexadecimalCharacters = value
    .toUpperCase()
    .replace(/[^0-9A-F]/g, '')
    .slice(0, 12);

  return hexadecimalCharacters.match(/.{1,2}/g)?.join(':') ?? '';
}

/**
 * Brings a stored MAC address into the AA:BB:CC:DD:EE:FF form when it is a MAC address
 * in another common notation (lower case, `-` separators). Any other value is returned
 * unchanged, so the form shows it as invalid instead of silently changing it.
 */
export function normalizeStoredMacAddress(value: string | null | undefined): string {
  if (!value) {
    return '';
  }

  const trimmedValue = value.trim();

  return /^[0-9A-Fa-f]{2}([-:]?[0-9A-Fa-f]{2}){5}$/.test(trimmedValue)
    ? formatMacAddress(trimmedValue)
    : trimmedValue;
}
