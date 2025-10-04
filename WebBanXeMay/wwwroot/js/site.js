// JS nền dùng chung (ngày 1 chưa cần nhiều)
window.formatCurrency = function (n) {
    try {
        return n.toLocaleString('vi-VN', { style: 'currency', currency: 'VND' });
    } catch {
        return `${n} ₫`;
    }
};
window.Nav = (function () {
    const el = () => document.getElementById('mobile-menu');
    function toggle() { const m = el(); if (!m) return; m.classList.toggle('hidden'); }
    return { toggle };
})();
/* Cắt chéo đẹp cho khối ảnh */
.clip - diagonal {
    clip - path: polygon(8 % 0, 100 % 0, 100 % 100 %, 0 100 %); /* mép chéo bên trái */
}

/* Bóng mềm sang trọng */
.soft - shadow {
    box - shadow: 0 20px 50px rgba(236, 72, 153, 0.18); /* hồng #ec4899 */
}

/* Vignette nhẹ để ảnh tập trung ở giữa hơn (không bắt buộc) */
.vignette::after{
    content: ""; position: absolute; inset: 0;
    background: radial - gradient(closest - side, rgba(0, 0, 0, .0), rgba(0, 0, 0, .18));
    pointer - events: none;
}
