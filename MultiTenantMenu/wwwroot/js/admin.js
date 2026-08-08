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



