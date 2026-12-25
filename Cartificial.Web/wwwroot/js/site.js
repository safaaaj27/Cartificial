// Disable the button after sending a form, so a double click does not send it twice.
// This is only for convenience: the real checks are on the server.
document.addEventListener("submit", function (event) {
    if (event.defaultPrevented) {
        return; // the form has errors and was not sent
    }
    var button = event.target.querySelector("button[type=submit]");
    if (button) {
        button.disabled = true;
    }
});
