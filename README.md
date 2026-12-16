# UrbanHazardMap

Това е нашият курсов проект по „Софтуерни технологии“. Сайт, на който хората могат да подават сигнали за проблеми в града (дупки, паднали дървета, счупени лампи и т.н.), да ги виждат на карта и да организират доброволчески събития, за да ги оправят.

## Какво може да се прави

Без регистрация може да се разглежда картата, сигналите и събитията.

С регистрация може да:
- подадете сигнал със снимка и точка на картата
- видите своите сигнали и дали са одобрени
- потвърдите сигнал на друг човек
- направите събитие или да се запишете за такова
- изтеглите или изтриете данните си

Администраторът одобрява или отхвърля сигналите, отбелязва ги като решени и управлява категориите и институциите. Когато одобри сигнал, институцията получава имейл.

## Какво сме ползвали

- ASP.NET Core 8 MVC
- Entity Framework Core и PostgreSQL
- ASP.NET Core Identity за потребителите
- Leaflet и OpenStreetMap за картата
- MailKit за имейлите, ImageSharp за снимките
- xUnit за тестовете

Кодът е разделен на три проекта: `UrbanHazardMap` (контролери и изгледи), `UrbanHazardMap.Services` (логиката) и `UrbanHazardMap.Data` (модели, база, миграции). Тестовете са в `UrbanHazardMap.Tests`.

## Как се пуска

Трябват .NET 8 SDK и PostgreSQL.

```bash
git clone https://github.com/SlavApostolov/UrbanHazardMap.git
cd UrbanHazardMap
```

Паролите не са в кода. Добавят се с user-secrets (сменете нещата в `<...>`):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=UrbanHazardMap;Username=postgres;Password=<вашата парола>" --project UrbanHazardMap
dotnet user-secrets set "Admin:Email" "<имейл>" --project UrbanHazardMap
dotnet user-secrets set "Admin:Password" "<парола>" --project UrbanHazardMap
```

Паролата на админа трябва да има главна и малка буква, цифра, специален знак и поне 6 символа.

След това:

```bash
dotnet dev-certs https --trust
dotnet run --project UrbanHazardMap --launch-profile https
```

Сайтът се отваря на https://localhost:7240. При първото пускане базата се създава сама и се пълни с категории, институции и примерни сигнали. Примерните събития са с дати спрямо деня на пускането, така че след време може вече да са минали.

### Имейли

Ако не е зададен `Email:Host`, имейлите само се изписват в конзолата. За да се изпращат наистина, трябва да се добавят `Email:Host`, `Email:Port`, `Email:Username`, `Email:Password` и `Email:FromEmail`. За демо е добре да се сложи и `Email:OverrideRecipient` с тестов имейл, за да не получават нищо истинските институции.

## Тестове

```bash
dotnet test
```

## Документация

- [Функционална спецификация](docs/functional_specification.md)
- [Чек-лист за личните данни](docs/gdpr_checklist.md)

## Как работим

Работим по Agile. Всяка задача е issue, правим я в отделен клон и я вкарваме в `dev` с pull request. В `main` е готовата версия.

## Екип

- Slav Apostolov
- Martin Markov
- Usein Halibriam
- Petar Tanev
- Rostislav Balabanov

Лиценз: [MIT](LICENSE)
