// ============================================
// BEAUTYSHOP - Premium JS v2.0
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // 1. HEADER SHRINK ON SCROLL
    const header = document.querySelector(".main-header");
    const nav = document.querySelector(".main-menu");
    if (header) {
        window.addEventListener("scroll", function () {
            if (window.scrollY > 60) {
                header.classList.add("scrolled");
                if (nav) nav.style.top = "58px";
            } else {
                header.classList.remove("scrolled");
                if (nav) nav.style.top = "70px";
            }
        });
    }

    // 2. SCROLL REVEAL ANIMATION
    const revealEls = document.querySelectorAll(".reveal");
    if (revealEls.length > 0) {
        const observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add("is-visible");
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.12 });
        revealEls.forEach(function (el) { observer.observe(el); });
    }

    // 3. AUTO REVEAL for common sections
    const autoReveal = document.querySelectorAll(
        ".product-item-card, .category-box, .brand-card, .trust-feature-box, .section-title-hasaki"
    );
    autoReveal.forEach(function (el, idx) {
        el.classList.add("reveal");
        el.style.transitionDelay = (idx % 4) * 0.07 + "s";
    });
    // Re-observe after adding class
    if (revealEls.length === 0) {
        const obs = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add("is-visible");
                    obs.unobserve(entry.target);
                }
            });
        }, { threshold: 0.1 });
        autoReveal.forEach(function (el) { obs.observe(el); });
    }

    // 4. FLASH SALE COUNTDOWN TIMER
    const countdownEls = {
        h: document.getElementById("countdown-h"),
        m: document.getElementById("countdown-m"),
        s: document.getElementById("countdown-s")
    };

    if (countdownEls.h && countdownEls.m && countdownEls.s) {
        let hours = parseInt(countdownEls.h.textContent) || 2;
        let minutes = parseInt(countdownEls.m.textContent) || 15;
        let seconds = parseInt(countdownEls.s.textContent) || 45;
        let totalSeconds = hours * 3600 + minutes * 60 + seconds;

        function updateCountdown() {
            if (totalSeconds <= 0) {
                clearInterval(timer);
                return;
            }
            totalSeconds--;
            let h = Math.floor(totalSeconds / 3600);
            let m = Math.floor((totalSeconds % 3600) / 60);
            let s = totalSeconds % 60;
            countdownEls.h.textContent = String(h).padStart(2, "0");
            countdownEls.m.textContent = String(m).padStart(2, "0");
            countdownEls.s.textContent = String(s).padStart(2, "0");
        }

        const timer = setInterval(updateCountdown, 1000);
    }

    // 5. TOAST NOTIFICATION (replaces alert)
    window.showToast = function (message, type) {
        type = type || "success";
        const container = document.getElementById("toast-container") || createToastContainer();

        const toast = document.createElement("div");
        toast.className = "toast align-items-center text-bg-" + type + " border-0 show mb-2";
        toast.setAttribute("role", "alert");
        toast.style.cssText = "animation: fadeInUp 0.3s ease; min-width: 280px;";
        toast.innerHTML =
            '<div class="d-flex">' +
            '<div class="toast-body fw-semibold">' + message + "</div>" +
            '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>' +
            "</div>";

        container.appendChild(toast);

        setTimeout(function () {
            toast.style.opacity = "0";
            toast.style.transform = "translateX(100%)";
            toast.style.transition = "all 0.3s ease";
            setTimeout(function () { toast.remove(); }, 300);
        }, 3500);
    };

    function createToastContainer() {
        const c = document.createElement("div");
        c.id = "toast-container";
        c.className = "toast-container position-fixed bottom-0 end-0 p-3";
        c.style.zIndex = "9999";
        document.body.appendChild(c);
        return c;
    }

    // 6. WISHLIST BUTTON ANIMATION
    document.querySelectorAll(".wishlist-quick-btn, .btn-wishlist").forEach(function (btn) {
        btn.addEventListener("click", function (e) {
            const icon = this.querySelector("i");
            if (icon) {
                icon.classList.remove("bi-heart");
                icon.classList.add("bi-heart-fill");
                this.style.color = "#e53935";
                icon.style.animation = "heartbeat 0.8s ease";
                setTimeout(function () { icon.style.animation = ""; }, 800);
            }
        });
    });

    // 7. SMOOTH NUMBER COUNT (for stat cards)
    function animateCount(el, target) {
        let current = 0;
        const step = target / 50;
        const interval = setInterval(function () {
            current += step;
            if (current >= target) {
                el.textContent = target.toLocaleString("vi-VN");
                clearInterval(interval);
            } else {
                el.textContent = Math.floor(current).toLocaleString("vi-VN");
            }
        }, 30);
    }

    // 8. PRODUCT IMAGE LAZY LOAD EFFECT
    const lazyImages = document.querySelectorAll("img[data-src]");
    if (lazyImages.length > 0) {
        const imgObserver = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    const img = entry.target;
                    img.src = img.dataset.src;
                    img.removeAttribute("data-src");
                    imgObserver.unobserve(img);
                }
            });
        });
        lazyImages.forEach(function (img) { imgObserver.observe(img); });
    }

    // 9. STICKY CART COUNT UPDATE
    function updateCartBadge(count) {
        const badge = document.querySelector(".cart-badge");
        if (badge) {
            badge.textContent = count;
            badge.style.transform = "scale(1.4)";
            setTimeout(function () { badge.style.transform = ""; }, 300);
        }
    }

    // 10. SEARCH SUGGESTIONS PLACEHOLDER ROTATION
    const searchInput = document.querySelector("input[name='keyword']");
    if (searchInput && !searchInput.value) {
        const suggestions = [
            "Tim kem chong nang...",
            "Tim son moi...",
            "Tim sua rua mat...",
            "Tim toner...",
            "Tim serum...",
        ];
        let idx = 0;
        setInterval(function () {
            if (document.activeElement !== searchInput) {
                searchInput.setAttribute("placeholder", suggestions[idx % suggestions.length]);
                idx++;
            }
        }, 3000);
    }

    // Expose updateCartBadge globally
    window.updateCartBadge = updateCartBadge;
});