import { positiveInt } from './dom.ts';

/** Ajustes que escribe la vista _ContentBlocksEditor (ContentSecurityOptions). */
export interface EditorConfig {
  uploadUrl: string;
  articleId: string;
  documentsEnabled: boolean;
  allowedImageHosts: string[];
  maxBlocks: number;
  maxListItems: number;
  maxTableRows: number;
  maxTableColumns: number;
  maxUrlLength: number;
}

export function readConfig({ dataset }: HTMLElement): EditorConfig {
  return {
    uploadUrl: dataset.uploadUrl || '/admin/articulos/upload-inline',
    articleId: dataset.articleId ?? '',
    documentsEnabled: dataset.documentBlockEnabled === 'true',
    allowedImageHosts: (dataset.allowedImageHosts ?? '')
      .split(',').map((host) => host.trim().toLowerCase()).filter(Boolean),
    maxBlocks: positiveInt(dataset.maxBlocks) ?? 100,
    maxListItems: positiveInt(dataset.maxListItems) ?? 50,
    maxTableRows: positiveInt(dataset.maxTableRows) ?? 50,
    maxTableColumns: positiveInt(dataset.maxTableColumns) ?? 10,
    maxUrlLength: positiveInt(dataset.maxUrlLength) ?? 2048
  };
}

export function isAllowedImageUrl(value: string, config: EditorConfig): boolean {
  const url = value.trim();
  if (!url || url.length > config.maxUrlLength || url.startsWith('//') || url.includes('\\')) return false;
  if (url.startsWith('/')) return true;

  try {
    const { protocol, username, password, hostname } = new URL(url);
    return protocol === 'https:' && !username && !password
      && config.allowedImageHosts.includes(hostname.toLowerCase());
  } catch {
    return false;
  }
}
