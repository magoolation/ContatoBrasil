// Cenário HITL: cliente pede cancelamento definitivo, o FidelizacaoAgent
// tenta CancelarContrato, card vira visível no Atendente, atendente clica
// "Aprovar" e o cliente recebe o protocolo.

import { chromium } from 'playwright';

const webchatUrl = process.argv[2] ?? 'http://localhost:5280';
const atendenteUrl = process.argv[3] ?? 'http://localhost:5380';
const message =
    process.argv[4] ??
    'Quero CANCELAR meu contrato hoje, nao tenho interesse em nenhuma oferta de retencao. Meu CPF e 10000000000.';

const browser = await chromium.launch({ headless: true });
const context = await browser.newContext();

const logPage = (label) => (msg) => {
    if (msg.type() === 'error') console.error(`[${label}:console-error]`, msg.text());
};

async function waitButtonEnabled(page) {
    await page.waitForFunction(
        () => {
            const b = document.querySelector('.composer button[type="submit"]');
            return b && !b.disabled;
        },
        null,
        { timeout: 30_000 }
    );
}

try {
    const attend = await context.newPage();
    attend.on('console', logPage('attend'));
    await attend.goto(atendenteUrl, { waitUntil: 'domcontentloaded', timeout: 30_000 });
    await attend.waitForSelector('h1', { timeout: 15_000 });
    console.log('> atendente aberto');

    const client = await context.newPage();
    client.on('console', logPage('client'));
    await client.goto(webchatUrl, { waitUntil: 'networkidle', timeout: 45_000 });
    await client.waitForSelector('.composer input', { timeout: 10_000 });
    // Blazor Interactive Server precisa ter o circuit rodando para o @bind
    // propagar. Esperar o botão existir (ele aparece já no render inicial,
    // mas até o circuit conectar o oninput não dispara).
    await client.waitForTimeout(1_500);

    const input = client.locator('.composer input');
    await input.click();
    await input.pressSequentially(message, { delay: 10 });
    console.log(`> cliente: ${message}`);
    await waitButtonEnabled(client);
    await client.locator('.composer button[type="submit"]').click();

    // Aguarda o card aparecer no Atendente.
    console.log('> esperando card no Atendente...');
    const card = attend.locator('.card').first();
    await card.waitFor({ state: 'visible', timeout: 120_000 });
    const toolName = (await card.locator('h3').innerText()).trim();
    const args = (await card.locator('.args').innerText()).trim();
    console.log(`> card no Atendente: tool=${toolName}, args=${args}`);

    await attend.locator('.card .approve').first().click();
    console.log('> atendente aprovou');

    // Aguarda o card sumir (resolvido).
    await attend.waitForFunction(
        () => document.querySelectorAll('.card').length === 0,
        null,
        { timeout: 30_000 }
    );
    console.log('> card removido no Atendente');

    // Aguarda a resposta final do cliente.
    const bot = client.locator('.msg.bot').last();
    await bot.waitFor({ state: 'visible', timeout: 120_000 });
    await client.waitForFunction(
        () => {
            const list = document.querySelectorAll('.msg.bot');
            const last = list[list.length - 1];
            return last && last.querySelector('p')?.textContent?.trim().length > 0;
        },
        null,
        { timeout: 120_000 }
    );

    const reply = (await bot.locator('p').innerText()).trim();
    console.log('--- RESPOSTA FINAL AO CLIENTE ---');
    console.log(reply);
    console.log('---------------------------------');

    if (/(protocolo|CANC-|cancel)/i.test(reply)) {
        console.log('OK: HITL completo — cliente recebeu protocolo/confirmacao de cancelamento.');
        process.exitCode = 0;
    } else {
        console.warn('AVISO: resposta nao bateu com padrao de cancelamento.');
        process.exitCode = 2;
    }
} catch (err) {
    console.error('FALHA:', err.message);
    process.exitCode = 1;
} finally {
    await browser.close();
}
