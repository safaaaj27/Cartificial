// The chat with Carti. The browser talks only to our own server, never to the AI.
// All texts are added with textContent, so they can never run as HTML.
const messages = document.getElementById("chat-messages");
const form = document.getElementById("chat-form");
const questionBox = document.getElementById("chat-question");
const sendButton = form.querySelector("button");
const canBuy = form.dataset.canBuy;

// Translated by the server. First in the language of the page, then in the language of the last answer.
let texts = JSON.parse(form.dataset.texts);
let language = document.documentElement.lang;

// ----- Conversations: saved on our server, one is open at a time -----
const clearButton = document.getElementById("chat-clear");
const newButton = document.getElementById("chat-new");
const historyButton = document.getElementById("chat-history");
const list = document.getElementById("chat-list");

// Remembered for the next page. null = the last used conversation, "new" = nothing asked yet.
let conversationId = sessionStorage.getItem("chat-id");
let historyLoading = null;

// Called when the chat opens. It loads only once.
function loadHistory() {
    historyLoading ??= conversationId === "new" ? Promise.resolve() : openConversation(conversationId);
    return historyLoading;
}

async function openConversation(id) {
    try {
        const response = await fetch("/Assistant/History" + (id ? "?conversationId=" + id : ""));
        const conversation = await response.json();
        startEmpty(conversation.id ?? "new");
        for (const item of conversation.messages) {
            addMessage(item.question, "chat-question-text");
            showAnswer(item.answer);
        }
        messages.scrollTop = messages.scrollHeight;
    } catch {
        // Without the old messages the chat still works.
    }
}

// Only the greeting stays on the screen.
function startEmpty(id) {
    while (messages.children.length > 1) {
        messages.lastElementChild.remove();
    }
    rememberConversation(id);
    showList(false);
}

function rememberConversation(id) {
    conversationId = id;
    sessionStorage.setItem("chat-id", id);
    clearButton.hidden = id === "new";
}

function showList(show) {
    list.hidden = !show;
    messages.hidden = show;
    historyButton.setAttribute("aria-expanded", String(show));
}

// While Carti is thinking, the visitor cannot open another conversation.
function setBusy(busy) {
    for (const button of [sendButton, newButton, historyButton, clearButton]) {
        button.disabled = busy;
    }
}

newButton.addEventListener("click", function () {
    startEmpty("new");
    questionBox.focus();
});

historyButton.addEventListener("click", async function () {
    if (!list.hidden) {
        showList(false);
        return;
    }
    try {
        const response = await fetch("/Assistant/Conversations");
        const conversations = await response.json();
        list.replaceChildren(...conversations.map(createListItem));
        if (conversations.length === 0) {
            list.append(create("p", list.dataset.empty, "text-muted p-2"));
        }
        showList(true);
    } catch {
        addMessage(texts.offline, "text-danger");
    }
});

function createListItem(conversation) {
    const button = create("button", "", "chat-list-item");
    button.type = "button";
    const title = create("span", conversation.title, "chat-list-title");
    title.dir = "auto";
    button.append(title, create("span", conversation.date, "text-muted small"));
    if (conversation.id === conversationId) {
        button.setAttribute("aria-current", "true");
    }
    button.addEventListener("click", () => openConversation(conversation.id));
    return button;
}

clearButton.addEventListener("click", async function () {
    const response = await fetch("/Assistant/Clear", {
        method: "POST",
        headers: { "RequestVerificationToken": token() },
        body: new URLSearchParams({ conversationId: conversationId })
    });
    if (response.ok) {
        startEmpty("new");
    }
});

function token() {
    return form.querySelector("[name=__RequestVerificationToken]").value;
}

// After logging out, the chat starts closed.
document.querySelector("form[action$='/Account/Logout']")?.addEventListener("submit", function () {
    sessionStorage.removeItem("chat-open");
    sessionStorage.removeItem("chat-id");
});

// The button at the side. It does not exist on the page /Assistant.
const panel = document.getElementById("chat-panel");
const openButton = document.getElementById("chat-open");
if (panel) {
    openButton.addEventListener("click", () => showPanel(panel.hidden));
    document.getElementById("chat-close").addEventListener("click", () => showPanel(false));
    panel.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            showPanel(false);
        }
    });
    if (sessionStorage.getItem("chat-open") && window.innerWidth >= 768) {
        panel.hidden = false; // it was open on the previous page; on a phone it would cover the new page
        openButton.setAttribute("aria-expanded", "true");
        loadHistory();
    }
} else {
    loadHistory();
}

function showPanel(open) {
    panel.hidden = !open;
    openButton.setAttribute("aria-expanded", String(open));
    if (open) {
        sessionStorage.setItem("chat-open", "yes");
        messages.scrollTop = messages.scrollHeight;
        loadHistory();
        questionBox.focus();
    } else {
        sessionStorage.removeItem("chat-open");
        openButton.focus();
    }
}

form.addEventListener("submit", async function (event) {
    event.preventDefault();
    const question = questionBox.value.trim();
    if (question === "") {
        return;
    }

    setBusy(true);
    await loadHistory(); // the old messages come first
    showList(false);
    addMessage(question, "chat-question-text");
    questionBox.value = "";
    const waiting = addMessage(texts.waiting, "text-muted");

    try {
        const response = await fetch("/Assistant/Ask", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token()
            },
            body: JSON.stringify({ question: question, conversationId: conversationId === "new" ? null : conversationId })
        });
        const answer = await response.json();
        waiting.remove();
        if (response.ok) {
            showAnswer(answer);
            rememberConversation(answer.conversationId);
        } else {
            addMessage(answer.message, "text-danger");
        }
    } catch {
        waiting.remove();
        addMessage(texts.offline, "text-danger");
    }

    setBusy(false);
    questionBox.focus();
});

// "Suggestions for me" asks a ready question. Only a logged-in customer has this button.
document.getElementById("chat-suggest")?.addEventListener("click", function (event) {
    if (!sendButton.disabled) {
        questionBox.value = event.target.dataset.question;
        form.requestSubmit();
    }
});

function showAnswer(answer) {
    texts = answer.texts;
    language = answer.language;
    const box = addMessage(answer.message, "");
    if (answer.type === "compare") {
        box.append(createComparison(answer.products[0], answer.products[1]));
    } else {
        for (const product of answer.products) {
            box.append(createProduct(product, answer.type === "cart" ? texts.yes : texts.add));
        }
        if (answer.type === "cart" && canBuy) {
            box.append(createRefusal(box));
        }
    }
    messages.scrollTop = box.offsetTop - messages.offsetTop;
}

function addMessage(text, className) {
    const box = create("div", text, "chat-message " + className);
    box.dir = "auto"; // English text stays left to right on a Hebrew page
    messages.append(box);
    messages.scrollTop = messages.scrollHeight;
    return box;
}

function createProduct(product, buttonText) {
    const card = create("div", "", "card card-body mt-2");
    card.append(createLink(product), createPrice(product), create("div", stockText(product), stockClass(product)));

    const list = create("ul", "", "small mb-0 mt-1");
    list.dir = "ltr"; // specifications are in English
    for (const row of product.specifications) {
        list.append(create("li", row.key + ": " + row.value, ""));
    }
    card.append(list);

    if (canBuy && product.stock > 0) {
        const button = create("button", buttonText, "btn btn-primary btn-sm mt-2 align-self-start");
        button.type = "button";
        button.addEventListener("click", () => addToCart(product, button));
        card.append(button);
    }
    return card;
}

// Carti only proposes. A product goes into the cart only here, after the customer's click.
async function addToCart(product, button) {
    button.disabled = true;
    try {
        const response = await fetch("/Cart/AddFromChat", {
            method: "POST",
            headers: { "RequestVerificationToken": token() },
            body: new URLSearchParams({ productId: product.id, language: language })
        });
        const result = await response.json();
        const box = addMessage(product.name + ": " + result.message, response.ok ? "" : "text-danger");
        if (response.ok) {
            const link = create("a", texts.openCart, "d-block mt-1");
            link.href = "/Cart";
            box.append(link);
        }
    } catch {
        addMessage(texts.offline, "text-danger");
    }
    messages.scrollTop = messages.scrollHeight;
    button.disabled = false;
}

function createRefusal(box) {
    const button = create("button", texts.no, "btn btn-outline-primary btn-sm mt-2");
    button.type = "button";
    button.addEventListener("click", function () {
        box.querySelectorAll("button").forEach(b => b.remove());
        addMessage(texts.nothingAdded, "");
    });
    return button;
}

function createComparison(first, second) {
    const table = create("table", "", "table table-sm bg-white mt-2 mb-0");
    addRow(table, "", createLink(first), createLink(second));
    addRow(table, texts.price, createPrice(first), createPrice(second));
    addRow(table, texts.stock, create("span", stockText(first), stockClass(first)), create("span", stockText(second), stockClass(second)));

    // Every specification that at least one of the two products has.
    const keys = new Set([...first.specifications, ...second.specifications].map(row => row.key));
    for (const key of keys) {
        addRow(table, key, findSpecification(first, key), findSpecification(second, key));
    }

    const wrapper = create("div", "", "table-responsive");
    wrapper.append(table);
    return wrapper;
}

function findSpecification(product, key) {
    const row = product.specifications.find(r => r.key === key);
    return create("span", row ? row.value : texts.notAvailable, row ? "" : "text-muted");
}

function addRow(table, title, first, second) {
    const row = table.insertRow();
    row.append(create("th", title, ""));
    row.insertCell().append(first);
    row.insertCell().append(second);
}

function createLink(product) {
    const link = create("a", product.name, "fw-bold");
    link.dir = "auto";
    link.href = "/Products/Details/" + product.id;
    return link;
}

function createPrice(product) {
    const box = create("div", "", "");
    if (product.oldPrice) {
        box.append(create("del", product.oldPrice, "text-muted me-1"));
    }
    box.append(create("strong", product.price, product.oldPrice ? "text-danger" : ""));
    return box;
}

function stockText(product) {
    return product.stock > 0 ? texts.inStock + ": " + product.stock : texts.outOfStock;
}

function stockClass(product) {
    return product.stock > 0 ? "text-success small" : "text-danger small fw-bold";
}

function create(tag, text, className) {
    const element = document.createElement(tag);
    element.textContent = text;
    element.className = className;
    return element;
}

// Other links on the page, such as "Ask Carti" on the home page, open the same panel.
if (panel) {
    for (const link of document.querySelectorAll("[data-open-chat]")) {
        link.addEventListener("click", function (event) {
            event.preventDefault();
            showPanel(true);
        });
    }
}
