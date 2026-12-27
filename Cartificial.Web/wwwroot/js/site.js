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

// The arrows at the ends of the moving row. They move the CSS animation forward or back in time,
// so the row never reaches an end.
for (const button of document.querySelectorAll("[data-strip-move]")) {
    button.addEventListener("click", function () {
        const strip = button.parentElement.querySelector(".strip");
        const itemWidth = strip.querySelector(".strip-item").offsetWidth + 8; // 8 = the space between two items
        const itemsToMove = Math.max(1, Math.floor(strip.clientWidth / itemWidth) - 1);
        const distance = itemsToMove * itemWidth * Number(button.dataset.stripMove);

        const animation = strip.querySelector(".strip-track").getAnimations()[0];
        if (!animation) {
            strip.scrollBy({ left: distance }); // this visitor asked for less movement
            return;
        }
        // One round of the animation moves the row by the width of one list.
        const round = animation.effect.getTiming().duration;
        moveInTime(animation, round, distance / strip.querySelector(".strip-list").offsetWidth * round);
    });
}

function moveInTime(animation, round, change) {
    const start = performance.now();
    let done = 0;
    requestAnimationFrame(function step(now) {
        const part = Math.min(1, Math.max(0, (now - start) / 500)); // half a second
        const target = change * (1 - (1 - part) ** 3); // fast at first, then slower
        // "+ round" because the time before the start would show an empty place.
        animation.currentTime = (animation.currentTime + target - done + round) % round;
        done = target;
        if (part < 1) {
            requestAnimationFrame(step);
        }
    });
}

// The search symbol in the header opens the search box, ready to type in.
document.getElementById("search-panel")?.addEventListener("shown.bs.collapse", function () {
    this.querySelector("input").focus();
});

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
