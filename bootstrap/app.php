<?php
use App\Http\Middleware\EnsureRole;
use Illuminate\Foundation\Application;
use Illuminate\Foundation\Configuration\Exceptions;
use Illuminate\Foundation\Configuration\Middleware;

return Application::configure(basePath: dirname(__DIR__))
    ->withRouting(web: __DIR__.'/../routes/web.php', commands: __DIR__.'/../routes/console.php', health: '/up')
    ->withMiddleware(function (Middleware $middleware): void {
        $middleware->web(append: [\App\Http\Middleware\NormalizeMoney::class]);
        $middleware->trustProxies(at: '*');
        $middleware->alias(['role' => EnsureRole::class]);
        // Xendit's server-to-server webhook cannot carry a CSRF token; it is authenticated by its callback token (and an API re-check) instead.
        $middleware->validateCsrfTokens(except: ['webhooks/xendit']);
    })
    ->withExceptions(function (Exceptions $exceptions): void {})
    ->create();
