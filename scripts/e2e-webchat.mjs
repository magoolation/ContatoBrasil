// Smoke test Playwright do WebChat. Uso:
//   node scripts/e2e-webchat.mjs [url] [message]
// Default: http://localhost:5280 + "quero consultar minha fatura, meu CPF é 10000000000"

import { chromium } from 'playwright';

const url = process.argv[2] ?? 'http://localhost:5280';
const message =
    process.argv[3] ??
    'Oi, quero consultar minha fatura. Meu CPF e 10000000000';

const browser = await chromium.launch({ headless: true });
const page = await browser.newPage();

page.on('console', (msg) => {
    if (msg.type() === 'error') console.error('[page-error]', msg.text());
});

try {
    console.log(`> navegando para ${url}`);
    await page.goto(url, { waitUntil: 'networkidle', timeout: 45_000 });

    // A home de Chat.razor tem um <input> e um <button type=submit>.
    await page.waitForSelector('.composer input', { timeout: 10_000 });
    // Esperar o circuit Blazor Interactive Server estabelecer.
    await page.waitForTimeout(1_500);
    // Precisa esperar o circuito Blazor Interactive Server estabilizar antes
    // de eventos de input efetivamente mexerem o estado. O botão só deixa de
    // ser `disabled` quando o @bind do input propaga o texto para o C#.
    const input = page.locator('.composer input');
    await input.click();
    await input.pressSequentially(message, { delay: 15 });
    console.log(`> enviando: "${message}"`);
    const submit = page.locator('.composer button[type="submit"]');
    await submit.waitFor({ state: 'attached' });
    // aguarda o botão ficar habilitado (blazor atualizou o estado).
    await page.waitForFunction(
        () => {
            const b = document.querySelector('.composer button[type="submit"]');
            return b && !b.disabled;
        },
        null,
        { timeout: 30_000 }
    );
    await submit.click();

    // Aguarda a bolha bot (que sempre vem com <strong>Contato Brasil</strong>).
    const botBubble = page.locator('.msg.bot').last();
    await botBubble.waitFor({ state: 'visible', timeout: 45_000 });
    // Espera o texto não estar vazio.
    await page.waitForFunction(
        () => {
            const bubbles = document.querySelectorAll('.msg.bot');
            const last = bubbles[bubbles.length - 1];
            return last && last.querySelector('p')?.textContent?.trim().length > 0;
        },
        null,
        { timeout: 120_000 }
    );

    const replyText = (await botBubble.locator('p').innerText()).trim();
    console.log('--- RESPOSTA DO AGENTE ---');
    console.log(replyText);
    console.log('--------------------------');

    // Marca sucesso se a resposta menciona alguma coisa de billing/fatura/boleto/valor.
    const okPattern = /(fatura|boleto|valor|vencimento|R\$)/i;
    if (okPattern.test(replyText)) {
        console.log('OK: resposta menciona billing/fatura.');
        process.exitCode = 0;
    } else {
        console.warn('AVISO: resposta veio mas nao bateu com o padrao de billing.');
        process.exitCode = 2;
    }
} catch (err) {
    console.error('FALHA:', err.message);
    process.exitCode = 1;
} finally {
    await browser.close();
}
