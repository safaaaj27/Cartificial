// Disable the button after sending a form, so a double click does not send it twice.
// This is only for convenience: the real checks are on the server.
document.addEventListener("submit", function (event) {
    if (event.defaultPrevented || event.target.method !== "post") {
        return; // the form was not sent, or it only searches
    }
    var button = event.target.querySelector("button[type=submit]");
    if (button) {
        button.disabled = true;
    }
});
