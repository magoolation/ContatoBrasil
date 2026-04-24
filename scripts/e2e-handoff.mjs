// Cenário de handoff do 02-handoff: cliente pede cancelamento → triador
// encaminha para fidelização, que apresenta ofertas. Validamos a resposta
// procurando pistas de retenção (oferta/desconto/plano/cancel).

import { chromium } from 'playwright';

const url = process.argv[2] ?? 'http://localhost:5280';
const message =
    process.argv[3] ??
    'Oi, quero cancelar minha assinatura, meu CPF e 10000000000';

const browser = await chromium.launch({ headless: true });
const page = await browser.newPage();

page.on('console', (msg) => {
    if (msg.type() === 'error') console.error('[page-error]', msg.text());
});

try {
    await page.goto(url, { waitUntil: 'domcontentloaded', timeout: 30_000 });
    await page.waitForSelector('.composer input', { timeout: 10_000 });

    const input = page.locator('.composer input');
    await input.click();
    await input.pressSequentially(message, { delay: 15 });
    console.log(`> enviando: "${message}"`);

    const submit = page.locator('.composer button[type="submit"]');
    await page.waitForFunction(
        () => {
            const b = document.querySelector('.composer button[type="submit"]');
            return b && !b.disabled;
        },
        null,
        { timeout: 30_000 }
    );
    await submit.click();

    const bot = page.locator('.msg.bot').last();
    await bot.waitFor({ state: 'visible', timeout: 90_000 });
    await page.waitForFunction(
        () => {
            const list = document.querySelectorAll('.msg.bot');
            const last = list[list.length - 1];
            return last && last.querySelector('p')?.textContent?.trim().length > 0;
        },
        null,
        { timeout: 120_000 }
    );

    const reply = (await bot.locator('p').innerText()).trim();
    console.log('--- RESPOSTA DO WORKFLOW ---');
    console.log(reply);
    console.log('----------------------------');

    const retencao = /(oferta|desconto|retenc|fideli|plano|cancel)/i;
    if (retencao.test(reply)) {
        console.log('OK: workflow roteou para fidelizacao/retencao.');
        process.exitCode = 0;
    } else {
        console.warn('AVISO: resposta nao bateu com termos de retencao.');
        process.exitCode = 2;
    }
} catch (err) {
    console.error('FALHA:', err.message);
    process.exitCode = 1;
} finally {
    await browser.close();
}
