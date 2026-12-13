(function (root, factory) {
    if (typeof module === "object" && module.exports) module.exports = factory(require("zxcvbn"));
    else root.analyzePasswordStrength = factory(root.zxcvbn);
})(typeof globalThis !== "undefined" ? globalThis : this, function (estimate) {
    const labels = ["Very weak", "Weak", "Fair", "Strong", "Very strong"];
    return function analyzePasswordStrength(password, personalInputs = []) {
        if (!password) return null;
        if (typeof estimate !== "function") throw new Error("Password strength checking is unavailable. Please refresh the page.");
        const length = Array.from(password).length;
        // Limit expensive pattern matching without sending or retaining the input.
        const result = estimate(Array.from(password).slice(0, 128).join(""), personalInputs);
        const score = Math.min(result.score, length < 15 ? 2 : 4);
        const matches = result.sequence;
        const has = pattern => matches.some(match => match.pattern === pattern);
        const indicators = {
            length, score,
            hasCommonWords: matches.some(match => match.pattern === "dictionary" && match.dictionary_name !== "user_inputs"),
            hasKeyboardPattern: has("spatial"),
            hasRepeatedPattern: has("repeat"),
            hasSequence: has("sequence"),
            hasDate: has("date") || matches.some(match => match.pattern === "regex" && match.regex_name === "recent_year"),
            containsPersonalInfo: matches.some(match => match.dictionary_name === "user_inputs")
        };
        const tips = [];
        if (length < 15) tips.push("Aim for at least 15 characters; 16 or more is a good target.");
        if (indicators.containsPersonalInfo) tips.push("Avoid your username, email, security answer, or other personal information.");
        if (result.feedback.warning) tips.push(result.feedback.warning);
        tips.push(...result.feedback.suggestions);
        if (length > 128) tips.push("For long passwords, this estimate checks only the first 128 characters.");
        tips.push("Use a unique password for this account. A password manager can generate and remember one.");
        return { score, label: labels[score], tips: [...new Set(tips)].slice(0, 4), indicators };
    };
});
