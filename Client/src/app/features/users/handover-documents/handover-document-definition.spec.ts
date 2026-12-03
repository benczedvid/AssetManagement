import { buildHandoverDocumentDefinition, HandoverDocumentData } from './handover-document-definition';
import { HandoverDocumentAsset } from './handover-document-text';

function asset(inventoryNumber: number, overrides: Partial<HandoverDocumentAsset> = {}): HandoverDocumentAsset {
  return {
    inventoryNumber,
    assetName: `ASSET-${inventoryNumber}`,
    assetType: 'Notebook',
    manufacturer: 'Lenovo',
    model: 'E14',
    serialNumber: `SN-${inventoryNumber}`,
    macAddress: null,
    wiFiMacAddress: null,
    ...overrides,
  };
}

describe('buildHandoverDocumentDefinition', () => {
  const barcodes: string[] = [];
  const images = {
    logoDataUrl: 'data:image/png;base64,AA==',
    barcodeSvg: (value: string) => {
      barcodes.push(value);
      return `<svg data-value="${value}"></svg>`;
    },
  };

  function data(overrides: Partial<HandoverDocumentData> = {}): HandoverDocumentData {
    return {
      type: 'PermanentHandover',
      assets: [asset(1042), asset(877, { assetType: 'Monitor' })],
      recipientName: 'Kovács Anna',
      handedOverByName: 'Bencze Dávid',
      printedAt: new Date('2026-12-03T14:23:27Z'),
      ...overrides,
    };
  }

  beforeEach(() => barcodes.length = 0);

  it('renders one card per asset, with a barcode of the inventory number', () => {
    const json = JSON.stringify(buildHandoverDocumentDefinition(data(), images).content);

    expect(barcodes).toEqual(['20261203142327-1', '1042', '877']);
    expect(json.match(/Eszköz adatai/g)?.length).toBe(2);
    expect(json).toContain('SN-1042');
    expect(json).toContain('ASSET-877');
  });

  it('names the recipient and the handover-giver', () => {
    const json = JSON.stringify(buildHandoverDocumentDefinition(data(), images).content);

    expect(json).toContain('"text":"Átvevő: ","bold":true},{"text":"Kovács Anna"}');
    expect(json).toContain('"text":"Átadó: ","bold":true},{"text":"Bencze Dávid"}');
  });

  it('keeps the fixed texts of the sample', () => {
    const json = JSON.stringify(buildHandoverDocumentDefinition(data({ type: 'Recapture' }), images).content);

    expect(json).toContain('Átvételi elismervény');
    expect(json).toContain('Sorszám: 20261203142327-1');
    expect(json).toContain('Eszközök visszavétel');
    expect(json).toContain('Eszköz nyilvántartásiszám');
    expect(json).toContain('Eszköz típusa:');
    expect(json).toContain('* Megjegyzés / Visszavétel:');
  });

  it('rejects a document without assets', () => {
    expect(() => buildHandoverDocumentDefinition(data({ assets: [] }), images)).toThrowError();
  });
});
