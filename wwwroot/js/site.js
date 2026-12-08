// Konfirmasi sebelum menghapus.
document.querySelectorAll("form[data-confirm]").forEach(function (form) {
    form.addEventListener("submit", function (event) {
        if (!window.confirm(form.dataset.confirm)) event.preventDefault();
    });
});

// Tolak foto lebih dari 5 MB sebelum diunggah.
document.querySelectorAll("input[type=file]").forEach(function (input) {
    input.addEventListener("change", function () {
        var file = input.files[0];
        if (file && file.size > 5 * 1024 * 1024) {
            window.alert("Ukuran foto maksimal 5 MB.");
            input.value = "";
        }
    });
});
