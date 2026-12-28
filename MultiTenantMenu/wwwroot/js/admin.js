// =============================
// Mobile Sidebar
// =============================

const menuToggle = document.getElementById("menuToggle");
const sidebar = document.getElementById("sidebar");
const overlay = document.getElementById("sidebarOverlay");

if (menuToggle) {

    menuToggle.addEventListener("click", function () {

        sidebar.classList.toggle("active");
        overlay.classList.toggle("active");

    });

    overlay.addEventListener("click", function () {

        sidebar.classList.remove("active");
        overlay.classList.remove("active");

    });

}

// =============================
// Toast Notification
// =============================

function showToast(type, title, message) {

    const container = document.getElementById("toastContainer");

    let icon = "✓";

    if (type === "error") icon = "✕";
    if (type === "warning") icon = "!";
    if (type === "info") icon = "i";

    const toast = document.createElement("div");

    toast.className = `custom-toast ${type}`;

    toast.innerHTML = `
    
        <div class="toast-icon">
            ${icon}
        </div>

        <div class="toast-content">

            <div class="toast-title">
                ${title}
            </div>

            <div class="toast-message">
                ${message}
            </div>

        </div>
    
    `;

    container.appendChild(toast);

    setTimeout(() => {

        toast.style.opacity = "0";
        toast.style.transform = "translateY(-10px)";

        setTimeout(() => {

            toast.remove();

        }, 300);

    }, 4000);

}

// =============================
// Auto Validation UI
// =============================

document.querySelectorAll(".form-control, .form-select")
    .forEach(input => {

        input.addEventListener("input", function () {

            if (this.value.trim() !== "") {

                this.classList.add("valid-input");

            } else {

                this.classList.remove("valid-input");

            }

        });

    });

// =============================
// Auto Toggle Menu
// =============================

document.addEventListener("DOMContentLoaded", function () {

    const toggleBtn = document.getElementById("menuToggle");
    const sidebar = document.getElementById("sidebar");

    if (!toggleBtn) return;

    toggleBtn.addEventListener("click", function () {

        // فقط دسکتاپ collapse شود
        if (window.innerWidth > 991) {
            document.body.classList.toggle("sidebar-collapsed");
        }

    });

});

// =============================
// Responsive Sidebar (current layout)
// =============================

(function () {
    const sidebarToggleButton = document.getElementById("sidebarToggle");
    const adminSidebar = document.getElementById("sidebar");
    const adminOverlay = document.getElementById("sidebarOverlay");
    const desktopBreakpoint = 992;
    const storageKey = "admin-sidebar-collapsed";

    if (!sidebarToggleButton || !adminSidebar || !adminOverlay) return;

    const isDesktop = () => window.innerWidth >= desktopBreakpoint;

    const setMobileSidebarState = (isOpen) => {
        adminSidebar.classList.toggle("active", isOpen);
        adminOverlay.classList.toggle("active", isOpen);
    };

    const updateSidebarAria = () => {
        const isOpen = isDesktop()
            ? !document.body.classList.contains("sidebar-collapsed")
            : adminSidebar.classList.contains("active");

        sidebarToggleButton.setAttribute("aria-expanded", String(isOpen));
    };

    const restoreSidebarState = () => {
        if (isDesktop()) {
            let isCollapsed = false;
            try {
                isCollapsed = window.localStorage.getItem(storageKey) === "true";
            } catch {
                isCollapsed = false;
            }

            document.body.classList.toggle("sidebar-collapsed", isCollapsed);
            setMobileSidebarState(false);
        } else {
            document.body.classList.remove("sidebar-collapsed");
        }

        updateSidebarAria();
    };

    sidebarToggleButton.addEventListener("click", function () {
        if (isDesktop()) {
            const isCollapsed = document.body.classList.toggle("sidebar-collapsed");
            try {
                window.localStorage.setItem(storageKey, String(isCollapsed));
            } catch {
                // در صورت نبودن storage، تغییر وضعیت همین نشست همچنان فعال می‌ماند.
            }
        } else {
            setMobileSidebarState(!adminSidebar.classList.contains("active"));
        }

        updateSidebarAria();
    });

    adminOverlay.addEventListener("click", function () {
        setMobileSidebarState(false);
        updateSidebarAria();
    });

    adminSidebar.querySelectorAll("a").forEach(link => {
        link.addEventListener("click", function () {
            if (!isDesktop()) setMobileSidebarState(false);
        });
    });

    window.addEventListener("resize", restoreSidebarState);
    restoreSidebarState();
})();



