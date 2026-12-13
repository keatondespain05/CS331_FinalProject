const express = require("express");
const path = require("path");

const app = express();
const PORT = 3310;
const publicFiles = new Set([
    "/index.html",
    "/signup.html",
    "/pwdreset.html",
    "/home.html",
    "/app.js",
    "/game.js",
    "/style.css"
]);

app.get("/", (req, res) => {
    res.sendFile(path.join(__dirname, "index.html"));
});

app.use((req, res, next) => {
    if (!publicFiles.has(req.path)) {
        return res.status(404).send("Not Found");
    }

    next();
});

app.use(express.static(__dirname, { dotfiles: "deny", index: false }));

app.listen(PORT, "127.0.0.1", () => {
    console.log(`Frontend running at http://localhost:${PORT}`);
});
