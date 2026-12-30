(function () {
    "use strict";

    const selector = "[data-menu-image-uploader]";
    const outputSize = 640;
    const minimumOutputSize = 128;
    const minimumZoom = 0.5;
    const maximumZoom = 4;

    function formatBytes(bytes) {
        if (!bytes) return "";
        if (bytes < 1024) return `${bytes} بایت`;
        return `${(bytes / 1024).toFixed(bytes < 100 * 1024 ? 1 : 0)} کیلوبایت`;
    }

    function setStatus(state, message, kind) {
        state.status.textContent = message || "";
        state.status.classList.toggle("is-error", kind === "error");
        state.status.classList.toggle("is-success", kind === "success");
    }

    function setBusy(state, busy) {
        state.busy = busy;
        state.root.setAttribute("aria-busy", busy ? "true" : "false");
        state.dropzone.disabled = busy;
        if (state.clearButton) state.clearButton.disabled = busy;
        if (state.applyButton) state.applyButton.disabled = busy;
        if (state.editCurrentButton) state.editCurrentButton.disabled = busy;
        if (state.zoomInput) state.zoomInput.disabled = busy;
        if (state.actionButtons) state.actionButtons.forEach(button => button.disabled = busy);
        if (state.editorCloseButtons) state.editorCloseButtons.forEach(button => button.disabled = busy);
    }

    function setEditorModal(state, open) {
        state.editor.hidden = !open;
        state.editor.setAttribute("aria-hidden", open ? "false" : "true");
        document.body.classList.toggle("menu-image-editor-open", open);
    }

    function revokePreview(state) {
        if (state.previewUrl) {
            URL.revokeObjectURL(state.previewUrl);
            state.previewUrl = null;
        }
    }

    function showPreview(state, url, fileName, bytes) {
        revokePreview(state);
        state.previewUrl = url && url.startsWith("blob:") ? url : null;
        state.preview.src = url || "";
        state.previewWrap.hidden = !url;
        state.previewWrap.classList.toggle("is-visible", Boolean(url));
        state.fileName.textContent = fileName || "";
        state.fileSize.textContent = bytes ? formatBytes(bytes) : "";
    }

    function showCurrentImage(state) {
        const current = state.currentImage;
        if (current) {
            showPreview(state, current, "تصویر فعلی", 0);
            if (state.clearButton) state.clearButton.textContent = "حذف تصویر فعلی";
            if (state.editCurrentButton) state.editCurrentButton.hidden = false;
        } else {
            showPreview(state, "", "", 0);
            if (state.clearButton) state.clearButton.textContent = "لغو انتخاب تصویر";
            if (state.editCurrentButton) state.editCurrentButton.hidden = true;
        }
    }

    function replaceInputFile(state, file) {
        if (typeof DataTransfer === "undefined")
            throw new Error("مرورگر شما آماده‌سازی امن فایل را پشتیبانی نمی‌کند.");

        const transfer = new DataTransfer();
        transfer.items.add(file);
        state.input.files = transfer.files;
    }

    function loadImage(file) {
        return new Promise((resolve, reject) => {
            const url = URL.createObjectURL(file);
            const image = new Image();
            image.onload = () => {
                URL.revokeObjectURL(url);
                resolve(image);
            };
            image.onerror = () => {
                URL.revokeObjectURL(url);
                reject(new Error("باز کردن تصویر ناموفق بود. فایل دیگری را امتحان کنید."));
            };
            image.src = url;
        });
    }

    function drawEditorCanvas(state, size = outputSize) {
        const canvas = document.createElement("canvas");
        canvas.width = size;
        canvas.height = size;
        const context = canvas.getContext("2d", { alpha: true });
        if (!context) throw new Error("ویرایش تصویر در این مرورگر در دسترس نیست.");

        context.fillStyle = "#ffffff";
        context.fillRect(0, 0, size, size);
        context.save();
        context.translate(size / 2, size / 2);
        context.rotate(state.rotation);
        context.scale(state.flipX ? -1 : 1, state.flipY ? -1 : 1);

        const imageWidth = state.image.naturalWidth || state.image.width;
        const imageHeight = state.image.naturalHeight || state.image.height;
        const scale = Math.min(size / imageWidth, size / imageHeight) * state.zoom;
        const width = imageWidth * scale;
        const height = imageHeight * scale;
        context.drawImage(state.image, -width / 2, -height / 2, width, height);
        context.restore();

        return canvas;
    }

    function renderEditor(state) {
        if (!state.image) return;
        syncZoomControls(state);
        const rendered = drawEditorCanvas(state, outputSize);
        const context = state.canvas.getContext("2d", { alpha: true });
        context.clearRect(0, 0, state.canvas.width, state.canvas.height);
        context.drawImage(rendered, 0, 0, state.canvas.width, state.canvas.height);
    }

    function syncZoomControls(state) {
        if (state.zoomInput) {
            state.zoomInput.value = String(Math.min(maximumZoom, Math.max(minimumZoom, state.zoom)));
        }
        if (state.zoomValue) {
            state.zoomValue.textContent = `${Math.round(state.zoom * 100)}٪`;
        }
    }

    function blobFromCanvas(canvas, quality) {
        return new Promise((resolve, reject) => {
            canvas.toBlob(blob => {
                if (!blob) reject(new Error("ساخت WebP ناموفق بود."));
                else if (blob.type && blob.type !== "image/webp") reject(new Error("مرورگر شما تبدیل WebP را پشتیبانی نمی‌کند."));
                else resolve(blob);
            }, "image/webp", quality);
        });
    }

    async function prepareWebp(state) {
        const minimumBytes = Number(state.root.dataset.minBytes) || 10 * 1024;
        const maximumBytes = Number(state.root.dataset.maxBytes) || 15 * 1024;
        let smallestBlob = null;
        let closestBelowMinimum = null;

        for (let size = outputSize; size >= minimumOutputSize; size -= 64) {
            const canvas = drawEditorCanvas(state, size);
            for (let quality = 1; quality >= 0.20; quality -= 0.04) {
                const blob = await blobFromCanvas(canvas, quality);
                if (!smallestBlob || blob.size < smallestBlob.size) {
                    smallestBlob = blob;
                }
                if (blob.size >= minimumBytes && blob.size <= maximumBytes) {
                    return { blob, size, quality, belowMinimum: false };
                }
                if (blob.size < minimumBytes &&
                    (!closestBelowMinimum || blob.size > closestBelowMinimum.blob.size)) {
                    closestBelowMinimum = { blob, size, quality };
                }
            }
        }

        if (closestBelowMinimum)
            return { ...closestBelowMinimum, belowMinimum: true };

        if (smallestBlob)
            throw new Error("حجم تصویر بعد از فشرده‌سازی به ۱۵ کیلوبایت نرسید. تصویر کوچک‌تر یا ساده‌تری انتخاب کنید.");

        throw new Error("فشرده‌سازی تصویر ناموفق بود.");
    }

    function makeWebpFile(blob, originalName) {
        const baseName = String(originalName || "menu-image")
            .replace(/\.[^.]+$/, "")
            .replace(/[^\p{L}\p{N}._-]+/gu, "-") || "menu-image";
        return new File([blob], `${baseName}.webp`, {
            type: "image/webp",
            lastModified: Date.now()
        });
    }

    async function openEditor(state, file) {
        if (!file) return;
        state.sourceFile = file;
        state.applied = false;
        state.image = await loadImage(file);
        state.zoom = 1;
        state.rotation = 0;
        state.flipX = false;
        state.flipY = false;
        syncZoomControls(state);
        setEditorModal(state, true);
        state.removeInput.value = "false";
        renderEditor(state);
        setStatus(state, "تصویر را ویرایش کنید و سپس «ذخیره عکس» را بزنید.");
    }

    async function applyEditor(state) {
        if (!state.image) return;
        setBusy(state, true);
        try {
            const result = await prepareWebp(state);
            const file = makeWebpFile(result.blob, state.sourceFile?.name);
            replaceInputFile(state, file);
            state.applied = true;
            state.removeInput.value = "false";
            setEditorModal(state, false);
            showPreview(state, URL.createObjectURL(result.blob), file.name, result.blob.size);
            if (state.clearButton) state.clearButton.textContent = "لغو تصویر آماده‌شده";
            if (state.sizeSuggestion) {
                const minimum = Math.round((Number(state.root.dataset.minBytes) || 10 * 1024) / 1024);
                const maximum = Math.round((Number(state.root.dataset.maxBytes) || 15 * 1024) / 1024);
                state.sizeSuggestion.textContent = `پیشنهاد ذخیره: ${minimum} تا ${maximum} کیلوبایت؛ حجم آماده‌شده: ${formatBytes(result.blob.size)}.`;
            }
            const sizeMessage = result.belowMinimum
                ? "حجم نهایی کمتر از حد پیشنهادی شد و کیفیت حفظ شد."
                : "حجم نهایی در محدوده‌ی پیشنهادی قرار گرفت.";
            setStatus(state, `تصویر مربعی و WebP آماده شد. ${sizeMessage}`, "success");
        } catch (error) {
            setStatus(state, error?.message || "آماده‌سازی تصویر ناموفق بود.", "error");
        } finally {
            setBusy(state, false);
        }
    }

    async function fetchCurrentImage(state) {
        if (!state.currentImage) return null;
        const response = await fetch(state.currentImage, { credentials: "same-origin" });
        if (!response.ok) throw new Error("دریافت تصویر فعلی برای ویرایش ناموفق بود.");
        const blob = await response.blob();
        return new File([blob], "current-menu-image", { type: blob.type || "image/*", lastModified: Date.now() });
    }

    async function fetchImageFromUrl(url, fileName) {
        if (!url) throw new Error("برای این آیتم تصویری ثبت نشده است.");

        const response = await fetch(url, { credentials: "same-origin" });
        if (!response.ok) throw new Error("دریافت تصویر آیتم انتخاب‌شده ناموفق بود.");

        const blob = await response.blob();
        if (!blob.type || !blob.type.startsWith("image/"))
            throw new Error("فایل تصویر آیتم انتخاب‌شده معتبر نیست.");

        return new File([blob], fileName || "menu-item-source", {
            type: blob.type,
            lastModified: Date.now()
        });
    }

    async function setImageFromUrl(state, url, fileName) {
        if (state.busy) return;

        setBusy(state, true);
        try {
            const file = await fetchImageFromUrl(url, fileName);
            replaceInputFile(state, file);
            showPreview(state, URL.createObjectURL(file), file.name, file.size);
            await openEditor(state, file);
        } catch (error) {
            state.input.value = "";
            state.sourceFile = null;
            state.image = null;
            state.applied = false;
            state.removeInput.value = "false";
            showCurrentImage(state);
            setStatus(state, error?.message || "دریافت تصویر آیتم انتخاب‌شده ناموفق بود.", "error");
        } finally {
            setBusy(state, false);
        }
    }

    function clearSelection(state) {
        const hasNewSelection = Boolean(state.sourceFile || state.applied);
        if (!hasNewSelection && state.currentImage && state.removeInput.value === "true") {
            state.removeInput.value = "false";
            showCurrentImage(state);
            setStatus(state, "تصویر فعلی دوباره فعال شد.", "success");
            return;
        }

        state.input.value = "";
        state.sourceFile = null;
        state.image = null;
        state.applied = false;
        setEditorModal(state, false);
        if (hasNewSelection) {
            state.removeInput.value = "false";
            showCurrentImage(state);
            setStatus(state, "تصویر جدید لغو شد و تصویر فعلی حفظ می‌شود.");
            return;
        }

        state.removeInput.value = state.currentImage ? "true" : "false";
        showPreview(state, "", "", 0);
        if (state.clearButton) state.clearButton.textContent = state.currentImage ? "بازگرداندن تصویر فعلی" : "لغو انتخاب تصویر";
        setStatus(state, state.currentImage ? "تصویر فعلی برای حذف علامت‌گذاری شد." : "انتخاب تصویر لغو شد.");
    }

    function cancelEditor(state) {
        setEditorModal(state, false);
        state.sourceFile = null;
        state.image = null;
        state.applied = false;
        state.input.value = "";
        state.removeInput.value = "false";
        showCurrentImage(state);
        setStatus(state, "ویرایش لغو شد.");
    }

    function initialize(root) {
        if (root.dataset.imageUploadReady === "true") return;
        root.dataset.imageUploadReady = "true";

        const state = {
            root,
            currentImage: root.dataset.currentImage || "",
            input: root.querySelector("[data-image-input]"),
            dropzone: root.querySelector("[data-image-dropzone]"),
            editor: root.querySelector("[data-image-editor]"),
            canvas: root.querySelector("[data-image-canvas]"),
            zoomInput: root.querySelector("[data-image-zoom]"),
            zoomValue: root.querySelector("[data-image-zoom-value]"),
            actionButtons: Array.from(root.querySelectorAll("[data-image-action]")),
            editorCloseButtons: Array.from(root.querySelectorAll("[data-image-editor-close]")),
            applyButton: root.querySelector("[data-image-apply]"),
            cancelEditorButton: root.querySelector("[data-image-editor-cancel]"),
            editCurrentButton: root.querySelector("[data-image-edit-current]"),
            clearButton: root.querySelector("[data-image-clear]"),
            previewWrap: root.querySelector("[data-image-preview-wrap]"),
            preview: root.querySelector("[data-image-preview]"),
            fileName: root.querySelector("[data-image-file-name]"),
            fileSize: root.querySelector("[data-image-file-size]"),
            sizeSuggestion: root.querySelector("[data-image-size-suggestion]"),
            status: root.querySelector("[data-image-status]"),
            removeInput: root.querySelector("[data-image-remove-input]") || { value: "false" },
            sourceFile: null,
            image: null,
            previewUrl: null,
            zoom: 1,
            rotation: 0,
            flipX: false,
            flipY: false,
            applied: false,
            busy: false
        };

        if (!state.input || !state.dropzone || !state.editor || !state.canvas || !state.status) return;
        showCurrentImage(state);

        state.setImageFromUrl = (url, fileName) => setImageFromUrl(state, url, fileName);
        root._menuImageUploader = {
            setImageFromUrl: state.setImageFromUrl
        };
        root.dispatchEvent(new CustomEvent("menu-image-uploader-ready", {
            detail: root._menuImageUploader
        }));

        state.dropzone.addEventListener("click", () => {
            if (!state.busy) state.input.click();
        });

        state.input.addEventListener("change", async () => {
            const file = state.input.files && state.input.files[0];
            if (!file) return;
            try {
                await openEditor(state, file);
            } catch (error) {
                state.input.value = "";
                setStatus(state, error?.message || "باز کردن تصویر ناموفق بود.", "error");
            }
        });

        ["dragenter", "dragover"].forEach(eventName => {
            state.dropzone.addEventListener(eventName, event => {
                event.preventDefault();
                event.stopPropagation();
                if (!state.busy) state.dropzone.classList.add("is-drag-over");
            });
        });
        ["dragleave", "dragend", "drop"].forEach(eventName => {
            state.dropzone.addEventListener(eventName, event => {
                event.preventDefault();
                event.stopPropagation();
                state.dropzone.classList.remove("is-drag-over");
            });
        });
        state.dropzone.addEventListener("drop", event => {
            if (state.busy) return;
            const file = event.dataTransfer?.files?.[0];
            if (!file) return;
            replaceInputFile(state, file);
            state.input.dispatchEvent(new Event("change", { bubbles: true }));
        });

        state.actionButtons.forEach(button => {
            button.addEventListener("click", () => {
                if (!state.image || state.busy) return;
                const action = button.dataset.imageAction;
                if (action === "rotate-left") state.rotation -= Math.PI / 2;
                if (action === "rotate-right") state.rotation += Math.PI / 2;
                if (action === "flip") state.flipX = !state.flipX;
                renderEditor(state);
            });
        });
        state.editorCloseButtons.forEach(button => {
            button.addEventListener("click", () => {
                if (!state.busy) cancelEditor(state);
            });
        });
        document.addEventListener("keydown", event => {
            if (event.key === "Escape" && !state.editor.hidden && !state.busy)
                cancelEditor(state);
        });
        if (state.zoomInput) {
            state.zoomInput.addEventListener("input", () => {
                state.zoom = Number(state.zoomInput.value) || 1;
                renderEditor(state);
            });
        }
        state.applyButton.addEventListener("click", () => applyEditor(state));
        state.cancelEditorButton.addEventListener("click", () => cancelEditor(state));

        if (state.editCurrentButton) {
            state.editCurrentButton.addEventListener("click", async () => {
                try {
                    setBusy(state, true);
                    const file = await fetchCurrentImage(state);
                    await openEditor(state, file);
                } catch (error) {
                    setStatus(state, error?.message || "ویرایش تصویر فعلی ناموفق بود.", "error");
                } finally {
                    setBusy(state, false);
                }
            });
        }
        if (state.clearButton) state.clearButton.addEventListener("click", () => clearSelection(state));

        const form = root.closest("form");
        if (form) {
            form.addEventListener("submit", event => {
                if (state.busy || (state.sourceFile && !state.applied)) {
                    event.preventDefault();
                    setStatus(state, "ابتدا ویرایش تصویر را اعمال کنید و سپس فرم را ثبت کنید.", "error");
                }
            });
        }
    }

    function initializeAll() {
        document.querySelectorAll(selector).forEach(initialize);
    }

    window.MenuImageUpload = window.MenuImageUpload || {};
    window.MenuImageUpload.setImageFromUrl = async function (inputId, url, fileName) {
        const input = document.getElementById(inputId);
        const root = input?.closest(selector);
        if (!root) throw new Error("ویرایشگر تصویر پیدا نشد.");

        if (root._menuImageUploader?.setImageFromUrl)
            return root._menuImageUploader.setImageFromUrl(url, fileName);

        await new Promise((resolve, reject) => {
            const timeout = window.setTimeout(() => {
                root.removeEventListener("menu-image-uploader-ready", onReady);
                reject(new Error("ویرایشگر تصویر هنوز آماده نشده است."));
            }, 5000);
            const onReady = () => {
                window.clearTimeout(timeout);
                resolve();
            };
            root.addEventListener("menu-image-uploader-ready", onReady, { once: true });
        });

        return root._menuImageUploader.setImageFromUrl(url, fileName);
    };

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initializeAll);
    else initializeAll();
})();
