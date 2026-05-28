# README 02 — Инструкция по запуску проекта AppFood / Delvian

## Важно

Этот README написан по фактической структуре исходников.  
В текущем окружении сборка не проверялась автоматически, потому что здесь отсутствует установленный `.NET SDK / MAUI`.

Перед рабочим запуском рекомендуется собрать проект локально на вашей машине.

---

## Что нужно для запуска

## 1. Для сервера `ServerFood`
Нужно установить:

- .NET SDK 10
- доступ к сети для вызова GigaChat API, если нужна реальная AI-генерация
- свободный порт `5032`

### Минимально важные переменные окружения для сервера

Рекомендуемые:

- `APPFOOD_DB_ENCRYPTION_KEY`
- `APPFOOD_JWT_SIGNING_KEY`
- `GIGACHAT_CREDENTIALS`

Поддерживаются также варианты через файл:

- `APPFOOD_DB_ENCRYPTION_KEY_FILE`
- `APPFOOD_JWT_SIGNING_KEY_FILE` или `APPFOOD_JWT_KEYRING_JSON_FILE`
- `GIGACHAT_CREDENTIALS_FILE`

Также поддерживается каталог секретов:
- `APPFOOD_SECRETS_DIR`

### Что важно понимать по секретам
- без `APPFOOD_JWT_SIGNING_KEY` auth работать корректно не должен;
- без `APPFOOD_DB_ENCRYPTION_KEY` сервер не должен использовать production-режим БД корректно;
- без `GIGACHAT_CREDENTIALS` сервер всё равно может стартовать, но AI-генерация будет работать в degrade/fallback режиме или с ограничениями.

---

## 2. Для клиента `AppFood`
Нужно установить:

- .NET SDK 10
- MAUI workload
- Android SDK / эмулятор Android для Android-сборки
- Visual Studio с поддержкой MAUI или Rider с поддержкой MAUI

### Целевые framework'и клиента
Проект настроен на:

- `net10.0-android`
- `net10.0-ios`
- `net10.0-maccatalyst`
- `net10.0-windows10.0.19041.0`

На Linux практически реалистичный путь проверки — это сервер.  
Клиент обычно запускать на Windows/macOS.

---

## Быстрый запуск сервера

### Вариант A. PowerShell (Windows)

```powershell
cd ServerFood

$env:ASPNETCORE_ENVIRONMENT="Development"
$env:APPFOOD_DB_ENCRYPTION_KEY="dev-db-key-change-me-1234567890"
$env:APPFOOD_JWT_SIGNING_KEY="dev-jwt-signing-key-change-me-1234567890"
$env:GIGACHAT_CREDENTIALS="your_gigachat_authorization_key"

dotnet restore
dotnet run
```

Ожидаемое поведение:
- сервер поднимается на `http://0.0.0.0:5032`
- в Development должен быть доступен Swagger UI

Проверка:
- `http://localhost:5032/healthz`
- `http://localhost:5032/swagger`

---

### Вариант B. Bash / zsh (macOS / Linux)

```bash
cd ServerFood

export ASPNETCORE_ENVIRONMENT=Development
export APPFOOD_DB_ENCRYPTION_KEY="dev-db-key-change-me-1234567890"
export APPFOOD_JWT_SIGNING_KEY="dev-jwt-signing-key-change-me-1234567890"
export GIGACHAT_CREDENTIALS="your_gigachat_authorization_key"

dotnet restore
dotnet run
```

Проверка:
```bash
curl http://localhost:5032/healthz
```

---

## Что происходит при первом запуске сервера

Сервер:

- создаёт служебные каталоги;
- инициализирует SQLCipher/SQLite;
- поднимает Kestrel на порту `5032`;
- в Development включает Swagger;
- подготавливает базу данных через bootstrap/`EnsureCreated()`.

---

## Быстрый запуск клиента

## Вариант A. Через Visual Studio / Rider
1. Откройте `AppFood.slnx`.
2. Выберите проект запуска `AppFood`.
3. Выберите Android Emulator или Windows target.
4. Убедитесь, что сервер уже поднят.
5. Запустите приложение.

---

## Вариант B. Через CLI для Android
Из корня решения:

```bash
dotnet restore
dotnet build AppFood/AppFood.csproj -f net10.0-android
```

Для запуска на Android-эмуляторе обычно используется IDE, потому что MAUI Android CLI-flow зависит от локального toolchain.

---

## Как направить клиент на локальный сервер

Клиент умеет читать следующие переменные:

- `APPFOOD_API_BASE_URL`
- `APPFOOD_API_BASE_URLS`
- `APPFOOD_API_FALLBACK_IPS`

### Рекомендуемое dev-значение

#### Для Android Emulator
```text
http://10.0.2.2:5032/api
```

#### Для Windows/macOS local run
```text
http://localhost:5032/api
```

---

## Важное замечание по конфигурации клиента

В `ApiService` production endpoint'ы добавлены в список кандидатов всегда.  
Для локальной отладки это неидеально.

### Практическая рекомендация
Для чистой dev-работы используйте один из подходов:

### Подход 1 — через переменную окружения
Задайте:
- `APPFOOD_API_BASE_URL=http://10.0.2.2:5032/api` для Android emulator
- `APPFOOD_API_BASE_URL=http://localhost:5032/api` для desktop/local

### Подход 2 — через временную правку `ApiService`
На период локальной разработки временно закомментируйте production URL'ы в `ResolveBaseUrls()`.

Это грубее, но надёжнее, если нужно гарантированно не ходить на production.

---

## Как проверить, что всё действительно работает

Минимальный smoke-check:

### Сервер
- `GET /healthz` возвращает `status = ok`
- Swagger открывается в Development

### Клиент
1. открывается стартовый экран;
2. переход на экран входа работает;
3. регистрация создаёт аккаунт;
4. вход открывает `AppShell`;
5. генерация отдаёт рецепт;
6. карточка рецепта открывается;
7. избранное переключается;
8. сообщество загружает/публикует пост;
9. холодильник открывается и даёт добавить продукт.

---

## Что нужно знать перед локальной проверкой

## 1. Холодильник не до конца серверный
Клиент умеет fallback в локальное хранение, если серверный CRUD для продуктов недоступен.

Итог:
- визуально экран может “работать”;
- но это не гарантирует реальную серверную синхронизацию.

---

## 2. Редактирование профиля локальное
Изменения профиля после логина сохраняются локально в сессии, а не на полноценный профиль API.

---

## 3. Сообщество частично демонстрационное
Кнопка “Отправить друзьям” не является fully production-ready flow.

---

## Отдельно про `LoogFoof`

Проект можно запускать отдельно.

### Обычный режим
```bash
cd LoogFoof
dotnet run
```

Что делает:
- читает серверный лог;
- показывает новые строки в консоли.

### Режим self-test
```bash
cd LoogFoof
dotnet run -- --security-self-test
```

Что проверяет:
- password hashing;
- legacy password compatibility;
- safe URL validation.

---

## Рекомендуемый порядок первого запуска

1. Поднять `ServerFood` в `Development`.
2. Проверить `http://localhost:5032/healthz`.
3. Открыть Swagger.
4. Настроить клиент на локальный `APPFOOD_API_BASE_URL`.
5. Запустить `AppFood`.
6. Зарегистрировать тестового пользователя.
7. Проверить логин.
8. Проверить генерацию, избранное, профиль, холодильник, сообщество.

---

## Что нужно исправить перед реальным production-использованием

Перед продом не рекомендую считать проект полностью готовым без следующих шагов:

- реализовать server-side update profile;
- реализовать или убрать server CRUD холодильника;
- убрать placeholder/share-заглушки;
- развести dev/stage/prod конфигурации;
- обновить устаревшую документацию;
- проверить Windows packaging или снять обещание поддержки Windows.
