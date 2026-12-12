@props([
    'name',
    'label',
    'autocomplete' => 'off',
    'placeholder' => '',
    'minlength' => null,
])
<div class="password-group">
    <label for="{{ $name }}" class="password-label">{{ $label }}</label>
    <div class="password-field">
        <input
            id="{{ $name }}"
            name="{{ $name }}"
            type="password"
            required
            autocomplete="{{ $autocomplete }}"
            @if($placeholder) placeholder="{{ $placeholder }}" @endif
            @if($minlength) minlength="{{ $minlength }}" @endif
        >
        <button
            type="button"
            class="password-toggle"
            data-password-toggle
            aria-controls="{{ $name }}"
            aria-label="Show {{ strtolower($label) }}"
            aria-pressed="false"
            title="Show {{ strtolower($label) }}"
        >
            <svg class="password-eye-open" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7-10-7-10-7Z"/>
                <circle cx="12" cy="12" r="3"/>
            </svg>
            <svg class="password-eye-closed" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M3 3l18 18M10.6 5.1A10.6 10.6 0 0 1 12 5c6.5 0 10 7 10 7a14.7 14.7 0 0 1-3.2 4.1M6.2 6.4C3.4 8.3 2 12 2 12s3.5 7 10 7c1.8 0 3.4-.5 4.7-1.2"/>
                <path d="M10 10a3 3 0 0 0 4 4"/>
            </svg>
        </button>
    </div>
</div>
