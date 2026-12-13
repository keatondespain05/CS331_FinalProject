const { test } = require('node:test');
const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const { mkdtempSync, rmSync } = require('node:fs');
const { tmpdir } = require('node:os');
const path = require('node:path');
const net = require('node:net');
const { DatabaseSync } = require('node:sqlite');
const wait = ms => new Promise(resolve => setTimeout(resolve, ms));

// Every run uses its own database and port; real accounts are never touched.
test('account-linked clicker game', async t => {
    const directory = mkdtempSync(path.join(tmpdir(), 'cs331-game-test-'));
    const dbPath = path.join(directory, 'users.db');
    const probe = net.createServer();
    await new Promise(resolve => probe.listen(0, '127.0.0.1', resolve));
    const port = probe.address().port;
    await new Promise(resolve => probe.close(resolve));
    const base = `http://127.0.0.1:${port}/api`;
    let server;
    let logs = '';
    const apiDirectory = path.resolve(__dirname, '../CS331_FinalProject');
    async function start() {
        server = spawn('dotnet', [path.join(apiDirectory, 'bin/Debug/net10.0/CS331_FinalProject.dll')], {
            cwd: apiDirectory,
            env: { ...process.env, ASPNETCORE_URLS: `http://127.0.0.1:${port}`,
                ConnectionStrings__Users: `Data Source=${dbPath}`, Logging__LogLevel__Default: 'Warning' },
            windowsHide: true
        });
        server.stdout.on('data', chunk => { logs += chunk; });
        server.stderr.on('data', chunk => { logs += chunk; });
        for (let attempt = 0; attempt < 100; attempt++) {
            if (server.exitCode !== null) throw new Error(logs);
            try {
                if ((await fetch(`${base}/game`)).status === 401) return;
            } catch { /* Waiting for the server socket. */ }
            await wait(100);
        }
        throw new Error(`API did not start: ${logs}`);
    }
    async function stop() {
        if (server && server.exitCode === null) {
            const exited = new Promise(resolve => server.once('exit', resolve));
            server.kill();
            await exited;
        }
    }
    t.after(async () => { await stop(); rmSync(directory, { recursive: true, force: true }); });
    async function request(route, body, cookie, method) {
        return fetch(`${base}${route}`, {
            method: method || (body === undefined ? 'GET' : 'POST'),
            headers: { ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
                ...(cookie ? { Cookie: cookie } : {}) },
            body: body === undefined ? undefined : JSON.stringify(body)
        });
    }
    async function login(username, password = 'Test-Password-123!') {
        const response = await request('/users/login', { username, password });
        assert.equal(response.status, 200);
        assert.match(response.headers.get('set-cookie'), /httponly/i);
        return response.headers.get('set-cookie').split(';')[0];
    }
    async function game(cookie) {
        const response = await request('/game', undefined, cookie);
        assert.equal(response.status, 200);
        return response.json();
    }
    await start();
    let alice;
    let bob;
    await t.test('requires login and creates isolated accounts', async () => {
        assert.equal((await request('/game')).status, 401);
        assert.equal((await request('/game/clicks', { clicks: 1 })).status, 401);
        for (const username of ['alice', 'bob']) {
            assert.equal((await request('/users', { username, email: `${username}@example.test`,
                password: 'Test-Password-123!', securityQuestionAnswer: 'Denver' })).status, 204);
        }
        assert.equal((await request('/users/login', { username: 'alice', password: 'wrong' })).status, 401);
        alice = await login('alice');
        bob = await login('bob');
        assert.deepEqual(await game(alice), { username: 'alice', score: 0, autoClickers: 0,
            godClicks: 0, clicksPerClick: 1, clicksPerSecond: 0, autoClickerCost: 10, godClickCost: 50 });
    });
    await t.test('saves clicks and serializes concurrent requests', async () => {
        assert.equal((await request('/game/clicks', { clicks: 10 }, alice)).status, 200);
        const results = await Promise.all(Array.from({ length: 20 }, () => request('/game/clicks', { clicks: 1 }, alice)));
        assert.ok(results.every(response => response.status === 200));
        assert.equal((await game(alice)).score, 30);
        assert.equal((await game(bob)).score, 0);
    });
    await t.test('validates purchases, applies upgrades, and earns passive points', async () => {
        let response = await request('/game/upgrades', { upgrade: 'godClick' }, alice);
        assert.equal(response.status, 400);
        assert.equal((await game(alice)).score, 30);
        response = await request('/game/upgrades', { upgrade: 'autoClicker' }, alice);
        const upgraded = await response.json();
        assert.equal(upgraded.score, 20);
        assert.equal(upgraded.autoClickers, 1);
        assert.equal(upgraded.clicksPerSecond, 1);
        assert.equal(upgraded.autoClickerCost, 12);
        for (const clicks of [-1, 0, 101]) assert.equal((await request('/game/clicks', { clicks }, alice)).status, 400);
        assert.equal((await request('/game/upgrades', { upgrade: 'fake' }, alice)).status, 400);
        await wait(1100);
        assert.ok((await game(alice)).score >= 21);
        await request('/game/clicks', { clicks: 100, username: 'bob', score: 999999 }, alice);
        response = await request('/game/upgrades', { upgrade: 'godClick' }, alice);
        const god = await response.json();
        assert.equal(god.godClicks, 1);
        assert.equal(god.clicksPerClick, 11);
        assert.equal(god.godClickCost, 58);
        response = await request('/game/clicks', { clicks: 1 }, alice);
        assert.ok((await response.json()).score >= god.score + 11);
        assert.equal((await game(bob)).score, 0);
        assert.equal((await request('/users/alice', undefined, bob, 'DELETE')).status, 403);
    });
    await t.test('preserves progress across logout, password reset, and server restart', async () => {
        const before = await game(alice);
        const logout = await request('/users/logout', {}, alice);
        assert.equal(logout.status, 204);
        assert.match(logout.headers.get('set-cookie'), /expires=Thu, 01 Jan 1970/i);
        assert.equal((await request('/game')).status, 401);
        assert.equal((await request('/users/password-reset', { username: 'alice',
            securityQuestionAnswer: 'Denver', password: 'New-Password-456!' })).status, 200);
        alice = await login('alice', 'New-Password-456!');
        assert.equal((await game(alice)).godClicks, 1);
        await stop();
        await wait(1100);
        await start();
        alice = await login('alice', 'New-Password-456!');
        const after = await game(alice);
        assert.equal(after.autoClickers, 1);
        assert.equal(after.godClicks, 1);
        assert.ok(after.score >= before.score + 1);
        assert.equal((await game(bob)).score, 0);
    });
    await t.test('upgrades an existing account database without deleting accounts', async () => {
        await stop();
        const db = new DatabaseSync(dbPath);
        db.exec('DROP TABLE "GameProgress"; UPDATE "Users" SET "CookieCount" = 17 WHERE "Username" = \'alice\';');
        db.close();
        await start();
        alice = await login('alice', 'New-Password-456!');
        assert.equal((await game(alice)).score, 17);
        assert.equal((await game(bob)).score, 0);
        assert.equal((await request('/users/alice', undefined, alice, 'DELETE')).status, 200);
        assert.equal((await request('/game', undefined, alice)).status, 401);
        assert.equal((await game(bob)).score, 0);
    });
});
