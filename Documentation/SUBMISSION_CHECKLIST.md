# Чек-лист сдачи (Google Drive)

Задача проверяется вручную. Папка должна повторять требования конкурса.

## 1. Структура папки на Google Drive

```
SandBox-Uranus/
├── 01_Presentation_SandBoxUranus.pptx      # тех. презентация по шаблону НТО 26/27 VR-Тех
├── 02_Artbook_SandBoxUranus.pptx          # артбук по шаблону НТО 26/27 VR-Артбук (делает команда)
├── 03_Build_Windows.zip                   # Windows x86_64
├── 04_GitHub.txt                          # ссылка на публичный репозиторий
└── 05_GIF/                                # GIF механик для презентации (опционально)
```

`04_GitHub.txt` — одна строка с ссылкой на репозиторий.

Доступ: репозиторий публичный **или** выдан пользователю
`https://github.com/Professor0Ice` (`matt_bmw@mail.ru`).

## 2. Техническая презентация

Шаблон: `Documentation/Templates/Tech_Template.pptx` (скачан с contest.yandex.ru).
Содержание: `Documentation/PRESENTATION_TECH.md`.

Шаблон — 6 слайдов, порядок не меняется:

- [ ] Слайд 1. Титул: проект, команда, год.
- [ ] Слайд 2. Общее положение: убрать инструкционный текст шаблона, оставить
      краткое описание проекта и ограничений.
- [ ] Слайд 3. **Демонстрация UI-механики**: панели, выделение/обводка, drag,
      свойства, излучатель, дозиметры, пауза/скорость/перезагрузка,
      FPS/CPU/GPU/частицы/объекты; GIF + скриншоты.
- [ ] Слайд 4. **Демонстрация метода работы механики**: блок-схемы из
      `Documentation/BlockSchemes.drawio` (PNG 2x) + GIF/скриншот к каждой;
      обоснование формул (обратные квадраты, Бугер–Ламберт–Бер, отражение,
      Родриг, доза, вторичная эмиссия).
- [ ] Слайд 5. **Демонстрация системы взаимодействия**: схема Core/View/Runtime/UI,
      события/интерфейсы, доказательство отключения UI (`F1`), GPU instancing,
      расширяемость `SimBody`.
- [ ] Слайд 6. Исходники: ссылка на GitHub.

Черновик деска уже собран: `Documentation/SandBoxUranus_Tech.pptx` (6 слайдов,
текст + скриншоты сцен 1–3). Осталось добавить GIF и экспортированные блок-схемы
рядом с текстом, затем сохранить как `01_Presentation_SandBoxUranus.pptx`.

Числа для слайдов (Play Mode, 15–18 с): сцена 1 — 8.05 / 5.18 / 3.74 / 0.58,
контроль 0; сцена 2 — `Box dose` ≈85–88 (магнит 3.0) и 0.00 (магнит 0),
`Post mirror` ≈89–91; сцена 3 — стержень 92.43, кольцо 21.8…44.7.

## 3. Артбук

Делает команда по шаблону `Documentation/Templates/Artbook_Template.pptx`.
Требования шаблона: по модели — base color, final render, wireframe.
ТЗ на модели: `Documentation/MODELS_SPEC.md` (габариты, пивоты, материалы,
полигонаж, имена подобъектов). Для рендеров можно использовать префабы и сцены
проекта после интеграции FBX.

## 4. Windows-билд

Модуль `WindowsStandaloneSupport` установлен
(`/Applications/Unity/Hub/Editor/6000.3.10f1/PlaybackEngines`).

1. `File → Build Profiles → Windows` (x86_64, Mono или IL2CPP).
2. Scene: `Assets/Scenes/SampleScene.unity`.
3. Build → `Build/Win64/SandBoxUranus.exe`.
4. Упаковать папку в `03_Build_Windows.zip` (без `_BurstDebugInformation`).

**Сделано:** `Build/Win64/SandBoxUranus.exe` (106 МБ), архив
`Build/SandBoxUranus_Windows.zip` (39 МБ, Burst-папка удалена).

## 5. Репозиторий

- Текущий remote: `https://github.com/1iterallyMe/Sand_Box_Uranus`.
- **Проблема:** ссылка отдаёт 404 (репозиторий приватный/недоступный).
  Нужно сделать публичным или выдать доступ `Professor0Ice`.
- `gh` CLI в окружении не установлен — переключение видимости делать вручную
  в настройках GitHub или через PAT.

Проверить перед сдачей:

- [ ] В репозитории есть `Assets/`, `Packages/`, `ProjectSettings/`, `README.md`,
      `Documentation/`, `Tools/CoreTests`.
- [ ] `Library/`, `Temp/`, `Logs/`, `Build/`, `UserSettings/` не в индексе.
- [ ] Ссылка открывается в режиме инкогнито.
- [ ] При необходимости выдан доступ `Professor0Ice`.

## 6. Что уже готово

- Математическое ядро + 12 оффлайн-тестов (`ALL CORE TESTS PASSED`).
- Три сценария: сцена 1 (затухание), сцена 2 (зеркало + 3 магнита + закрытая
  коробка), сцена 3 (замедлитель + вторичная эмиссия).
- GPU instancing частиц, UI через фасад/события, `F1` — отключение UI.
- Editor-валидатор `SandBox → Validate Scene` (0 ошибок).
- Шаблоны презентации и артбука скачаны в `Documentation/Templates/`.
- ТЗ на модели `Documentation/MODELS_SPEC.md`.

## 7. Что осталось сделать вручную

- [ ] Модели по `MODELS_SPEC.md` → FBX + текстуры → интеграция в префабы.
- [ ] Артбук по шаблону (команда).
- [ ] GIF/скриншоты из билда для слайдов 3–5.
- [ ] Заполнить `Tech_Template.pptx` и собрать `01_Presentation...pptx`.
- [x] Собрать Windows-билд: `Build/SandBoxUranus_Windows.zip`.
- [ ] Открыть доступ к GitHub и записать ссылку в `04_GitHub.txt`.
- [ ] Загрузить папку на Google Drive.
