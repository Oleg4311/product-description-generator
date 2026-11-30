// Запуск всего приложения одной командой: node scripts/run.mjs
// Собирает клиент, кладёт его в wwwroot сервера и запускает сервер на http://localhost:PORT (по умолчанию 5229).
import { spawn, spawnSync } from 'node:child_process';
import { cpSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('..', import.meta.url));
const client = `${root}hn_generateproductdescriptionbyname.client`;
const server = `${root}HN_GenerateProductDescriptionByName.Server`;
const port = process.env.PORT || '5229';

function run(command, cwd) {
    // Строка целиком и shell: true нужны, чтобы на Windows находился npm.cmd
    const { status } = spawnSync(command, { cwd, stdio: 'inherit', shell: true });
    if (status !== 0) {
        console.error(`Команда завершилась с ошибкой: ${command}`);
        process.exit(status ?? 1);
    }
}

run('npm ci --no-audit --no-fund', client);
run('npm run build', client);

rmSync(`${server}/wwwroot`, { recursive: true, force: true });
cpSync(`${client}/dist`, `${server}/wwwroot`, { recursive: true });

run('dotnet build -c Release', server);

console.log(`\nПриложение: http://localhost:${port}\n`);
const app = spawn('dotnet', ['bin/Release/net6.0/HN_GenerateProductDescriptionByName.Server.dll'], {
    cwd: server,
    stdio: 'inherit',
    env: {
        ...process.env,
        ASPNETCORE_URLS: `http://localhost:${port}`,
        // Проект собран под .NET 6; без этой настройки он не запустится, если установлена только более новая среда
        DOTNET_ROLL_FORWARD: process.env.DOTNET_ROLL_FORWARD || 'Major',
    },
});
app.on('exit', (code) => process.exit(code ?? 0));
