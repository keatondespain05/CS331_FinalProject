const API = `http://${window.location.hostname}:5059/api`;
const elements = Object.fromEntries([
    "score", "cpc", "cps", "player-name", "game-message", "retry-button",
    "click-button", "logout-button", "auto-cost", "auto-owned", "god-cost",
    "god-owned", "buy-auto", "buy-god"
].map(id => [id, document.getElementById(id)]));
const number = new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 });
let state = null;
let receivedAt = 0;
let pendingClicks = 0;
let inFlightClicks = 0;
let busy = false;
let leaving = false;
let activeRequest = Promise.resolve();
let lastSync = 0;

function message(text, error = false) {
    elements["game-message"].textContent = text;
    elements["game-message"].classList.toggle("error", error);
}

async function api(path, body) {
    const response = await fetch(`${API}${path}`, {
        method: body === undefined ? "GET" : "POST",
        credentials: "include",
        cache: "no-store",
        headers: body === undefined ? {} : { "Content-Type": "application/json" },
        body: body === undefined ? undefined : JSON.stringify(body),
        keepalive: body !== undefined
    });
    if (response.status === 401) {
        leaving = true;
        window.location.replace("/index.html");
        throw new Error("Please log in to continue.");
    }
    if (!response.ok) {
        const text = await response.text();
        let detail;
        try { detail = JSON.parse(text); } catch { detail = text; }
        throw new Error(typeof detail === "string" ? detail : "Could not save progress. Please try again.");
    }
    return response.status === 204 ? null : response.json();
}

function render() {
    if (!state) return;
    const elapsed = Math.max(0, (performance.now() - receivedAt) / 1000);
    const score = Math.min(1e15, state.score + elapsed * state.clicksPerSecond +
        (pendingClicks + inFlightClicks) * state.clicksPerClick);
    elements.score.textContent = number.format(Math.floor(score));
    elements.cpc.textContent = number.format(state.clicksPerClick);
    elements.cps.textContent = state.clicksPerSecond.toFixed(1);
    elements["auto-cost"].textContent = number.format(state.autoClickerCost);
    elements["auto-owned"].textContent = number.format(state.autoClickers);
    elements["god-cost"].textContent = number.format(state.godClickCost);
    elements["god-owned"].textContent = number.format(state.godClicks);
    elements["click-button"].disabled = leaving;
    // Only spend points already confirmed by the server.
    elements["buy-auto"].disabled = leaving || busy || pendingClicks > 0 || state.score < state.autoClickerCost;
    elements["buy-god"].disabled = leaving || busy || pendingClicks > 0 || state.score < state.godClickCost;
}

function synchronize(path = "/game", body) {
    busy = true;
    message("Saving progress…");
    render();
    activeRequest = (async () => {
        try {
            state = await api(path, body);
            receivedAt = performance.now();
            lastSync = Date.now();
            elements["player-name"].textContent = state.username;
            elements["logout-button"].disabled = false;
            elements["retry-button"].hidden = true;
            message("Progress saved automatically.");
            return true;
        } catch (error) {
            message(error.message || "Connection lost. Check your connection and try again.", true);
            elements["retry-button"].hidden = false;
            return false;
        } finally {
            inFlightClicks = 0;
            busy = false;
            render();
        }
    })();
    return activeRequest;
}

function flushClicks() {
    if (busy || !pendingClicks || !state) return activeRequest;
    inFlightClicks = Math.min(100, pendingClicks);
    pendingClicks -= inFlightClicks;
    return synchronize("/game/clicks", { clicks: inFlightClicks });
}

elements["click-button"].addEventListener("click", () => {
    if (!state || leaving) return;
    pendingClicks++;
    render();
});
for (const [id, upgrade] of [["buy-auto", "autoClicker"], ["buy-god", "godClick"]]) {
    elements[id].addEventListener("click", () => {
        if (!busy && !pendingClicks && !leaving) synchronize("/game/upgrades", { upgrade });
    });
}
elements["retry-button"].addEventListener("click", () => {
    if (!busy && !leaving) synchronize();
});
elements["logout-button"].addEventListener("click", async () => {
    if (leaving) return;
    leaving = true;
    elements["logout-button"].disabled = true;
    render();
    await activeRequest;
    while (pendingClicks) {
        if (!await flushClicks()) {
            leaving = false;
            elements["logout-button"].disabled = false;
            render();
            return;
        }
    }
    try {
        await api("/users/logout", {});
        window.location.replace("/index.html");
    } catch (error) {
        leaving = false;
        elements["logout-button"].disabled = false;
        message(error.message || "Could not log out. Please try again.", true);
        render();
    }
});
// Small batches keep rapid clicking responsive while saving throughout play.
setInterval(() => {
    if (leaving) return;
    if (!busy) {
        if (pendingClicks) flushClicks();
        else if (state && Date.now() - lastSync >= 5000) synchronize();
    }
    render();
}, 250);
// keepalive lets the last small batch finish when navigating away.
window.addEventListener("pagehide", () => {
    if (!state || leaving || !pendingClicks) return;
    while (pendingClicks > 0) {
        const clicks = Math.min(100, pendingClicks);
        pendingClicks -= clicks;
        api("/game/clicks", { clicks }).catch(() => {});
    }
});
window.addEventListener("pageshow", event => {
    if (event.persisted) window.location.reload();
});
synchronize();
