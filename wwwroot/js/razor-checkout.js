(() => {
    const button = document.getElementById("checkout-open");
    const form = document.getElementById("checkout-verify");
    const status = document.getElementById("checkout-status");
    if (!button || !form || !status) return;

    button.addEventListener("click", () => {
        if (typeof window.Razorpay !== "function") {
            status.textContent = "Razorpay checkout could not be loaded.";
            return;
        }

        button.disabled = true;
        const checkout = new window.Razorpay({
            key: button.dataset.key,
            order_id: button.dataset.order,
            amount: Number(button.dataset.amount),
            currency: button.dataset.currency,
            name: "MDMS",
            modal: { ondismiss: () => {
                status.textContent = "Checkout closed. Check payment status if you completed payment.";
                button.disabled = false;
            } },
            handler: (result) => {
                form.elements.namedItem("RazorpayOrderId").value = result.razorpay_order_id;
                form.elements.namedItem("RazorpayPaymentId").value = result.razorpay_payment_id;
                form.elements.namedItem("RazorpaySignature").value = result.razorpay_signature;
                status.textContent = "Verifying payment with MDMS.";
                form.requestSubmit();
            }
        });
        checkout.on("payment.failed", () => {
            status.textContent = "Razorpay reported a failed payment attempt.";
        });
        checkout.open();
    });
})();
