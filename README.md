# Почерк

Приложение для Windows превращает набранный текст в рукописное изображение. Работает локально. Шрифты, варианты глифов и разметка интерфейса встроены в EXE. Ввод остаётся в памяти приложения до закрытия окна.

**[Скачать Pocherk.exe](https://github.com/Igorr112323/Different-handwriting/raw/refs/heads/main/dist/Pocherk.exe)** · [Пример PNG](docs/example.png) · [Все 16 образцов](docs/samples.png)

## Запуск

1. Запустите `dist\Pocherk.exe` на Windows 10 или 11 с .NET Framework 4.8. Установка шрифтов и доступ в интернет не требуются. Файл не подписан цифровой подписью.
2. Введите или вставьте текст в левое поле. Выберите один из 16 образцов вверху.
3. Нажмите **Сделать** или **Ctrl+Enter**. Результат появится справа. Для нового варианта того же текста нажмите кнопку ещё раз.
4. Нажмите **Ctrl+S**, чтобы сохранить текущий результат в PNG. Сохраняется весь лист с разлиновкой, включая прокручиваемую часть. Измените ширину окна, если нужны другие переносы.

После редактирования или выбора другого образца нажмите «Сделать» заново. Изменение размера окна сохраняет выбранные начертания. Пустые строки, абзацы и повторные пробелы остаются на месте. Табуляция занимает ширину четырёх пробелов.

![Рукописный текст из приложения](docs/example.png)

## Почерки

В первом образце «Прописи» строчные русские и английские буквы рисуются по собственным траекториям Безье. В соседних буквах совпадают точки входа и выхода пера. Для частых букв предусмотрено несколько траекторий. Заглавные буквы, цифры и знаки в этом образце взяты из Bad Script.

Ещё 15 образцов основаны на разных гарнитурах. Для семи из них приложение использует таблицу вариантов начертания, включая формы для начала и конца слова. В Caveat, Shantell Sans и Playpen Sans доступны разные рисунки многих кириллических букв. У остальных гарнитур наборы альтернатив ограничены или отсутствуют. Движок изменяет кривизну штрихов, пропорции и интервалы, а также плавно смещает базовую линию. На каждое нажатие кнопки создаётся новый вариант.

![Одна фраза во всех почерках в порядке слева направо, сверху вниз](docs/samples.png)

## Повторная сборка

В корне репозитория запустите команду в Windows PowerShell. Скрипт использует компилятор C# и библиотеки WPF из .NET Framework. Пакеты NuGet, Python и сеть для сборки не нужны.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Готовый файл появится в `build\Pocherk.exe`. Папка `dist` содержит отдельно проверенную сборку. Для запуска автоматических проверок выполните

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

Проверки из `tests/Checks.cs` загружают ресурсы и проверяют алфавиты, варианты глифов, пробелы, переносы, запасные символы и экспорт. При успехе программа выводит `PASS` и создаёт `build/samples.png` и `build/handwriting.png` для визуального сравнения.

Интерфейс находится в `src/Window.xaml` и `src/App.cs`. Траектории букв описаны в `src/Script.cs`, подбор форм, разбиение на строки и отрисовка — в `src/Ink.cs`. Список гарнитур находится в `src/Hands.cs`.

## Ограничения

- Проверено на Windows 11. Поддерживаются русский алфавит с Ё/ё, английский, цифры и обычная пунктуация. В образце Amatic SC строчные похожи на уменьшенные заглавные.
- Для отсутствующих знаков используются системные гарнитуры Segoe UI, Segoe UI Symbol и Segoe UI Emoji, затем знак вопроса. Сложные эмодзи, комбинируемые диакритические знаки и письмо справа налево могут отображаться упрощённо.
- Это имитация почерка. Отдельные соединения и повторяющиеся формы могут выглядеть механически. Стили с росчерками лучше подходят для коротких фраз.
- PNG создаётся с масштабом до 2×. Для ограничения расхода памяти максимальный размер одной стороны составляет 16 000 пикселей, площадь — около 24 мегапикселей. Если лист слишком велик даже при 1×, сохраните текст по частям.

## Шрифты и лицензии

Гарнитуры получены из [репозитория Google Fonts](https://github.com/google/fonts) и распространяются по [SIL Open Font License 1.1](https://openfontlicense.org/open-font-license-official-text/). Уведомления об авторских правах и тексты лицензий находятся рядом с файлами TTF и встроены в ресурсы EXE.

| Гарнитура и источник | Лицензия и авторы |
| --- | --- |
| [Amatic SC](https://github.com/google/fonts/tree/main/ofl/amaticsc) | [OFL 1.1](fonts/amaticsc.txt) |
| [Bad Script](https://github.com/google/fonts/tree/main/ofl/badscript) | [OFL 1.1](fonts/badscript.txt) |
| [Caveat](https://github.com/google/fonts/tree/main/ofl/caveat) | [OFL 1.1](fonts/caveat.txt) |
| [Comforter](https://github.com/google/fonts/tree/main/ofl/comforter) | [OFL 1.1](fonts/comforter.txt) |
| [Comic Relief](https://github.com/google/fonts/tree/main/ofl/comicrelief) | [OFL 1.1](fonts/comicrelief.txt) |
| [Great Vibes](https://github.com/google/fonts/tree/main/ofl/greatvibes) | [OFL 1.1](fonts/greatvibes.txt) |
| [Hachi Maru Pop](https://github.com/google/fonts/tree/main/ofl/hachimarupop) | [OFL 1.1](fonts/hachimarupop.txt) |
| [Klee One](https://github.com/google/fonts/tree/main/ofl/kleeone) | [OFL 1.1](fonts/kleeone.txt) |
| [Marck Script](https://github.com/google/fonts/tree/main/ofl/marckscript) | [OFL 1.1](fonts/marckscript.txt) |
| [Neucha](https://github.com/google/fonts/tree/main/ofl/neucha) | [OFL 1.1](fonts/neucha.txt) |
| [Pacifico](https://github.com/google/fonts/tree/main/ofl/pacifico) | [OFL 1.1](fonts/pacifico.txt) |
| [Pangolin](https://github.com/google/fonts/tree/main/ofl/pangolin) | [OFL 1.1](fonts/pangolin.txt) |
| [Playpen Sans](https://github.com/google/fonts/tree/main/ofl/playpensans) | [OFL 1.1](fonts/playpensans.txt) |
| [Shantell Sans](https://github.com/google/fonts/tree/main/ofl/shantellsans) | [OFL 1.1](fonts/shantellsans.txt) |
| [Yomogi](https://github.com/google/fonts/tree/main/ofl/yomogi) | [OFL 1.1](fonts/yomogi.txt) |

Для Yomogi, Hachi Maru Pop и Klee One оставлены подмножества символов, внутренние имена изменены на InkSubset-yomogi, InkSubset-hachimarupop и InkSubset-kleeone. Эти подмножества также распространяются по OFL 1.1. Остальные TTF включены без изменений.

Для сопровождающих проекта в `tools/prepare.py` приведена подготовка шрифтов и `fonts/variants.dat`. Скрипт принимает папку с исходными каталогами семейств Google Fonts из `ofl`, по одному выбранному TTF и OFL.txt на семейство. Применялся Python 3.12 с fontTools 4.69.1. При замене TTF проверьте индексы GSUB и заново подготовьте таблицу. В обычной сборке используется готовая таблица.
