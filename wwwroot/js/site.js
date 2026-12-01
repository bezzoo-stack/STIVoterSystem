// STI Voter System - shared client-side behaviour
(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {

        // ----- Mobile header navigation toggle -----
        var navToggle = document.querySelector(".site-header .nav-toggle");
        if (navToggle) {
            var nav = document.querySelector(".site-nav");

            navToggle.addEventListener("click", function () {
                if (!nav) return;
                var isOpen = nav.classList.toggle("open");
                navToggle.setAttribute("aria-expanded", isOpen ? "true" : "false");
            });

            // Close the menu after tapping a link.
            if (nav) {
                nav.querySelectorAll("a").forEach(function (link) {
                    link.addEventListener("click", function () {
                        nav.classList.remove("open");
                        navToggle.setAttribute("aria-expanded", "false");
                    });
                });
            }
        }

        // ----- Sidebar toggle (student / admin layouts) -----
        var sidebarToggle = document.querySelector(".sidebar-toggle");
        if (sidebarToggle) {
            var sidebar = document.getElementById("sidebar");
            var sidebarBackdrop = document.getElementById("sidebar-backdrop");

            function setSidebar(open) {
                if (sidebar) sidebar.classList.toggle("open", open);
                if (sidebarBackdrop) sidebarBackdrop.classList.toggle("open", open);
                sidebarToggle.setAttribute("aria-expanded", open ? "true" : "false");
                document.body.classList.toggle("sidebar-open", open);
            }

            sidebarToggle.addEventListener("click", function () {
                setSidebar(!(sidebar && sidebar.classList.contains("open")));
            });

            if (sidebarBackdrop) {
                sidebarBackdrop.addEventListener("click", function () { setSidebar(false); });
            }

            // Close the sidebar when clicking outside of it on small screens.
            document.addEventListener("click", function (event) {
                if (sidebar && sidebar.classList.contains("open")) {
                    if (!sidebar.contains(event.target) && !sidebarToggle.contains(event.target)) {
                        setSidebar(false);
                    }
                }
            });

            // Close after a sidebar link is tapped.
            if (sidebar) {
                sidebar.querySelectorAll(".sidebar-nav a").forEach(function (link) {
                    link.addEventListener("click", function () { setSidebar(false); });
                });
            }
        }

        // ----- Ballot: selectable candidate cards -----
        var radios = document.querySelectorAll(".ballot-candidate input[type='radio']");
        radios.forEach(function (radio) {
            radio.addEventListener("change", function () {
                var card = radio.closest(".ballot-candidate");
                if (!card) return;

                // Un-highlight every card sharing the same radio name (same position).
                var sameGroup = document.querySelectorAll(
                    ".ballot-section input[name='" + radio.name + "']"
                );
                sameGroup.forEach(function (input) {
                    if (input.closest(".ballot-candidate")) {
                        input.closest(".ballot-candidate").classList.remove("selected");
                    }
                });

                if (radio.checked) {
                    card.classList.add("selected");
                }
            });
        });

        // ----- Ballot validation before review -----
        var ballotForm = document.getElementById("ballot-form");
        if (ballotForm) {
            ballotForm.addEventListener("submit", function (event) {
                var sections = ballotForm.querySelectorAll(".ballot-section");
                var missing = [];

                sections.forEach(function (section) {
                    var checked = section.querySelector("input[type='radio']:checked");
                    var positionName = section.getAttribute("data-position") || "a position";
                    if (!checked) {
                        missing.push(positionName);
                    }
                });

                if (missing.length > 0) {
                    event.preventDefault();
                    var message = "Please select a candidate for: " + missing.join(", ") + ".";
                    var errorBox = document.getElementById("ballot-error");
                    if (errorBox) {
                        errorBox.textContent = message;
                        errorBox.style.display = "block";
                        errorBox.setAttribute("role", "alert");
                    } else {
                        alert(message);
                    }
                    window.scrollTo({ top: 0, behavior: "smooth" });
                }
            });
        }

        // ----- Generic confirm modal (data-form + data-message) -----
        var confirmButtons = document.querySelectorAll("[data-confirm-form]");
        confirmButtons.forEach(function (button) {
            button.addEventListener("click", function () {
                var formSelector = button.getAttribute("data-confirm-form");
                var message = button.getAttribute("data-message") ||
                    "Are you sure you want to continue? This action cannot be undone.";
                var targetForm = document.querySelector(formSelector);
                if (!targetForm) return;

                var modal = document.getElementById("confirm-modal");
                var backdrop = document.getElementById("confirm-modal-backdrop");
                if (!modal || !backdrop) return;

                modal.querySelector(".modal-message").textContent = message;
                modal.querySelector(".modal-confirm").onclick = function () {
                    targetForm.submit();
                };
                backdrop.classList.add("open");
            });
        });

        // ----- Close modal -----
        var modalCancel = document.querySelectorAll("[data-modal-close]");
        modalCancel.forEach(function (button) {
            button.addEventListener("click", function () {
                var backdrop = document.getElementById("confirm-modal-backdrop");
                if (backdrop) backdrop.classList.remove("open");
            });
        });

        // ----- Hide alerts after a few seconds -----
        var alerts = document.querySelectorAll(".alert");
        alerts.forEach(function (alert) {
            setTimeout(function () {
                alert.style.transition = "opacity 0.4s ease";
                alert.style.opacity = "0";
                setTimeout(function () { alert.remove(); }, 450);
            }, 6000);
        });

        // ----- Count-up animation for numeric stat values -----
        var prefersReduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        if (!prefersReduced) {
            var statValues = document.querySelectorAll(".dash-stat .value, .stat-card .stat-value");
            statValues.forEach(function (el) {
                var raw = (el.textContent || "").trim();
                var match = raw.match(/^([0-9][0-9,]*(?:\.[0-9]+)?)(.*)$/);
                if (!match) return;

                var target = parseFloat(match[1].replace(/,/g, ""));
                if (!isFinite(target)) return;

                var suffix = match[2] || "";
                var decimals = (match[1].split(".")[1] || "").length;
                var duration = 900;
                var startedAt = null;

                el.textContent = (0).toFixed(decimals) + suffix;

                function tick(timestamp) {
                    if (startedAt === null) startedAt = timestamp;
                    var progress = Math.min((timestamp - startedAt) / duration, 1);
                    var eased = 1 - Math.pow(1 - progress, 3);
                    el.textContent = (target * eased).toFixed(decimals) + suffix;

                    if (progress < 1) {
                        requestAnimationFrame(tick);
                    } else {
                        el.textContent = raw;
                    }
                }

                requestAnimationFrame(tick);
            });
        }

        // ----- Print buttons -----
        document.querySelectorAll("[data-print]").forEach(function (button) {
            button.addEventListener("click", function () { window.print(); });
        });

        // ----- Prevent duplicate submits by locking POST forms while they send -----
        document.querySelectorAll("form").forEach(function (form) {
            if ((form.getAttribute("method") || "get").toLowerCase() !== "post") return;

            form.addEventListener("submit", function (event) {
                if (event.defaultPrevented) return;

                var buttons = form.querySelectorAll("button[type='submit'], input[type='submit']");
                setTimeout(function () {
                    if (event.defaultPrevented) return;
                    buttons.forEach(function (button) {
                        button.disabled = true;
                        button.classList.add("is-loading");
                    });
                }, 0);
            });
        });

        // ----- Button click ripple -----
        document.querySelectorAll(".btn").forEach(function (btn) {
            btn.addEventListener("click", function (event) {
                if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;

                var rect = btn.getBoundingClientRect();
                var size = Math.max(rect.width, rect.height) * 2;
                var x = event.clientX ? event.clientX - rect.left : rect.width / 2;
                var y = event.clientY ? event.clientY - rect.top : rect.height / 2;

                var ripple = document.createElement("span");
                ripple.className = "btn-ripple";
                ripple.style.width = size + "px";
                ripple.style.height = size + "px";
                ripple.style.left = (x - size / 2) + "px";
                ripple.style.top = (y - size / 2) + "px";
                btn.appendChild(ripple);

                setTimeout(function () {
                    if (ripple.parentNode) ripple.parentNode.removeChild(ripple);
                }, 620);
            });
        });
    });

    /* ============================================================
       Scroll reveal - sections fade + slide up into view.
       Ultra-lightweight: one IntersectionObserver, transform/opacity
       only, and fully disabled for prefers-reduced-motion.
       ============================================================ */

    // Mark major page blocks so they animate in as they scroll into view.
    // The attribute is added here (not in markup) so the page still renders
    // fully when JavaScript is disabled.
    document.querySelectorAll(".section, .position-group, .result-block").forEach(function (el) {
        el.setAttribute("data-reveal", "");
    });

    var revealEls = document.querySelectorAll("[data-reveal]");
    if (revealEls.length > 0 && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
        var revealObserver = new IntersectionObserver(function (entries, observer) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting && entry.intersectionRatio > 0) {
                    entry.target.classList.add("revealed");
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.01, rootMargin: "0px 0px -40px 0px" });

        revealEls.forEach(function (el) { revealObserver.observe(el); });
    } else {
        // Reduced motion or no match: just show everything immediately.
        revealEls.forEach(function (el) { el.classList.add("revealed"); });
    }

    /* ============================================================
       Buttons - subtle press feedback (black/white).
       ============================================================ */
    var pressButtons = document.querySelectorAll(".btn:not(.btn-plain)");
    pressButtons.forEach(function (btn) {
        btn.addEventListener("mousedown", function () { btn.classList.add("pressed"); });
        ["mouseup", "mouseleave"].forEach(function (eventName) {
            btn.addEventListener(eventName, function () { btn.classList.remove("pressed"); });
        });
    });

    /* ============================================================
       Toast helper - black/white, slide-in top-right.
       Usage: showToast("Student account updated.", "success" | "error")
       ============================================================ */
    window.showToast = function (message, type) {
        var stack = document.querySelector(".toast-stack");
        if (!stack) {
            stack = document.createElement("div");
            stack.className = "toast-stack";
            document.body.appendChild(stack);
        }

        var toast = document.createElement("div");
        toast.className = "toast" + (type === "error" ? " toast-error" : "");
        toast.setAttribute("role", type === "error" ? "alert" : "status");
        toast.textContent = message;
        stack.appendChild(toast);

        setTimeout(function () {
            toast.classList.add("out");
            setTimeout(function () {
                if (toast.parentNode) toast.parentNode.removeChild(toast);
            }, 300);
        }, 3400);
    };
})();