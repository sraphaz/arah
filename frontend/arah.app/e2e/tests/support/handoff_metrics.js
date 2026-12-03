const fs = require('fs');

/**
 * Grava as caixas (getBoundingClientRect) dos elementos do handoff com texto
 * próprio ou borda, junto com fonte e line-height calculados. Só roda quando
 * PIXEL_EXPORT_DIR está definido: serve para ajustar o Flutter medindo o
 * handoff em vez de adivinhar espaçamentos.
 */
async function dumpHandoffMetrics(page, name) {
  const dir = process.env.PIXEL_EXPORT_DIR;
  if (!dir && !process.env.HANDOFF_METRICS_LOG) return;
  const rows = await page.evaluate(() => {
    const out = [];
    const root = document.getElementById('root');
    const origin = root.getBoundingClientRect();
    for (const el of root.querySelectorAll('*')) {
      const r = el.getBoundingClientRect();
      if (r.width === 0 || r.height === 0 || r.bottom < origin.top || r.top > origin.top + 844) continue;
      const cs = getComputedStyle(el);
      const ownText = [...el.childNodes]
        .filter((n) => n.nodeType === 3)
        .map((n) => n.textContent.trim())
        .join(' ')
        .trim();
      const bordered = cs.borderTopWidth !== '0px' || cs.backgroundImage !== 'none';
      if (!ownText && !bordered && !el.classList.contains('msr')) continue;
      out.push({
        tag: el.tagName.toLowerCase(),
        text: ownText.slice(0, 40),
        x: +(r.left - origin.left).toFixed(2),
        y: +(r.top - origin.top).toFixed(2),
        w: +r.width.toFixed(2),
        h: +r.height.toFixed(2),
        font: `${cs.fontWeight} ${cs.fontSize}/${cs.lineHeight} ${cs.fontFamily.split(',')[0]}`,
      });
    }
    return out;
  });
  if (process.env.HANDOFF_METRICS_LOG) {
    // No CI os artefatos nem sempre são acessíveis: as medidas vão para o log.
    for (const r of rows) {
      console.log(`HANDOFF_METRIC ${name} ${r.tag} "${r.text}" ${r.x} ${r.y} ${r.w} ${r.h} ${r.font}`);
    }
  }
  if (!dir) return;
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(
    `${dir}/${name}_handoff_metrics.json`,
    JSON.stringify(rows, null, 1),
  );
}

module.exports = { dumpHandoffMetrics };
