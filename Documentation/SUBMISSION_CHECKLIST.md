# Чек-лист сдачи (Google Drive)

Задача проверяется вручную, поэтому важно собрать папку ровно по требованиям.

## 1. Структура папки на Google Drive

```
SandBox-Uranus/
├── 01_Presentation_SandBoxUranus.pptx      # по шаблону «Шаблон-Нто26/27-VR-Тех»
├── 02_Artbook_SandBoxUranus.pptx          # по шаблону «Шаблон-Нто26/27-VR-Артбук»
├── 03_Build_Windows.zip                   # билд под Windows x86_64
├── 04_GitHub.txt                          # ссылка на публичный репозиторий
└── (опционально) 05_GIF/                  # GIF-анимации механик для презентации
```

`04_GitHub.txt` — одна строка, например:
`https://github.com/<owner>/Sand_Box_Uranus`

Доступ: репозиторий публичный **или** выдан пользователю
`https://github.com/Professor0Ice` (`matt_bmw@mail.ru`).

## 2. Презентация (техническая)

- [ ] Титул по шаблону, роли команды, название проекта.
- [ ] Блок-схемы из `Documentation/BlockSchemes.drawio` (4 страницы) вставлены как PNG 2x.
- [ ] Рядом с каждой схемой — GIF/скриншот из **билда**, демонстрирующий механику.
- [ ] Таблица «требование → реализация → файл» (см. `PRESENTATION_TECH.md`, слайд 2).
- [ ] Обоснование моделей: обратные квадраты, Бугер–Ламберт–Бер, отражение, Лоренц, доза.
- [ ] Демонстрация отключения UI (**UI OFF / F1**) как доказательство разделения слоёв.
- [ ] Замеры FPS/CPU/GPU/частиц с трёх сцен.

## 3. Артбук

- [ ] Титул по шаблону, палитра и материалы.
- [ ] По одной модели на разворот: 3/4, крупный план, wireframe, параметры.
- [ ] Указано, что все модели — ProBuilder-префабы, примитивы-плейсхолдеры не используются.
- [ ] Слайд «как построены меши» (ProBuilder + ShapeGenerator), слайд-витрина трёх сцен.

## 4. Билд Windows

Собрать на машине с установленным модулем **Windows Build Support**:

1. `File → Build Profiles → Windows` (x86_64, Mono или IL2CPP).
2. Сцена: `Assets/Scenes/SampleScene.unity`.
3. Проверить на чистой машине: запускается, играет, переключаются сцены, работает мышь.
4. Запаковать папку сборки в `03_Build_Windows.zip` (без `_BurstDebugInformation`).

> В этом окружении установлен только модуль Mac Standalone, поэтому Windows-билд
> нужно собрать на Windows-машине/с установленным модулем. Проект к этому готов:
> дополнительных ассетов и сцен не требуется.

## 5. Репозиторий

Сейчас в проекте есть **вложенный** git-репозиторий `Sand_Box_Uranus/`
(в нём только `.gitignore`), а файлы Unity-проекта лежат уровнем выше и не
отслеживаются. Перед сдачей нужно привести это в порядок, например:

```bash
cd /Users/amirusupov/Desktop/SandBoxUranus
mv Sand_Box_Uranus/.git .git          # поднять git в корень проекта
mv Sand_Box_Uranus/.gitignore .gitignore
rmdir Sand_Box_Uranus
git add -A
git commit -m "Radiation sandbox: core, view, UI, scenes, docs"
git push origin main
```

- [ ] В репозитории есть `Assets/`, `Packages/`, `ProjectSettings/`, `README.md`, `Documentation/`, `Tools/`.
- [ ] `Library/`, `Temp/`, `Logs/`, `Build/` не попали в индекс (см. `.gitignore`).
- [ ] Ссылка в `04_GitHub.txt` открывается в режиме инкогнито.
- [ ] При необходимости выдан доступ `Professor0Ice`.

## 6. Что уже готово в проекте

- Математическое ядро с 12 автотестами (`dotnet run --project Tools/CoreTests`).
- Три сцены, ProBuilder-префабы, GPU instancing, UI через фасад и события.
- Документация: `README.md`, `Documentation/PRESENTATION_TECH.md`,
  `Documentation/ARTBOOK.md`, `Documentation/BlockSchemes.drawio`.

## 7. Осталось сделать вручную

- [ ] Записать GIF/скриншоты из билда (Unity Recorder или OBS).
- [ ] Собрать Windows-билд и ZIP.
- [ ] Перенести тексты и схемы в PPTX-шаблоны организаторов.
- [ ] Проверить вёрстку схем и читаемость подписей на проекторе.
- [ ] Загрузить папку на Google Drive и отправить вердикт OK.
