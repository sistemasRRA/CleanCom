/** Side of the square photo that is uploaded: enough for the menu, the profile and the invitado app, and light. */
export const PHOTO_SIZE = 512;

/**
 * Crops the picture to its centered square and shrinks it to PHOTO_SIZE, as a JPG: a phone photo of several MB
 * becomes a few dozen KB before it goes up.
 */
export async function squarePhoto(file: File): Promise<Blob> {
  if (!file.type.startsWith('image/')) throw new Error('Elige una imagen JPG, PNG o WebP.');
  const bitmap = await createImageBitmap(file).catch(() => {
    throw new Error('No se pudo leer la imagen. Elige una JPG, PNG o WebP.');
  });
  const side = Math.min(bitmap.width, bitmap.height);
  const size = Math.min(PHOTO_SIZE, side);
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const context = canvas.getContext('2d');
  if (!context) throw new Error('Tu navegador no pudo preparar la foto.');
  context.drawImage(bitmap, (bitmap.width - side) / 2, (bitmap.height - side) / 2, side, side, 0, 0, size, size);
  bitmap.close();
  return new Promise((resolve, reject) =>
    canvas.toBlob((blob) => (blob ? resolve(blob) : reject(new Error('Tu navegador no pudo preparar la foto.'))), 'image/jpeg', 0.85),
  );
}
