# Printer Test Run

**A lightweight Windows tray utility that reminds you to print a periodic test page so the printhead of your inkjet printer doesn't dry out.**

Printers that sit idle suffer from dried ink in the nozzles: colors disappear, bands appear, and the head can clog permanently. Printer Test Run keeps track of the last print and gently reminds you when it's time for a short test run — it takes one sheet of paper and a minimal amount of ink.

---

## Features

- **Tray icon** — quick access: *Print test page*, *Show test page* (preview), *Settings*, *Exit*.
- **Smart interval** — the app analyzes the printer name and picks the right schedule:
  - cartridge inkjet (Epson, Canon, HP DeskJet, Brother inkjet…) — every **3 days**;
  - ink-tank systems (Epson EcoTank, Canon MegaTank, HP Smart Tank, CISS) — every **4 days**;
  - laser printers — every **30 days** (toner doesn't dry out);
  - smart mode can be turned off to set any interval from 1 to 60 days manually.
- **One-page test sheet** — nozzle check for all 4 channels (CMYK), composite colors (R/G/B, gray), solid color bars, gradients, thin lines and small text. Everything fits on a single A4 or A5 sheet.
- **Reminders** — a window or a compact message that stays on top without stealing focus, light or dark theme, "remind in 12 hours" snooze.
- **Print quality** — Standard / High / Draft to save ink.
- **Paper format** — A4 or A5.
- **Auto-start with Windows** (can be disabled in settings).
- **Languages** — English, Russian, German, Spanish, French, Chinese, Ukrainian. The language is detected from the system during installation and can be switched at any moment in settings — the tray menu updates instantly, without restarting the app.
- **Auto-update** — the app checks GitHub Releases and can update itself.

## Screenshots

### Settings

![Settings window](docs/settings.jpg)

### Installer

![Installer window](docs/setup.jpg)

## Installation

1. Download **Setup.exe** from the [Releases](../../releases) page.
2. Run it, choose an installation folder (by default `%LOCALAPPDATA%\Programs\PrinterTestRun`) and click **Install**.
3. The app starts right away and lives in the tray.

**Uninstall:** Windows Settings → Apps → *Printer test run 1.0* → Uninstall (or run `Uninstall Printer test run.exe` from the installation folder).

## Build from source

The project has no external dependencies — only .NET Framework and the built-in C# compiler:

```
csc /target:winexe /out:PrinterTestRun.exe Program.cs I18n.cs
csc /target:winexe /out:Setup.exe Setup.cs /resource:PrinterTestRun.exe,app.bin
```

`Setup.exe` embeds `PrinterTestRun.exe` as the `app.bin` resource, so a single file is enough for distribution.

## Settings file

Settings are stored in `%LOCALAPPDATA%\PrinterTestRun\settings.txt` as `key=value` pairs:

| Key | Meaning |
| --- | --- |
| `printer` | selected printer name |
| `smart` | smart interval on/off |
| `interval` | manual interval in days (1–60) |
| `paper` | `true` = A4, `false` = A5 |
| `quality` | 0 = standard, 1 = high, 2 = draft |
| `autostart` | start with Windows |
| `lang` | interface language code |
| `theme` | reminder window theme (`light` / `dark`) |
| `notify` | reminder style (`window` / `message`) |
| `lastPrint`, `lastReminder` | timestamps |

---

# На русском

**Компактная утилита для Windows в трее, которая напоминает о периодическом печати тест-страницы, чтобы печатающая головка струйного принтера не засохла.**

Принтер, который простаивает, страдает от засохшей краски в соплах: пропадают цвета, появляются полосы, а головка может залечь намертво. Printer Test Run помнит, когда была последняя печать, и вовремя мягко напоминает, что пора сделать короткий прогон — на одном листе бумаги и с минимальным расходом краски.

## Возможности

- **Иконка в трее** — быстрый доступ: *Печать тест-страницы*, *Показать тест-страницу* (просмотр), *Настройки*, *Выход*.
- **Умный интервал** — программа анализирует название принтера и сама подбирает расписание:
  - струйный с картриджами (Epson, Canon, HP DeskJet, Brother и т.д.) — раз в **3 дня**;
  - баковая система / CISS (Epson EcoTank, Canon MegaTank, HP Smart Tank) — раз в **4 дня**;
  - лазерный принтер — раз в **30 дней** (тонер не засыхает);
  - умный режим можно отключить и выставить любой интервал от 1 до 60 дней вручную.
- **Тест-страница на одном листе** — проверка всех 4 каналов (CMYK), составные цвета (R/G/B, серый), плотные цветные полосы, градиенты, тонкие линии и мелкий текст. Всё помещается на один лист A4 или A5.
- **Напоминания** — окно или компактное сообщение поверх остальных окон, не перехватывая фокус; светлая или тёмная тема; откладывание «напомнить через 12 часов».
- **Качество печати** — стандартное / высокое / черновик (экономия краски).
- **Формат бумаги** — A4 или A5.
- **Автозапуск с Windows** (можно отключить в настройках).
- **Языки** — английский, русский, немецкий, испанский, французский, китайский, украинский. Язык определяется по системе при установке и может быть переключён в любой момент в настройках — меню трея обновляется сразу, без перезапуска программы.
- **Автообновление** — программа проверяет релизы на GitHub и умеет обновлять себя сама.

## Скриншоты

### Настройки

![Окно настроек](docs/settings.jpg)

### Установщик

![Окно установщика](docs/setup.jpg)

## Установка

1. Скачайте **Setup.exe** со страницы [Releases](../../releases).
2. Запустите его, выберите папку установки (по умолчанию `%LOCALAPPDATA%\Programs\PrinterTestRun`) и нажмите **Установить**.
3. Программа сразу запустится и будет жить в трее.

**Удаление:** Параметры Windows → Приложения → *Printer test run 1.0* → Удалить (или запустите `Uninstall Printer test run.exe` из папки установки).

## Сборка из исходников

В проекте нет внешних зависимостей — нужны только .NET Framework и встроенный компилятор C#:

```
csc /target:winexe /out:PrinterTestRun.exe Program.cs I18n.cs
csc /target:winexe /out:Setup.exe Setup.cs /resource:PrinterTestRun.exe,app.bin
```

`Setup.exe` вшивает в себя `PrinterTestRun.exe` в виде ресурса `app.bin`, поэтому для распространения достаточно одного файла.

## Файл настроек

Настройки хранятся в `%LOCALAPPDATA%\PrinterTestRun\settings.txt` в формате `key=value`:

| Ключ | Значение |
| --- | --- |
| `printer` | выбранный принтер |
| `smart` | умный интервал вкл/выкл |
| `interval` | интервал вручную, дней (1–60) |
| `paper` | `true` = A4, `false` = A5 |
| `quality` | 0 = стандартное, 1 = высокое, 2 = черновик |
| `autostart` | автозапуск с Windows |
| `lang` | код языка интерфейса |
| `theme` | тема окна напоминания (`light` / `dark`) |
| `notify` | стиль напоминания (`window` / `message`) |
| `lastPrint`, `lastReminder` | отметки времени |

## Поддержка

❤️ [Поддержать проект](https://www.donationalerts.com/r/trido)
