/* GroveMAP: visibility control for each individual password field. */
(function () {
  'use strict';

  document.addEventListener('click', function (event) {
    const toggle = event.target.closest('[data-password-toggle]');
    if (!toggle) return;

    const fieldId = toggle.getAttribute('aria-controls');
    const field = fieldId ? document.getElementById(fieldId) : null;
    if (!field || (field.type !== 'password' && field.type !== 'text')) return;

    const isVisible = field.type === 'password';
    field.type = isVisible ? 'text' : 'password';
    const fieldName = document.querySelector('label[for="' + fieldId + '"]');
    const name = fieldName ? fieldName.textContent.trim().toLowerCase() : 'password';
    const accessibleText = (isVisible ? 'Hide ' : 'Show ') + name;
    toggle.setAttribute('aria-label', accessibleText);
    toggle.setAttribute('title', accessibleText);
    toggle.setAttribute('aria-pressed', isVisible ? 'true' : 'false');
  });
}());
