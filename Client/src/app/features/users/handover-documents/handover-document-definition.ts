import type { Content, ContentTable, TDocumentDefinitions } from 'pdfmake/interfaces';

import { ASSET_TYPE_LABELS } from '../../assets/models/asset-type';
import {
  buildLegalText,
  buildPlaceAndDate,
  buildSerialNumber,
  buildSubject,
  displayMacAddress,
  displayModel,
  HandoverDocumentAsset,
  HandoverDocumentType,
} from './handover-document-text';

/** Everything that goes on one printed acknowledgement of receipt. */
export interface HandoverDocumentData {
  readonly type: HandoverDocumentType;
  readonly assets: readonly HandoverDocumentAsset[];
  /** The assigned user ("Átvevő"). */
  readonly recipientName: string;
  /** The logged-in user who prints the document ("Átadó"). */
  readonly handedOverByName: string;
  readonly printedAt: Date;
  /** Index of the document within the print run (the "-N" of the serial number). */
  readonly documentIndex?: number;
}

/** The rendered images the document needs. */
export interface HandoverDocumentImages {
  /** Data URL of the company logo, or null when it could not be loaded. */
  readonly logoDataUrl: string | null;
  /** Renders a Code 128 barcode as an SVG string. */
  readonly barcodeSvg: (value: string) => string;
}

const BLUE = '#0067b1';
const CARD_BACKGROUND = '#eef5fb';
const PAGE_WIDTH = 595.28;
const SIDE_MARGIN = 28;
const CONTENT_WIDTH = PAGE_WIDTH - 2 * SIDE_MARGIN;
const FOOTER_HEIGHT = 46;

function header(serialNumber: string, images: HandoverDocumentImages): ContentTable {
  const logo: Content = images.logoDataUrl
    ? { image: images.logoDataUrl, width: 175, alignment: 'right', margin: [0, 6, 0, 0] }
    : { text: 'Praktiker', fontSize: 26, bold: true, alignment: 'right' };

  return {
    table: {
      widths: ['*', '*'],
      body: [[
        {
          stack: [
            { svg: images.barcodeSvg(serialNumber), width: 130, height: 38 },
            { text: `Sorszám: ${serialNumber}`, fontSize: 7, margin: [0, 3, 0, 0] },
          ],
        },
        logo,
      ]],
    },
    layout: {
      hLineWidth: index => (index === 0 ? 3 : 0),
      vLineWidth: (index, node) => (index === 0 || index === node.table.widths!.length ? 3 : 0),
      hLineColor: () => BLUE,
      vLineColor: () => BLUE,
      paddingLeft: () => 16,
      paddingRight: () => 16,
      paddingTop: () => 14,
      paddingBottom: () => 0,
    },
  };
}

function field(label: string, value: string): Content {
  return {
    text: [{ text: `${label} `, bold: true }, { text: value }],
    margin: [0, 0, 0, 4],
  };
}

function assetCard(asset: HandoverDocumentAsset, images: HandoverDocumentImages): Content {
  const inventoryNumber = asset.inventoryNumber.toString();

  return {
    unbreakable: true,
    margin: [8, 0, 8, 8],
    table: {
      widths: [110, '*'],
      body: [[
        {
          fillColor: CARD_BACKGROUND,
          alignment: 'center',
          stack: [
            { text: 'Eszköz nyilvántartásiszám', fontSize: 6.5, margin: [0, 6, 0, 3] },
            { svg: images.barcodeSvg(inventoryNumber), width: 80, height: 26, alignment: 'center' },
            { text: inventoryNumber, fontSize: 10, bold: true, color: '#222222', margin: [0, 2, 0, 0] },
          ],
        },
        {
          stack: [
            { text: 'Eszköz adatai', fontSize: 7.5, alignment: 'center' },
            {
              canvas: [{ type: 'line', x1: 0, y1: 3, x2: CONTENT_WIDTH - 16 - 110 - 36, y2: 3, lineWidth: 0.5, lineColor: '#cfe0ef' }],
              margin: [0, 0, 0, 6],
            },
            {
              columns: [
                {
                  width: '*',
                  stack: [
                    field('Eszköz típusa:', ASSET_TYPE_LABELS[asset.assetType] ?? asset.assetType),
                    field('Eszköz gyáriszáma:', asset.serialNumber),
                    field('Eszköz MAC address:', displayMacAddress(asset)),
                    field('Eszköz hálózatinév:', asset.assetName),
                  ],
                },
                { width: '*', stack: [field('Model:', displayModel(asset))] },
              ],
              columnGap: 12,
            },
          ],
        },
      ]],
    },
    layout: {
      hLineWidth: () => 0.8,
      vLineWidth: () => 0.8,
      hLineColor: () => BLUE,
      vLineColor: () => BLUE,
      paddingLeft: () => 8,
      paddingRight: () => 8,
      paddingTop: () => 6,
      paddingBottom: () => 4,
    },
  };
}

/**
 * Builds the pdfmake document definition of an acknowledgement of receipt
 * ("Átvételi elismervény"): the wording of the sample documents, with one
 * card per asset.
 */
export function buildHandoverDocumentDefinition(
  data: HandoverDocumentData,
  images: HandoverDocumentImages,
): TDocumentDefinitions {
  if (data.assets.length === 0) {
    throw new Error('At least one asset is required for a handover document.');
  }

  const serialNumber = buildSerialNumber(data.printedAt, data.documentIndex ?? 1);

  return {
    pageSize: 'A4',
    pageMargins: [SIDE_MARGIN, 28, SIDE_MARGIN, FOOTER_HEIGHT + 20],
    info: {
      title: `Átvételi elismervény ${serialNumber}`,
      subject: buildSubject(data.type, data.assets),
      author: data.handedOverByName,
    },
    defaultStyle: { font: 'Roboto', fontSize: 10, color: BLUE },
    background: (_currentPage, pageSize) => ({
      canvas: [{
        type: 'rect',
        x: SIDE_MARGIN - 8,
        y: pageSize.height - FOOTER_HEIGHT,
        w: pageSize.width - 2 * (SIDE_MARGIN - 8),
        h: FOOTER_HEIGHT,
        color: BLUE,
      }],
    }),
    footer: () => ({
      text: 'WWW.PRAKTIKER.HU',
      color: '#ffffff',
      italics: true,
      fontSize: 10,
      alignment: 'right',
      margin: [0, 26, SIDE_MARGIN + 6, 0],
    }),
    content: [
      header(serialNumber, images),
      { text: 'Átvételi elismervény', fontSize: 18, alignment: 'center', margin: [0, 18, 0, 20] },
      {
        text: [{ text: 'Tárgy: ' }, { text: buildSubject(data.type, data.assets), italics: true }],
        fontSize: 13,
        margin: [8, 0, 8, 4],
      },
      {
        canvas: [{ type: 'line', x1: 0, y1: 0, x2: CONTENT_WIDTH, y2: 0, lineWidth: 0.8, lineColor: BLUE }],
        margin: [0, 0, 0, 10],
      },
      ...data.assets.map(asset => assetCard(asset, images)),
      {
        unbreakable: true,
        stack: [
          { text: buildPlaceAndDate(data.printedAt), fontSize: 12, alignment: 'right', margin: [0, 8, 28, 12] },
          { text: buildLegalText(data.assets), italics: true, fontSize: 7.5, alignment: 'center', lineHeight: 1.2, margin: [34, 0, 34, 0] },
        ],
      },
      {
        unbreakable: true,
        stack: [
          {
            columns: [
              {
                width: '*',
                stack: [
                  { text: [{ text: 'Átvevő: ', bold: true }, { text: data.recipientName }], fontSize: 11 },
                  { text: 'Aláírás*:', bold: true, fontSize: 11, margin: [0, 12, 0, 0] },
                ],
              },
              {
                width: '*',
                stack: [
                  { text: [{ text: 'Átadó: ', bold: true }, { text: data.handedOverByName }], fontSize: 11 },
                  { text: 'Aláírás*:', bold: true, fontSize: 11, margin: [0, 12, 0, 0] },
                ],
              },
            ],
            margin: [80, 22, 0, 0],
          },
          { text: '* Megjegyzés / Visszavétel:', bold: true, italics: true, fontSize: 7, margin: [8, 20, 0, 3] },
          {
            canvas: [{ type: 'rect', x: 8, y: 0, w: CONTENT_WIDTH - 16, h: 62, lineWidth: 0.8, lineColor: BLUE }],
          },
        ],
      },
    ],
  };
}
