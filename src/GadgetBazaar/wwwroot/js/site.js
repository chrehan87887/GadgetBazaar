// GadgetBazaar small client-side helpers (Bootstrap + jQuery validation do the heavy lifting).
document.addEventListener('DOMContentLoaded', function () {
    // Confirm before destructive actions: <button data-confirm="Are you sure?">
    document.querySelectorAll('[data-confirm]').forEach(function (el) {
        el.addEventListener('click', function (e) {
            if (!window.confirm(el.getAttribute('data-confirm'))) e.preventDefault();
        });
    });

    // Checkout: toggle between saved address and new-address form.
    var useNew = document.getElementById('useNewAddress');
    var newForm = document.getElementById('newAddressForm');
    var saved = document.getElementById('savedAddresses');
    function syncCheckout() {
        if (!useNew || !newForm) return;
        newForm.style.display = useNew.checked ? 'block' : 'none';
        if (saved) saved.style.opacity = useNew.checked ? '0.5' : '1';
    }
    if (useNew) { useNew.addEventListener('change', syncCheckout); syncCheckout(); }
});
