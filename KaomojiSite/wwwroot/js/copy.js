// One listener for the whole page (event delegation) instead of one per button.
document.addEventListener('click', async (e) => {
    const btn = e.target.closest('.kaomoji-card');
    if (!btn) return;

    const text = btn.dataset.text;
    try {
        // Modern clipboard API (needs HTTPS or localhost, and a user click).
        await navigator.clipboard.writeText(text);
    } catch {
        // Fallback for older browsers: copy via a temporary hidden textarea.
        const ta = document.createElement('textarea');
        ta.value = text;
        ta.style.position = 'fixed';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.select();
        document.execCommand('copy');
        ta.remove();
    }

    // Brief visual confirmation.
    const original = btn.textContent;
    btn.textContent = 'Copied!';
    setTimeout(() => { btn.textContent = original; }, 1000);
});