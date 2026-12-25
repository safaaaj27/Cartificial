// The chat with Carti. The browser talks only to our own server, never to the AI.
// All texts are added with textContent, so they can never run as HTML.
const messages = document.getElementById("chat-messages");
const form = document.getElementById("chat-form");
const questionBox = document.getElementById("chat-question");
const sendButton = form.querySelector("button");

form.addEventListener("submit", async function (event) {
    event.preventDefault();
    const question = questionBox.value.trim();
    if (question === "") {
        return;
    }

    addMessage(question, "chat-question-text");
    questionBox.value = "";
    sendButton.disabled = true;
    const waiting = addMessage("Carti is thinking...", "text-muted");

    try {
        const response = await fetch("/Assistant/Ask", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": form.querySelector("[name=__RequestVerificationToken]").value
            },
            body: JSON.stringify({ question: question })
        });
        const answer = await response.json();
        waiting.remove();
        if (response.ok) {
            showAnswer(answer);
        } else {
            addMessage(answer.message, "text-danger");
        }
    } catch {
        waiting.remove();
        addMessage("The shop could not be reached. Check your connection and try again.", "text-danger");
    }

    sendButton.disabled = false;
    questionBox.focus();
});

function showAnswer(answer) {
    const box = addMessage(answer.message, "");
    if (answer.type === "compare") {
        box.append(createComparison(answer.products[0], answer.products[1]));
    } else {
        for (const product of answer.products) {
            box.append(createProduct(product));
        }
    }
    box.scrollIntoView({ block: "nearest" });
}

function addMessage(text, className) {
    const box = create("div", text, "chat-message " + className);
    messages.append(box);
    box.scrollIntoView({ block: "nearest" });
    return box;
}

function createProduct(product) {
    const card = create("div", "", "card card-body mt-2");
    card.append(createLink(product), createPrice(product), create("div", stockText(product), stockClass(product)));

    const list = create("ul", "", "small mb-0 mt-1");
    for (const row of product.specifications) {
        list.append(create("li", row.key + ": " + row.value, ""));
    }
    card.append(list);
    return card;
}

function createComparison(first, second) {
    const table = create("table", "", "table table-sm bg-white mt-2 mb-0");
    addRow(table, "", createLink(first), createLink(second));
    addRow(table, "Price", createPrice(first), createPrice(second));
    addRow(table, "Stock", create("span", stockText(first), stockClass(first)), create("span", stockText(second), stockClass(second)));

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
    return create("span", row ? row.value : "Not available", row ? "" : "text-muted");
}

function addRow(table, title, first, second) {
    const row = table.insertRow();
    row.append(create("th", title, ""));
    row.insertCell().append(first);
    row.insertCell().append(second);
}

function createLink(product) {
    const link = create("a", product.name, "fw-bold");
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
    return product.stock > 0 ? product.stock + " in stock" : "Out of stock";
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
