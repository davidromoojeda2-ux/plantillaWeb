import type { VideoBlock } from '../blocks.generated.ts';
import { linkInput, plainInput } from '../controls.ts';
import { element, fieldGroup } from '../dom.ts';
import { ICONS } from '../icons.ts';
import { text, type BlockModule } from './definition.ts';

export const video: BlockModule<VideoBlock> = {
  label: 'Vídeo de YouTube',
  group: 'media',
  description: 'Se carga al pulsarlo, sin cookies antes',
  icon: ICONS.video,
  lostOnConvert: 'se perderá el vídeo',

  normalize: (raw) => ({ type: 'video', videoId: text(raw.videoId), title: text(raw.title) }),

  build(block, context) {
    const body = element('div', 'cbe-block-body');
    const videoId = linkInput(context, 'videoId', block.videoId, 'https://www.youtube.com/watch?v=…');
    const title = plainInput(context, 'title', block.title, 'Qué se ve en el vídeo');
    const row = element('div', 'cbe-row');
    row.append(fieldGroup('Dirección de YouTube', videoId), fieldGroup('Título', title));
    body.append(row);
    return {
      body,
      // Con la dirección entera, el servidor se queda con el identificador.
      read: () => ({ type: 'video', videoId: videoId.value.trim(), title: title.value.trim() })
    };
  },

  hasContent: (block) => !!(block.videoId || block.title),
  summary: (block) => block.title
};
