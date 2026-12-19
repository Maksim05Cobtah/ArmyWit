
let cart = [];

try {
    const savedCart = JSON.parse(localStorage.getItem("myCart"));
    cart = Array.isArray(savedCart) ? savedCart : [];
} catch {
    cart = [];
}

const cartOverlay = document.getElementById("cart-overlay");
const cartItems = document.getElementById("cart-items");
const cartCount = document.getElementById("cart-count");
const cartTotal = document.getElementById("cart-total");

// Збереження кошика

function saveCart() {
    localStorage.setItem("myCart", JSON.stringify(cart));
}

// Додавання товарів

function addItem(button) {
    const id = button.dataset.id;
    const name = button.dataset.name;
    const price = Number(button.dataset.price);
const isProduct = button.dataset.isProduct === "true"; 

    if (!id || !name || !Number.isFinite(price) || price < 0) {
        alert("Помилка даних товару!");
        return;
    }

    const product = cart.find(item =>
        String(item.id) === String(id) &&
        String(item.isProduct) === String(isProduct)
    );

    if (product) {
        product.quantity++;
    } else {
        cart.push({
            id,
            name,
            price,
            isProduct,
            quantity: 1
        });
    }

    saveCart();
    updateCart();

    // Невелике повідомлення
    button.textContent = "Додано ✓";

    setTimeout(() => {
        button.textContent = "Додати в кошик";
    }, 1000);
}

// Оновлення кошика

function updateCart() {
    if (!cartItems || !cartCount || !cartTotal) return;

    cartItems.innerHTML = "";

    let total = 0;
    let count = 0;

    if (cart.length === 0) {
        cartItems.innerHTML = `
            <p class="empty-cart">Ваш кошик порожній 🛒</p>
        `;
    }

    cart.forEach((item, index) => {
        total += item.price * item.quantity;
        count += item.quantity;

        const element = document.createElement("div");
        element.className = "cart-item";

        element.innerHTML = `
            <div class="cart-item-info">
                <h4>${escapeHTML(item.name)}</h4>
                <p>${(item.price * item.quantity).toFixed(2)} грн</p>
                <small>${item.isProduct === true ? "Товар" : "Послуга"}</small>
            </div>

            <div class="quantity-controls">
                <button type="button" data-action="minus">-</button>
                <span>${item.quantity}</span>
                <button type="button" data-action="plus">+</button>
            </div>

            <button type="button" class="remove-item"
                    data-action="remove">✕</button>
        `;

        element.querySelector('[data-action="minus"]')
            .addEventListener("click", () => changeQuantity(index, -1));

        element.querySelector('[data-action="plus"]')
            .addEventListener("click", () => changeQuantity(index, 1));

        element.querySelector('[data-action="remove"]')
            .addEventListener("click", () => removeItem(index));

        cartItems.appendChild(element);
    });

    cartCount.textContent = count;
    cartTotal.textContent = total.toFixed(2);

    saveCart();
}

// Захист від HTML-коду в назвах

function escapeHTML(value) {
    return String(value).replace(/[&<>"']/g, char => ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    })[char]);
}

// Зміна кількості

function changeQuantity(index, amount) {
    if (!cart[index]) return;

    cart[index].quantity += amount;

    if (cart[index].quantity <= 0) {
        cart.splice(index, 1);
    }

    saveCart();
    updateCart();
}

// Видалення товару

function removeItem(index) {
    if (!cart[index]) return;

    cart.splice(index, 1);

    saveCart();
    updateCart();
}

// Повне очищення кошика

function clearCart() {
    cart = [];

    saveCart();
    updateCart();
}

// Відкриття кошика

document.getElementById("open-cart")?.addEventListener("click", () => {
    cartOverlay?.classList.add("active");
});

// Закриття кошика

document.getElementById("close-cart")?.addEventListener("click", () => {
    cartOverlay?.classList.remove("active");
});

// Закриття при натисканні поза кошиком

cartOverlay?.addEventListener("click", event => {
    if (event.target === cartOverlay) {
        cartOverlay.classList.remove("active");
    }
});

// Оформлення замовлення

document.getElementById("checkout-button")?.addEventListener("click", () => {
    if (cart.length === 0) {
        alert("Ваш кошик порожній!");
        return;
    }

    let message = "Ваше замовлення:\n\n";

    cart.forEach(item => {
        message += `${item.name} x ${item.quantity} — ${(item.price * item.quantity).toFixed(2)} грн\n`;
    });

    const total = cart.reduce(
        (sum, item) => sum + item.price * item.quantity,
        0
    );

    message += `\nЗагальна сума: ${total.toFixed(2)} грн`;

    alert(message);
});

// Початкове оновлення

updateCart();
