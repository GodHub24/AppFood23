# Android: подключение AppFood к локальному ServerFood

Если приложение показывает ошибку подключения к `127.0.0.1:5032`, причина обычно в том, что Android не видит компьютер-разработчик по адресу `127.0.0.1`.

## Android Emulator

1. Запустите сервер:

```powershell
dotnet run --project ServerFood/ServerFood.csproj --urls "http://0.0.0.0:5032"
```

2. Запустите приложение AppFood на Android Emulator.

В проекте уже прописан адрес `http://10.0.2.2:5032/api`. Для Android Emulator это адрес компьютера, на котором запущен ServerFood.

## Реальный телефон по USB

1. Подключите телефон по USB.
2. Выполните:

```powershell
adb reverse tcp:5032 tcp:5032
```

3. Запустите сервер:

```powershell
dotnet run --project ServerFood/ServerFood.csproj --urls "http://0.0.0.0:5032"
```

Можно также запустить готовый скрипт:

```powershell
./scripts/run-server-and-adb-reverse.ps1
```

## Реальный телефон по Wi-Fi

1. Узнайте IP компьютера в локальной сети, например `192.168.1.25`.
2. Запустите ServerFood:

```powershell
dotnet run --project ServerFood/ServerFood.csproj --urls "http://0.0.0.0:5032"
```

3. Разрешите входящие подключения к порту `5032` в Windows Firewall.
4. Укажите базовый адрес API вида:

```text
http://192.168.1.25:5032/api
```

В коде разрешены локальные HTTP-адреса: `localhost`, `127.0.0.1`, `10.0.2.2`, а также частные IP-сети `10.x.x.x`, `172.16-31.x.x`, `192.168.x.x`.
