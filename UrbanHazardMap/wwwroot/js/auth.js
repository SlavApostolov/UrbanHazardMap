document.addEventListener("DOMContentLoaded", function () {

    const buttons = document.querySelectorAll(
        ".auth-password-toggle"
    );

    buttons.forEach(function (button) {

        button.addEventListener("click", function () {

            const targetId = button.dataset.passwordTarget;
            const input = document.getElementById(targetId);
            const icon = button.querySelector("i");

            if (!input) {
                return;
            }

            const isHidden = input.type === "password";

            input.type = isHidden ? "text" : "password";

            button.setAttribute(
                "aria-label",
                isHidden ? "Hide password" : "Show password"
            );

            button.setAttribute(
                "aria-pressed",
                String(isHidden)
            );

            if (icon) {
                icon.classList.toggle("bi-eye", !isHidden);
                icon.classList.toggle("bi-eye-slash", isHidden);
            }

        });

    });

});