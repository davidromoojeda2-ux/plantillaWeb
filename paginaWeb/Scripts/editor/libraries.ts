/** Imagen elegida en el selector de medios o recién subida (ArticulosMedios). */
export interface PickedImage {
  id?: string;
  url?: string;
  thumbnailUrl?: string;
  alt?: string;
  fileName?: string;
  width?: number;
  height?: number;
}

/** Documento de la biblioteca (/admin/documentos/listado). */
export interface PickedDocument {
  id: string;
  title?: string;
  displayName?: string;
  originalFileName?: string;
  extension?: string;
  sizeLabel?: string;
}

export async function loadDocuments(articleId: string): Promise<PickedDocument[]> {
  try {
    const response = await fetch(
      `/admin/documentos/listado?currentArticleId=${encodeURIComponent(articleId)}`,
      { headers: { Accept: 'application/json' } });
    const data: unknown = response.ok ? await response.json() : [];
    return Array.isArray(data) ? data : [];
  } catch (error) {
    console.warn('No se pudo cargar la biblioteca de documentos', error);
    return [];
  }
}
