// Quản lý giỏ hàng bằng localStorage để FE tự chạy
const CART_KEY = "wbxm_cart_v1";

function loadCart() {
    const raw = localStorage.getItem(CART_KEY);
    return raw ? JSON.parse(raw) : { items: [] }; // { items: [{productId, name, price, qty, imageUrl}] }
}

function saveCart(cart) {
    localStorage.setItem(CART_KEY, JSON.stringify(cart));
    updateBadge();
}

function updateBadge() {
    const cart = loadCart();
    const totalQty = cart.items.reduce((s, it) => s + it.qty, 0);
    const badge = document.getElementById("cart-badge");
    if (badge) badge.textContent = totalQty;
}

function addToCart(product) {
    const cart = loadCart();
    const found = cart.items.find(it => it.productId === product.id);
    if (found) found.qty += 1;
    else cart.items.push({ productId: product.id, name: product.name, price: product.price, qty: 1, imageUrl: product.imageUrl });
    saveCart(cart);
    openMiniCart();
}

function removeFromCart(productId) {
    const cart = loadCart();
    cart.items = cart.items.filter(it => it.productId !== productId);
    saveCart(cart);
    renderMiniCartItems();
}

function setQty(productId, qty) {
    const cart = loadCart();
    const it = cart.items.find(x => x.productId === productId);
    if (!it) return;
    it.qty = Math.max(1, qty | 0);
    saveCart(cart);
    renderMiniCartItems();
}

function cartTotal() {
    const cart = loadCart();
    return cart.items.reduce((s, it) => s + it.qty * it.price, 0);
}

function renderMiniCartItems() {
    const wrap = document.getElementById("mini-cart-items");
    const totalEl = document.getElementById("mini-cart-total");
    if (!wrap || !totalEl) return;

    const cart = loadCart();
    if (cart.items.length === 0) {
        wrap.innerHTML = `<div class="text-gray-500 text-sm">Giỏ hàng trống.</div>`;
        totalEl.textContent = window.formatCurrency(0);
        return;
    }
    wrap.innerHTML = cart.items.map(it => `
        <div class="flex items-center gap-3">
            <img src="${it.imageUrl}" alt="" class="w-14 h-14 object-cover rounded-lg border" />
            <div class="flex-1">
                <div class="font-medium">${it.name}</div>
                <div class="text-sm text-gray-500">${window.formatCurrency(it.price)}</div>
                <div class="flex items-center gap-2 mt-1">
                    <input type="number" min="1" value="${it.qty}" class="w-16 border rounded px-2 py-1"
                           onchange="window.Cart.setQty(${it.productId}, this.value)" />
                    <button class="text-red-600 text-sm" onclick="window.Cart.removeFromCart(${it.productId})">Xóa</button>
                </div>
            </div>
        </div>
    `).join("");

    totalEl.textContent = window.formatCurrency(cartTotal());
}

function openMiniCart() {
    const box = document.getElementById("mini-cart");
    if (box) {
        box.classList.remove("hidden");
        renderMiniCartItems();
    }
}

function closeMiniCart() {
    const box = document.getElementById("mini-cart");
    if (box) box.classList.add("hidden");
}

function checkoutAlert() {
    alert("Ngày 1: Checkout demo. Ngày 3 sẽ gửi đơn lên API và lưu DB.");
}

// Expose cho HTML gọi
window.Cart = { addToCart, openMiniCart, closeMiniCart, removeFromCart, setQty, checkoutAlert, updateBadge };

// Cập nhật badge khi load trang
document.addEventListener("DOMContentLoaded", updateBadge);
