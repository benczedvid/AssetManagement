import { Injectable } from '@angular/core';
import type { TDocumentDefinitions } from 'pdfmake/interfaces';

import { buildHandoverDocumentDefinition, HandoverDocumentData } from './handover-document-definition';
import { buildFileName, buildSerialNumber } from './handover-document-text';

type PdfMakeModule = typeof import('pdfmake/build/pdfmake');
type VirtualFileSystem = Record<string, string>;

const LOGO_URL = 'documents/praktiker-logo.png';

/**
 * Generates the acknowledgement of receipt ("Átvételi elismervény") PDFs in the browser.
 *
 * pdfmake, its fonts and the barcode library are loaded on first use, so they
 * do not increase the size of the initial bundle.
 */
@Injectable({ providedIn: 'root' })
export class HandoverDocumentPdf {
  private libraries: Promise<{ pdfMake: PdfMakeModule; vfs: VirtualFileSystem; barcodeSvg: (value: string) => string }> | null = null;
  private logo: Promise<string | null> | null = null;

  /** Generates the PDF and offers it as a download. Resolves with the file name. */
  async download(data: HandoverDocumentData): Promise<string> {
    const { pdfMake, vfs } = await this.loadLibraries();
    const definition = await this.buildDefinition(data);
    const fileName = buildFileName(data.type, data.recipientName, buildSerialNumber(data.printedAt, data.documentIndex ?? 1));

    await new Promise<void>(resolve => pdfMake.createPdf(definition, undefined, undefined, vfs).download(fileName, () => resolve()));

    return fileName;
  }

  /** Generates the PDF as a blob. */
  async createBlob(data: HandoverDocumentData): Promise<Blob> {
    const { pdfMake, vfs } = await this.loadLibraries();
    const definition = await this.buildDefinition(data);

    return new Promise<Blob>(resolve => pdfMake.createPdf(definition, undefined, undefined, vfs).getBlob(resolve));
  }

  private async buildDefinition(data: HandoverDocumentData): Promise<TDocumentDefinitions> {
    const [{ barcodeSvg }, logoDataUrl] = await Promise.all([this.loadLibraries(), this.loadLogo()]);

    return buildHandoverDocumentDefinition(data, { logoDataUrl, barcodeSvg });
  }

  private loadLibraries() {
    this.libraries ??= Promise.all([
      import('pdfmake/build/pdfmake'),
      import('pdfmake/build/vfs_fonts'),
      import('jsbarcode'),
    ]).then(([pdfMakeModule, fontsModule, barcodeModule]) => {
      const pdfMake = ((pdfMakeModule as { default?: PdfMakeModule }).default ?? pdfMakeModule) as PdfMakeModule;
      const JsBarcode = ((barcodeModule as { default?: unknown }).default ?? barcodeModule) as typeof import('jsbarcode');

      return {
        pdfMake,
        vfs: resolveVirtualFileSystem(fontsModule),
        barcodeSvg: (value: string) => renderBarcodeSvg(JsBarcode, value),
      };
    });

    return this.libraries;
  }

  private loadLogo(): Promise<string | null> {
    this.logo ??= fetch(new URL(LOGO_URL, document.baseURI))
      .then(response => (response.ok ? response.blob() : Promise.reject(new Error(`HTTP ${response.status}`))))
      .then(blob => new Promise<string>((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result as string);
        reader.onerror = () => reject(reader.error);
        reader.readAsDataURL(blob);
      }))
      .catch(error => {
        console.error('A dokumentum logója nem tölthető be.', error);
        this.logo = null;
        return null;
      });

    return this.logo;
  }
}

/**
 * The fonts module exports the virtual file system directly (pdfmake 0.2.x),
 * while older builds wrap it in `{ vfs }` or `{ pdfMake: { vfs } }`.
 */
function resolveVirtualFileSystem(fontsModule: unknown): VirtualFileSystem {
  const candidate = (fontsModule as { default?: unknown }).default ?? fontsModule;
  const wrapped = candidate as { vfs?: VirtualFileSystem; pdfMake?: { vfs?: VirtualFileSystem } };

  return wrapped.pdfMake?.vfs ?? wrapped.vfs ?? (candidate as VirtualFileSystem);
}

function renderBarcodeSvg(JsBarcode: typeof import('jsbarcode'), value: string): string {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');

  JsBarcode(svg, value, { format: 'CODE128', displayValue: false, margin: 0, width: 2, height: 60, background: '#ffffff' });

  return new XMLSerializer().serializeToString(svg);
}
