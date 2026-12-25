// Disable the button after sending a form, so a double click does not send it twice.
// This is only for convenience: the real checks are on the server.
document.addEventListener("submit", function (event) {
    if (event.defaultPrevented || event.target.method !== "post") {
        return; // the form was not sent, or it only searches
    }
    // Do not send a huge file only to have it refused.
    var input = event.target.querySelector("input[type=file][data-max-bytes]");
    if (input && input.files.length > 0 && input.files[0].size > Number(input.dataset.maxBytes)) {
        event.preventDefault();
        alert("The image is too large. Choose a smaller file.");
        return;
    }
    // A form with data-confirm="question" asks before it is sent.
    var question = event.target.dataset.confirm;
    if (question && !confirm(question)) {
        event.preventDefault();
        return;
    }
    // The clicked button, a moment later: a disabled button would not send its own value (language, currency).
    var button = event.submitter || event.target.querySelector("button[type=submit]");
    if (button) {
        setTimeout(function () { button.disabled = true; });
    }
});

// The Back button can show the old page again, with its button still disabled.
window.addEventListener("pageshow", function (event) {
    if (event.persisted) {
        document.querySelectorAll("button:disabled").forEach(button => button.disabled = false);
    }
});

// The eye icon shows or hides the password in the same field.
for (const button of document.querySelectorAll("[data-show-password]")) {
    button.addEventListener("click", function () {
        const input = button.parentElement.querySelector("input");
        const show = input.type === "password";
        input.type = show ? "text" : "password";
        button.setAttribute("aria-pressed", show);
    });
}

// ----- Movement on the home page and in the catalog -----
const wantsLessMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

// The slideshow starts by itself, and the button stops all movement.
const hero = document.getElementById("hero");
if (hero) {
    const slideshow = new bootstrap.Carousel(hero, { ride: false });
    const motionButton = hero.querySelector("[data-motion]");
    let isMoving = !wantsLessMotion;
    showMotion();

    motionButton.addEventListener("click", function () {
        isMoving = !isMoving;
        showMotion();
    });

    function showMotion() {
        document.body.classList.toggle("motion-off", !isMoving);
        motionButton.textContent = isMoving ? motionButton.dataset.pause : motionButton.dataset.start;
        if (isMoving) {
            slideshow.cycle();
        } else {
            slideshow.pause();
        }
    }
}

// Sections below the screen fade in when the visitor scrolls to them.
if (!wantsLessMotion && "IntersectionObserver" in window) {
    const observer = new IntersectionObserver(function (entries) {
        for (const entry of entries) {
            if (entry.isIntersecting) {
                entry.target.classList.remove("reveal-wait");
                observer.unobserve(entry.target);
            }
        }
    });
    for (const element of document.querySelectorAll(".reveal")) {
        if (element.getBoundingClientRect().top > window.innerHeight) {
            element.classList.add("reveal-wait");
            observer.observe(element);
        }
    }
}
