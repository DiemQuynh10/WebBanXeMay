(function () {
    const badge = () => document.getElementById('cart-badge');
    const token = () => document.getElementById('__RequestVerificationToken')?.value ?? '';

    const fmt = n => n.toLocaleString('vi-VN') + ' ₫';

    async function getJson(url) {
        const res = await fetch(url, { credentials: 'same-origin' });
        return res.ok ? res.json() : {};
    }
    async function postJson(url, data) {
        const res = await fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
                'RequestVerificationToken': token()
            },
            body: new URLSearchParams(data),
            credentials: 'same-origin'
        });
        return res.ok ? res.json() : {};
    }

    async function refreshBadge() {
        const j = await getJson('/Cart/Count');
        if (badge()) badge().textContent = j.count ?? 0;
    }

    function renderMini(items, total) {
        const body = document.getElementById('mini-cart-body');
        if (!body) return;
        if (!items || items.length === 0) {
            body.innerHTML = `<div class="p-3 text-gray-500">Chưa có sản phẩm nào.</div>`;
        } else {
            body.innerHTML = items.map(x => `
        <div class="flex gap-3 py-3 border-b">
          <img src="${x.imageUrl?.replace('~', '')}" class="w-16 h-16 object-cover rounded-md border" />
          <div class="flex-1">
            <div class="font-medium">${x.tenSP}</div>
            <div class="text-gray-500">${fmt(x.gia)}</div>
            <div class="mt-2 flex items-center gap-2">
              <button class="px-2 rounded border" onclick="window.Cart.dec(${x.maSP}, ${x.soLuong})">-</button>
              <span class="w-8 text-center">${x.soLuong}</span>
              <button class="px-2 rounded border" onclick="window.Cart.inc(${x.maSP}, ${x.soLuong})">+</button>
              <button class="ml-auto text-red-500" onclick="window.Cart.remove(${x.maSP})">Xóa</button>
            </div>
          </div>
        </div>
      `).join('');
        }
        document.getElementById('mini-cart-total').textContent = fmt(total || 0);
    }

    async function openMiniCart() {
        const j = await getJson('/Cart/Mini');
        renderMini(j.items || [], j.total || 0);
        document.getElementById('mini-cart-panel')?.classList.remove('hidden');
    }
    function closeMiniCart() {
        document.getElementById('mini-cart-panel')?.classList.add('hidden');
    }

    window.Cart = {
        async add(maSP, quantity = 1, openAfter = false) {
            const j = await postJson('/Cart/AddJson', { maSP, quantity });
            if (badge()) badge().textContent = j.count ?? 0;
            if (openAfter) openMiniCart();
        },
        async inc(maSP, currentQty) {
            const j = await postJson('/Cart/UpdateJson', { maSP, quantity: (currentQty + 1) });
            if (badge()) badge().textContent = j.count ?? 0;
            openMiniCart();
        },
        async dec(maSP, currentQty) {
            const j = await postJson('/Cart/UpdateJson', { maSP, quantity: (currentQty - 1) });
            if (badge()) badge().textContent = j.count ?? 0;
            openMiniCart();
        },
        async remove(maSP) {
            const j = await postJson('/Cart/RemoveJson', { maSP });
            if (badge()) badge().textContent = j.count ?? 0;
            openMiniCart();
        },
        async refreshBadge() { await refreshBadge(); },
        async openMiniCart() { await openMiniCart(); },
        closeMiniCart
    };

    document.addEventListener('DOMContentLoaded', refreshBadge);
})();
