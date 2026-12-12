FROM node:22-bookworm-slim AS frontend

WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM php:8.3-apache

RUN apt-get update && apt-get install -y \
    libpq-dev libonig-dev libicu-dev \
    libzip-dev unzip git \
    && docker-php-ext-install \
    pdo_pgsql pgsql mbstring intl zip bcmath \
    && rm -rf /var/lib/apt/lists/*

COPY --from=composer:2 /usr/bin/composer /usr/bin/composer

WORKDIR /var/www/html
COPY . .

RUN mkdir -p storage/framework/cache/data \
    storage/framework/sessions \
    storage/framework/views \
    storage/logs bootstrap/cache

RUN composer install --no-dev \
    --optimize-autoloader --no-interaction

COPY --from=frontend /app/public/build ./public/build

RUN printf '%s\n' \
    '<VirtualHost *:10000>' \
    'DocumentRoot /var/www/html/public' \
    '<Directory /var/www/html/public>' \
    'Require all granted' \
    'AllowOverride None' \
    'DirectoryIndex index.php' \
    'FallbackResource /index.php' \
    '</Directory>' \
    '</VirtualHost>' \
    > /etc/apache2/sites-available/000-default.conf

RUN sed -i 's/Listen 80/Listen 10000/' \
    /etc/apache2/ports.conf

RUN chown -R www-data:www-data \
    storage bootstrap/cache

EXPOSE 10000

CMD ["sh", "-c", "php artisan route:clear && php artisan config:cache && php artisan migrate --force && php artisan route:list --path=webhooks && exec apache2-foreground"]