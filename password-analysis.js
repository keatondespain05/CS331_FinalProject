(() => {
    const form = document.getElementById("signup-form");
    if (!form) return;
    const password = form.elements.password;
    const panel = document.getElementById("password-analysis");
    const strength = document.getElementById("password-strength");
    const meter = document.getElementById("password-meter");
    const tips = document.getElementById("password-tips");
    const aiButton = document.getElementById("password-ai-button");
    const aiStatus = document.getElementById("password-ai-status");
    const aiSummary = document.getElementById("password-ai-summary");
    const aiTips = document.getElementById("password-ai-tips");
    let analysis = null;
    let timer;
    let generation = 0;
    let controller;
    let lastValues;

    function showTips(list, values) {
        list.replaceChildren(...values.map(value => {
            const item = document.createElement("li");
            item.textContent = value;
            return item;
        }));
    }

    function onInput() {
        // Browsers fire change on blur after input. Do not invalidate a completed
        // estimate (and disable the AI button) for the same field values again.
        const values = ["password", "username", "email", "securityQuestionAnswer"]
            .map(name => form.elements[name].value);
        if (lastValues && values.every((value, index) => value === lastValues[index])) return;
        lastValues = values;
        generation++;
        clearTimeout(timer);
        if (controller) controller.abort();
        analysis = null;
        aiButton.disabled = true;
        aiStatus.textContent = "";
        aiSummary.textContent = "";
        aiTips.replaceChildren();
        panel.hidden = !password.value;
        if (!password.value) return;
        strength.textContent = "Checking password strength…";
        meter.value = 0;
        tips.replaceChildren();
        timer = setTimeout(() => {
            try {
                const personalInputs = [form.elements.username.value, form.elements.email.value,
                    ...form.elements.email.value.split(/[@._+\s-]+/), form.elements.securityQuestionAnswer.value]
                    .filter(value => value.length >= 3);
                analysis = window.analyzePasswordStrength(password.value, personalInputs);
                strength.textContent = `Estimated strength: ${analysis.label}`;
                meter.value = analysis.score;
                meter.setAttribute("aria-valuetext", analysis.label);
                showTips(tips, analysis.tips);
                aiButton.disabled = analysis.indicators.length > 4096;
            } catch (error) {
                strength.textContent = error.message;
                showTips(tips, ["Choose at least 15 characters, avoid predictable patterns, and use a unique password."]);
            }
        }, 150);
    }

    for (const name of ["password", "username", "email", "securityQuestionAnswer"]) {
        form.elements[name].addEventListener("input", onInput);
        form.elements[name].addEventListener("change", onInput);
    }
    window.addEventListener("pageshow", onInput);

    aiButton.addEventListener("click", async () => {
        if (!analysis || aiButton.disabled) return;
        const requestedGeneration = generation;
        controller = new AbortController();
        const requestController = controller;
        const timeout = setTimeout(() => requestController.abort(), 15000);
        aiButton.disabled = true;
        aiStatus.textContent = "Getting AI feedback…";
        aiSummary.textContent = "";
        aiTips.replaceChildren();
        try {
            const response = await fetch(`http://${window.location.hostname}:5059/api/password-analysis`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(analysis.indicators),
                signal: requestController.signal,
                cache: "no-store"
            });
            if (requestedGeneration !== generation) return;
            if (response.status === 429) throw new Error("Please wait a minute before requesting more AI feedback.");
            if (!response.ok) throw new Error("AI feedback is unavailable. The local strength estimate and tips still work.");
            const result = await response.json();
            if (requestedGeneration !== generation) return;
            if (!result.available) {
                aiStatus.textContent = result.message;
                return;
            }
            aiStatus.textContent = `AI assessment: ${result.rating}`;
            aiSummary.textContent = result.summary;
            showTips(aiTips, result.tips);
        } catch (error) {
            if (requestedGeneration === generation) {
                aiStatus.textContent = error.name === "AbortError"
                    ? "AI feedback took too long. You can try again; the local estimate still works."
                    : error.message || "AI feedback is unavailable. The local estimate still works.";
            }
        } finally {
            clearTimeout(timeout);
            if (requestedGeneration === generation) aiButton.disabled = !analysis || analysis.indicators.length > 4096;
        }
    });
})();
