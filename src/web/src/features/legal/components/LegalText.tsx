import type { ReactNode } from 'react';

/**
 * The body of a legal document: "# " title, "## " section, "- " bullet and an empty line between paragraphs. Plain
 * text otherwise (no HTML), so what the office writes is shown as written.
 */
export function LegalText({ body }: { body: string }) {
  const blocks: ReactNode[] = [];
  let bullets: string[] = [];
  const flush = () => {
    if (bullets.length === 0) return;
    blocks.push(
      <ul key={`ul${blocks.length}`}>
        {bullets.map((b, i) => (
          <li key={i}>{b}</li>
        ))}
      </ul>,
    );
    bullets = [];
  };
  for (const raw of body.split(/\r?\n/)) {
    const line = raw.trim();
    if (line.startsWith('- ')) {
      bullets.push(line.slice(2));
      continue;
    }
    flush();
    if (!line) continue;
    const key = `b${blocks.length}`;
    if (line.startsWith('## ')) blocks.push(<h2 key={key}>{line.slice(3)}</h2>);
    else if (line.startsWith('# ')) blocks.push(<h1 key={key}>{line.slice(2)}</h1>);
    else blocks.push(<p key={key}>{line}</p>);
  }
  flush();
  return <article className="legal-text">{blocks}</article>;
}
