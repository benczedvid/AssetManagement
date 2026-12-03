import {
  buildFileName,
  buildLegalText,
  buildPlaceAndDate,
  buildSerialNumber,
  buildSubject,
  displayMacAddress,
  displayModel,
  HandoverDocumentAsset,
} from './handover-document-text';

function asset(overrides: Partial<HandoverDocumentAsset> = {}): HandoverDocumentAsset {
  return {
    inventoryNumber: 1042,
    assetName: 'HU-NB-1042',
    assetType: 'Notebook',
    manufacturer: 'Lenovo',
    model: 'ThinkPad E14',
    serialNumber: 'PF4KX2M9',
    macAddress: '8C:16:45:2A:9B:E1',
    wiFiMacAddress: null,
    ...overrides,
  };
}

describe('handover document text', () => {
  it('names the asset type in the subject for one asset', () => {
    expect(buildSubject('PermanentHandover', [asset()])).toBe('Notebook átadása tartós használatra');
    expect(buildSubject('TemporaryHandover', [asset({ assetType: 'DesktopComputer' })]))
      .toBe('Asztali számítógép átadása ideiglenes használatra');
    expect(buildSubject('Recapture', [asset({ assetType: 'PDT' })])).toBe('PDT visszavétel');
  });

  it('uses "Eszközök" in the subject for several assets', () => {
    expect(buildSubject('PermanentHandover', [asset(), asset()])).toBe('Eszközök átadása tartós használatra');
    expect(buildSubject('Recapture', [asset(), asset({ assetType: 'Monitor' })])).toBe('Eszközök visszavétel');
  });

  it('replaces the phone with the asset type in the legal text', () => {
    const text = buildLegalText([asset({ assetType: 'PDT' })]);

    expect(text).toContain('rendelkezésére bocsátott PDT rendeltetésszerű használatára');
    expect(text).toContain('nem biztosít hozzáférést a PDT-hez,');
    expect(text).toContain('vállalja, hogy a PDT-t és az azon tárolt programokat');
    expect(text).toContain('rendelkezésére bocsátott PDT-t magáncélú telefonhívás kezdeményezésre');
    expect(text).not.toMatch(/telefon(?!hívás)/);
  });

  it('uses the "az" article before a vowel', () => {
    const text = buildLegalText([asset({ assetType: 'DesktopComputer' })]);

    expect(text).toContain('hozzáférést az asztali számítógéphez,');
    expect(text).toContain('hogy az asztali számítógépet és az azon tárolt');
  });

  it('uses the plural "eszközök" in the legal text for several assets', () => {
    const text = buildLegalText([asset(), asset({ assetType: 'Monitor' })]);

    expect(text).toContain('rendelkezésére bocsátott eszközök rendeltetésszerű használatára');
    expect(text).toContain('hozzáférést az eszközökhöz,');
    expect(text).toContain('hogy az eszközöket és az azokon tárolt programokat');
    expect(text).toContain('bocsátott eszközöket magáncélú telefonhívás');
  });

  it('builds the serial number from the UTC time of printing', () => {
    expect(buildSerialNumber(new Date('2026-12-03T14:23:27Z'))).toBe('20261203142327-1');
    expect(buildSerialNumber(new Date('2026-01-05T03:04:05Z'), 2)).toBe('20260105030405-2');
  });

  it('writes the place and the local time', () => {
    expect(buildPlaceAndDate(new Date(2026, 11, 3, 15, 23, 27))).toBe('Budapest, 2026-12-03 15:23:27');
  });

  it('shows the wired MAC address, or the Wi-Fi one when there is none', () => {
    expect(displayMacAddress(asset())).toBe('8C:16:45:2A:9B:E1');
    expect(displayMacAddress(asset({ macAddress: null, wiFiMacAddress: '94:FB:29:11:4C:07' }))).toBe('94:FB:29:11:4C:07');
    expect(displayMacAddress(asset({ macAddress: null }))).toBe('');
  });

  it('shows the manufacturer and the model', () => {
    expect(displayModel(asset())).toBe('Lenovo ThinkPad E14');
  });

  it('builds an ASCII file name', () => {
    expect(buildFileName('Recapture', 'Kovács Árpád', '20261203142327-1'))
      .toBe('visszavetel-kovacs-arpad-20261203142327-1.pdf');
  });
});
