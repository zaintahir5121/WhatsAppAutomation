// AI Baba — site.js (small UX helpers)

(function () {
  // Default the date input to a sensible year if it's empty.
  document.querySelectorAll('input[type="date"]').forEach(function (el) {
    if (!el.value) {
      el.max = new Date().toISOString().split('T')[0];
    }
  });

  // Smooth scroll for anchor links inside the page.
  document.querySelectorAll('a[href^="#"]').forEach(function (a) {
    a.addEventListener('click', function (e) {
      var id = a.getAttribute('href').slice(1);
      var t = document.getElementById(id);
      if (t) {
        e.preventDefault();
        t.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
    });
  });
})();

window.AiBabaUI = {
  toast: function (msg) {
    var t = document.createElement('div');
    t.className = 'toast show';
    t.textContent = msg;
    document.body.appendChild(t);
    setTimeout(function () { t.classList.remove('show'); }, 2200);
    setTimeout(function () { t.remove(); }, 2700);
  }
};
