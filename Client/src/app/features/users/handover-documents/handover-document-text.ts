import { ASSET_TYPE_LABELS, AssetType } from '../../assets/models/asset-type';

/** The kinds of acknowledgement of receipt ("Átvételi elismervény") that can be printed. */
export const HANDOVER_DOCUMENT_TYPES = ['PermanentHandover', 'TemporaryHandover', 'Recapture'] as const;

export type HandoverDocumentType = typeof HANDOVER_DOCUMENT_TYPES[number];

/** Labels of the document types in the drop-down. */
export const HANDOVER_DOCUMENT_TYPE_LABELS: Readonly<Record<HandoverDocumentType, string>> = {
  PermanentHandover: 'Átadás tartós használatra',
  TemporaryHandover: 'Átadás ideiglenes használatra',
  Recapture: 'Visszavétel',
};

/** The data of one asset card on the document. */
export interface HandoverDocumentAsset {
  readonly inventoryNumber: number;
  readonly assetName: string;
  readonly assetType: AssetType;
  readonly manufacturer: string;
  readonly model: string;
  readonly serialNumber: string;
  readonly macAddress: string | null;
  readonly wiFiMacAddress: string | null;
}

/**
 * The Hungarian forms of the device name used in the legal text.
 *
 * The sample document was written for a phone ("telefon", "telefonhoz",
 * "telefont"); the generated text uses the asset type, or "eszközök" when
 * the document lists several assets.
 */
interface DeviceNounForms {
  /** Subject case, e.g. "notebook". */
  readonly nominative: string;
  /** Allative case, e.g. "notebookhoz". */
  readonly allative: string;
  /** Accusative case, e.g. "notebookot". */
  readonly accusative: string;
}

const DEVICE_NOUN_FORMS: Readonly<Record<AssetType, DeviceNounForms>> = {
  Unknown: { nominative: 'eszköz', allative: 'eszközhöz', accusative: 'eszközt' },
  DesktopComputer: {
    nominative: 'asztali számítógép',
    allative: 'asztali számítógéphez',
    accusative: 'asztali számítógépet',
  },
  Notebook: { nominative: 'notebook', allative: 'notebookhoz', accusative: 'notebookot' },
  ThinClient: { nominative: 'vékonykliens', allative: 'vékonyklienshez', accusative: 'vékonyklienst' },
  Monitor: { nominative: 'monitor', allative: 'monitorhoz', accusative: 'monitort' },
  Printer: { nominative: 'nyomtató', allative: 'nyomtatóhoz', accusative: 'nyomtatót' },
  PDT: { nominative: 'PDT', allative: 'PDT-hez', accusative: 'PDT-t' },
};

const PLURAL_FORMS: DeviceNounForms = {
  nominative: 'eszközök',
  allative: 'eszközökhöz',
  accusative: 'eszközöket',
};

const SUBJECT_SUFFIXES: Readonly<Record<HandoverDocumentType, string>> = {
  PermanentHandover: 'átadása tartós használatra',
  TemporaryHandover: 'átadása ideiglenes használatra',
  Recapture: 'visszavétel',
};

/** Hungarian definite article: "az" before a vowel sound, "a" otherwise. */
function article(word: string): string {
  return /^[aáeéiíoóöőuúüű]/i.test(word) ? 'az' : 'a';
}

function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}

function nounForms(assets: readonly HandoverDocumentAsset[]): DeviceNounForms {
  return assets.length === 1 ? DEVICE_NOUN_FORMS[assets[0].assetType] : PLURAL_FORMS;
}

/**
 * The subject line, e.g. "Notebook átadása tartós használatra", or
 * "Eszközök átadása tartós használatra" when there are several assets.
 */
export function buildSubject(type: HandoverDocumentType, assets: readonly HandoverDocumentAsset[]): string {
  const noun = assets.length === 1
    ? ASSET_TYPE_LABELS[assets[0].assetType] ?? 'Eszköz'
    : 'Eszközök';

  return `${capitalize(noun)} ${SUBJECT_SUFFIXES[type]}`;
}

/** The legal paragraph of the sample with "telefon" replaced by the asset type. */
export function buildLegalText(assets: readonly HandoverDocumentAsset[]): string {
  const forms = nounForms(assets);
  const plural = assets.length !== 1;

  return 'Átvevő kötelezettséget vállal a munkaeszközként rendelkezésére bocsátott '
    + `${forms.nominative} rendeltetésszerű használatára, tiszta és üzemképes állapotban tartására, megőrzésére. `
    + `Átvevő kötelezettséget vállal arra, hogy nem biztosít hozzáférést ${article(forms.allative)} ${forms.allative}, `
    + 'valamint a programokhoz és adatokhoz illetéktelen személy(ek) számára, mindent elkövet, hogy ilyen '
    + 'hozzáférésre lehetőség se kínálkozzon, továbbá vállalja, hogy '
    + `${article(forms.accusative)} ${forms.accusative} és az ${plural ? 'azokon' : 'azon'} tárolt programokat és adatokat `
    + 'kizárólag a Munkáltató által előírt feladatok teljesítéséhez használja, alkalmazza, a programokat és '
    + 'adatokat kizárólag Munkáltató engedélyével adja tovább arra feljogosított személy(ek) részére. '
    + 'Átvevő kifejezetten tudomásul veszi, hogy amennyiben a munkaeszközként rendelkezésére bocsátott '
    + `${forms.accusative} magáncélú telefonhívás kezdeményezésre, emelt díjas szolgáltatások igénybevételére `
    + '(nem kizárólagosan, de különösen szerencsejáték, erotikus tartalmak, adományok küldése körében) vagy '
    + 'bármely a munkavégzésre irányuló rendeltetésszerű használattól eltérő más módon használja, úgy az eltérő '
    + 'kezelésből származó károkért Átvevő teljes körű felelősséggel tartozik a Kollektív Szerződés 71.3 és '
    + '71.4 alapján.';
}

function pad(value: number): string {
  return value.toString().padStart(2, '0');
}

/**
 * The serial number: the UTC time of printing (yyyyMMddHHmmss) and the index of
 * the document within the print run, e.g. "20261203142327-1".
 */
export function buildSerialNumber(printedAt: Date, index = 1): string {
  return `${printedAt.getUTCFullYear()}${pad(printedAt.getUTCMonth() + 1)}${pad(printedAt.getUTCDate())}`
    + `${pad(printedAt.getUTCHours())}${pad(printedAt.getUTCMinutes())}${pad(printedAt.getUTCSeconds())}-${index}`;
}

/** The place and local time line, e.g. "Budapest, 2026-12-03 15:23:27". */
export function buildPlaceAndDate(printedAt: Date): string {
  return `Budapest, ${printedAt.getFullYear()}-${pad(printedAt.getMonth() + 1)}-${pad(printedAt.getDate())} `
    + `${pad(printedAt.getHours())}:${pad(printedAt.getMinutes())}:${pad(printedAt.getSeconds())}`;
}

/** The MAC address shown on the card: the wired one, or the Wi-Fi one when there is no wired address. */
export function displayMacAddress(asset: HandoverDocumentAsset): string {
  return asset.macAddress ?? asset.wiFiMacAddress ?? '';
}

/** The model shown on the card: manufacturer and model. */
export function displayModel(asset: HandoverDocumentAsset): string {
  return [asset.manufacturer, asset.model].filter(part => part && part.trim().length > 0).join(' ');
}

const FILE_NAME_PREFIXES: Readonly<Record<HandoverDocumentType, string>> = {
  PermanentHandover: 'atadas-tartos',
  TemporaryHandover: 'atadas-ideiglenes',
  Recapture: 'visszavetel',
};

/** The file name of the PDF, e.g. "atadas-tartos-kovacs-anna-20261203142327-1.pdf". */
export function buildFileName(type: HandoverDocumentType, recipientName: string, serialNumber: string): string {
  const name = recipientName
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');

  return `${FILE_NAME_PREFIXES[type]}${name ? `-${name}` : ''}-${serialNumber}.pdf`;
}
