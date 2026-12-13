const API_BASE_URL = `http://${window.location.hostname}:5059/api/users`;

function getErrorMessage(response, body) {
    if (!body) {
        return `Request failed (${response.status}).`;
    }

    try {
        const error = JSON.parse(body);
        if (typeof error === "string") {
            return error;
        }
        if (error.detail || error.title) {
            return error.detail || error.title;
        }
        if (error.errors) {
            return Object.values(error.errors).flat().join(" ");
        }
        if (error.message) {
            return error.message;
        }
    } catch {
        return body;
    }

    return body;
}

async function postJson(endpoint, values) {
    const response = await fetch(`${API_BASE_URL}${endpoint}`, {
        method: "POST",
        credentials: "include",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(values)
    });

    if (!response.ok) {
        const body = await response.text();
        throw new Error(getErrorMessage(response, body));
    }

    return response;
}

function connectForm(formId, submit) {
    const form = document.getElementById(formId);
    if (!form) {
        return;
    }

    const message = document.getElementById("form-message");
    const submitButton = form.querySelector('button[type="submit"]');

    form.addEventListener("submit", async event => {
        event.preventDefault();
        message.textContent = "";
        submitButton.disabled = true;

        try {
            await submit(new FormData(form));
        } catch (error) {
            message.textContent = error.message || "The request could not be completed.";
        } finally {
            submitButton.disabled = false;
        }
    });
}

connectForm("login-form", async formData => {
    await postJson("/login", {
        username: formData.get("username"),
        password: formData.get("password")
    });
    window.location.assign("/home.html");
});

connectForm("signup-form", async formData => {
    await postJson("", {
        username: formData.get("username"),
        email: formData.get("email"),
        password: formData.get("password"),
        securityQuestionAnswer: formData.get("securityQuestionAnswer")
    });
    window.location.assign("/index.html?registered=1");
});

connectForm("reset-form", async formData => {
    await postJson("/password-reset", {
        username: formData.get("username"),
        securityQuestionAnswer: formData.get("securityQuestionAnswer"),
        password: formData.get("password")
    });
    window.location.assign("/index.html?reset=1");
});

const message = document.getElementById("form-message");
const params = new URLSearchParams(window.location.search);
if (message && params.has("registered")) {
    message.textContent = "Account created. You can now log in.";
} else if (message && params.has("reset")) {
    message.textContent = "Password updated. You can now log in.";
}
