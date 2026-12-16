import type { Schemas } from '../../../shared/api/client';

export type LegalDocument = Schemas['LegalDocumentDto'];
export type LegalDocumentType = Schemas['LegalDocumentType'];
export type PublishLegalDocumentRequest = Schemas['PublishLegalDocumentRequest'];

export const LEGAL_TYPES: { type: LegalDocumentType; slug: string; name: string }[] = [
  { type: 'AvisoPrivacidad', slug: 'aviso-de-privacidad', name: 'Aviso de privacidad' },
  { type: 'TerminosCondiciones', slug: 'terminos-y-condiciones', name: 'Términos y condiciones' },
];
