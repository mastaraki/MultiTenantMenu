(function () {
    "use strict";

    const rootSelector = "[data-menu-item-suggestions]";
    const minimumQueryLength = 2;
    const debounceDelay = 250;

    function imageUrl(value) {
        const raw = String(value || "").trim();
        if (!raw) return "";
        if (/^https?:\/\//i.test(raw) || raw.startsWith("/")) return raw;
        return `/${raw}`;
    }

    function createElement(tagName, className, text) {
        const element = document.createElement(tagName);
        if (className) element.className = className;
        if (text !== undefined) element.textContent = text;
        return element;
    }

    function hide(list) {
        list.hidden = true;
        list.replaceChildren();
    }

    function renderMessage(list, message, className) {
        list.replaceChildren(createElement("div", className, message));
        list.hidden = false;
    }

    function renderSuggestions(list, items, onSelect) {
        list.replaceChildren();

        if (!items.length) {
            renderMessage(list, "آیتمی با این عنوان پیدا نشد؛ می‌توانی عنوان را دستی وارد کنی.", "menu-item-suggestion-empty");
            return;
        }

        items.forEach(item => {
            const button = createElement("button", "menu-item-suggestion");
            button.type = "button";
            button.role = "option";

            const imageBox = createElement("span", "menu-item-suggestion-image");
            const source = imageUrl(item.imagePath);
            if (source) {
                const image = document.createElement("img");
                image.src = source;
                image.alt = "";
                image.loading = "lazy";
                image.addEventListener("error", () => {
                    image.remove();
                    imageBox.textContent = "🍽️";
                }, { once: true });
                imageBox.appendChild(image);
            } else {
                imageBox.textContent = "🍽️";
            }

            const body = createElement("span", "menu-item-suggestion-body");
            body.appendChild(createElement("span", "menu-item-suggestion-name", item.name || "بدون عنوان"));

            const meta = createElement("span", "menu-item-suggestion-meta");
            meta.appendChild(createElement("span", "", `منبع: ${item.tenantName || "تنانت بدون نام"}`));
            if (item.categoryName)
                meta.appendChild(createElement("span", "", `دسته: ${item.categoryName}`));
            body.appendChild(meta);

            button.append(imageBox, body);
            button.addEventListener("click", () => onSelect(item, source));
            list.appendChild(button);
        });

        list.hidden = false;
    }

    function initialize(root) {
        if (root.dataset.menuItemSuggestionsReady === "true") return;
        root.dataset.menuItemSuggestionsReady = "true";

        const input = root.querySelector("[data-menu-item-name-input]");
        const list = root.querySelector("[data-suggestion-list]");
        const endpoint = root.dataset.suggestionsUrl;
        const imageInputId = root.dataset.imageInputId;
        if (!input || !list || !endpoint) return;

        let timer = null;
        let controller = null;

        const close = () => hide(list);

        const selectSuggestion = async (item, source) => {
            input.value = item.name || "";
            input.dispatchEvent(new Event("input", { bubbles: true }));
            input.dispatchEvent(new Event("change", { bubbles: true }));
            close();

            if (!source || !imageInputId) return;

            try {
                if (window.MenuImageUpload?.setImageFromUrl) {
                    await window.MenuImageUpload.setImageFromUrl(imageInputId, source, item.name || "menu-item-source");
                }
            } catch (error) {
                window.console?.warn?.("بارگذاری تصویر پیشنهادشده ناموفق بود.", error);
            }
        };

        const search = async () => {
            const query = String(input.value || "").trim();
            if (query.length < minimumQueryLength) {
                if (controller) controller.abort();
                close();
                return;
            }

            if (controller) controller.abort();
            controller = new AbortController();
            renderMessage(list, "در حال جست‌وجو...", "menu-item-suggestion-loading");

            try {
                const url = new URL(endpoint, window.location.origin);
                url.searchParams.set("q", query);
                const response = await fetch(url, {
                    credentials: "same-origin",
                    headers: { "Accept": "application/json" },
                    signal: controller.signal
                });

                if (!response.ok) throw new Error("جست‌وجوی آیتم‌ها ناموفق بود.");
                const items = await response.json();
                renderSuggestions(list, Array.isArray(items) ? items : [], selectSuggestion);
            } catch (error) {
                if (error?.name === "AbortError") return;
                close();
                window.console?.warn?.("جست‌وجوی پیشنهاد آیتم ناموفق بود.", error);
            }
        };

        input.addEventListener("input", () => {
            window.clearTimeout(timer);
            timer = window.setTimeout(search, debounceDelay);
        });

        input.addEventListener("focus", () => {
            if (String(input.value || "").trim().length >= minimumQueryLength) search();
        });

        input.addEventListener("keydown", event => {
            if (event.key === "Escape") close();
        });

        document.addEventListener("click", event => {
            if (!root.contains(event.target)) close();
        });
    }

    function initializeAll() {
        document.querySelectorAll(rootSelector).forEach(initialize);
    }

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initializeAll);
    else initializeAll();
})();
