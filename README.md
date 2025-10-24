# Аналитическая платформа релизов в Steam

Прототип аналитической платформы для отслеживания и анализа статистики релизов игр в Steam. Данные о ~4000 релизах за 2025 год собраны с `steampowered.com` и `steamdb.info`.

## Архитектура

### Сервисы (.NET 8)
- **SteamReleaseTracker** - Основной API-сервис
- **SteamParser** - Сервис сбора и парсинга данных

### Базы данных
- **MongoDB** - Основное хранилище данных об играх
- **ClickHouse** - Аналитическая база данных для исторических данных

### Развертывание
- Docker
- Команды запуска:

  `docker compose build --no-cache --progress=plain web steam-parser`
  
  `docker compose up`
## Документация

Доступна через Swagger UI:
- SteamReleaseTracker: `http://localhost:8080/swagger/index.html`
- SteamParser: `http://localhost:8081/swagger/index.html`

## API SteamReleaseTracker

Базовый путь: `/api/v1`

### Получение игр
`GET /games` - Получение игр с фильтрацией и пагинацией

```json
{
  "success": true,
  "data": {
    "games": [
      {
        "id": "68fac377f23aff024293ca9e",
        "steamAppId": "3301060",
        "name": "Desktop Mate",
        "releaseDate": "2025-01-07T00:00:00Z",
        "tags": [
          "Free To Play",
          "Animation & Modeling",
          "Utilities"
        ],
        "platforms": [
          "Windows"
        ],
        "followersCount": 21801,
        "storeUrl": "https://store.steampowered.com/app/3301060",
        "imageUrl": "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3301060/header.jpg?t=1760683183",
        "shortDescription": "Customize your PC with officially licensed, super-cute characters using the next-generation desktop mascot platform, Desktop Mate...",
        "source": "SteamWeb"
      }
    ]
  }
}
```
### Календарь релизов
`GET /games/calendar` - Данные количества релизов по месяцам

```json
{
  "success": true,
  "data": {
    "month": "1",
    "days": [
      {
        "date": "2025-01-05",
        "count": 4
      },
      {
        "date": "2025-01-06",
        "count": 5
      },
      {
        "date": "2025-01-07",
        "count": 7
      }
    ]
  }
}
```

### Аналитика по жанрам
`GET /analytics/genres` - Аналитика по тегам/жанрам и статистика подписчиков

```json
{
  "success": true,
  "data": [
    {
      "genre": "Single-player",
      "games": 3779,
      "avgFollowers": 6556.020375760783
    },
    {
      "genre": "Family Sharing",
      "games": 3504,
      "avgFollowers": 6532.460616438356
    }
  ]
}
```
### Динамика релизов
`GET /analytics/dynamics` - Тренды и динамика релизов

```json
{
  "success": true,
  "data": [
    {
      "month": "2025-09",
      "genres": [
        {
          "genre": "Single-player",
          "games": 421,
          "avgFollowers": 8822.133016627078
        }
      ]
    }
  ]
}
```

### Обновление данных
`POST /analytics/*/update` - Обновление исторических данных по жанрам/трендам

## API SteamParser
Базовый путь: `/api/v1`

### Управление синхронизацией
`POST /Parser/sync/start` - Запуск цикла синхронизации

`POST /Parser/sync/stop` - Остановка цикла синхронизации

`GET /Parser/sync/status` - Статус синхронизации

### Получение данных
`GET /Parser/parse` - Получение обработанных данных

`GET /Parser/month/[year]-[month]` - Данные за конкретный месяц

## Мониторинг
`GET /health` - Статус работы сервисов и подключения к базам данных
