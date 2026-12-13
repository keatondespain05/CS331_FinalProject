const { test } = require('node:test');
const assert = require('node:assert/strict');
const analyze = require('../password-strength.js');

test('empty passwords do not show a strength rating', () => {
    assert.equal(analyze(''), null);
});
test('common passwords and cosmetic substitutions are never rated strong', () => {
    for (const password of ['password', 'Password123!', 'P@ssw0rd123!']) {
        assert.ok(analyze(password).score <= 2, password);
    }
});
test('keyboard walks and repeated characters are detected despite length', () => {
    const keyboard = analyze('qwertyuiopasdfgh');
    const repeated = analyze('aaaaaaaaaaaaaaaaaaaaaaaaaaaa');
    assert.ok(keyboard.score <= 2);
    assert.ok(repeated.score <= 1);
    assert.equal(repeated.indicators.hasRepeatedPattern, true);
});
test('long unrelated-word passphrases score higher than common passwords', () => {
    const passphrase = analyze('tulip-otter-marble-galaxy-68');
    assert.ok(passphrase.score >= 3);
    assert.ok(passphrase.score > analyze('Password123!').score);
    assert.ok(passphrase.tips.some(tip => tip.includes('unique password')));
});
test('account details are checked locally and never appear in AI indicators', () => {
    const username = 'cs331student';
    const password = 'cs331student2026!';
    const result = analyze(password, [username]);
    assert.equal(result.indicators.containsPersonalInfo, true);
    const payload = JSON.stringify(result.indicators);
    assert.ok(!payload.includes(username));
    assert.ok(!payload.includes(password));
    assert.deepEqual(Object.keys(result.indicators).sort(), ['length', 'score', 'hasCommonWords',
        'hasKeyboardPattern', 'hasRepeatedPattern', 'hasSequence', 'hasDate', 'containsPersonalInfo'].sort());
    assert.ok(Object.values(result.indicators).every(value => typeof value === 'number' || typeof value === 'boolean'));
});
test('short random passwords receive length guidance and no strong rating', () => {
    const result = analyze('R8!s2Q$p9');
    assert.ok(result.score <= 2);
    assert.ok(result.tips.some(tip => tip.includes('15 characters')));
});
test('Unicode length and bounded analysis of long passwords are handled', () => {
    assert.equal(analyze('\u{1F337}'.repeat(5)).indicators.length, 5);
    const result = analyze('x'.repeat(1000));
    assert.equal(result.indicators.length, 1000);
    assert.ok(result.tips.some(tip => tip.includes('first 128')));
});
