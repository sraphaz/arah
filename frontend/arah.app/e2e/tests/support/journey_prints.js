const fs = require('fs');
const path = require('path');
const { expect } = require('@playwright/test');
const { waitForStableFrame } = require('./onboarding_helpers');

const PRINTS_DIR = path.join(__dirname, '..', '..', 'prints-jornadas');

// Textos dos estados de erro do app (app_pt.arb e ApiException.userMessage).
const ERROR_TEXT =
  /não foi possível|não deu (para|certo)|\berro (ao|no|na)\b|tent(e|ar) (de novo|novamente|em alguns)|sessão expirada|não encontramos|(sem|não tem) permissão/i;

/**
 * Texto visível e rótulos de acessibilidade: o Flutter usa um ou outro conforme o widget.
 * O espaço não separável dos valores ("R$ 45,00") vira espaço comum.
 */
async function readScreen(page) {
  const text = await page.evaluate(() => {
    const labels = [...document.querySelectorAll('[aria-label]')].map((node) =>
      node.getAttribute('aria-label'),
    );
    return [document.body.innerText, ...labels].join('\n');
  });
  return text.replace(/\u00a0/g, ' ');
}

/** Tira o print só depois de a tela mostrar o esperado, parar de mudar e não ter estado de erro. */
async function printJourney(page, { name, expected }) {
  for (const text of expected) {
    await expect.poll(() => readScreen(page), { timeout: 15000 }).toContain(text);
  }
  await waitForStableFrame(page);
  expect(await readScreen(page)).not.toMatch(ERROR_TEXT);

  fs.mkdirSync(PRINTS_DIR, { recursive: true });
  await page.screenshot({ path: path.join(PRINTS_DIR, `${name}.png`) });
}

module.exports = { ERROR_TEXT, printJourney };
