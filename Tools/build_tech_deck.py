from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN

SRC = "Documentation/Templates/Tech_Template.pptx"
DST = "Documentation/SandBoxUranus_Tech.pptx"

prs = Presentation(SRC)
DARK = RGBColor(0x1B, 0x22, 0x2B)
ACCENT = RGBColor(0xC8, 0x4B, 0x1E)


def replace_in_shape(shape, old, new):
    if not shape.has_text_frame:
        return
    for p in shape.text_frame.paragraphs:
        for r in p.runs:
            if old in r.text:
                r.text = r.text.replace(old, new)


def clear_shape(shape):
    if shape.has_text_frame:
        shape.text_frame.clear()


def add_text(slide, left, top, width, height, lines, size=12, color=DARK):
    box = slide.shapes.add_textbox(Inches(left), Inches(top), Inches(width), Inches(height))
    tf = box.text_frame
    tf.word_wrap = True
    tf.clear()
    for i, line in enumerate(lines):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.text = line
        p.space_after = Pt(4)
        p.alignment = PP_ALIGN.LEFT
        for r in p.runs:
            r.font.size = Pt(size)
            r.font.color.rgb = color
            r.font.name = "Arial"
    return box


def remove_shape(shape):
    el = shape._element
    el.getparent().remove(el)


def add_picture(slide, path, left, top, width):
    return slide.shapes.add_picture(path, Inches(left), Inches(top), width=Inches(width))


# --- Slide 1: title
s1 = prs.slides[0]
for sh in s1.shapes:
    replace_in_shape(sh, "«Название проекта»", "Техническое решение")
    replace_in_shape(sh, "Презентация тех. решения", "SandBox Uranus")

# --- Slide 2: general provisions -> project overview
s2 = prs.slides[1]
for sh in s2.shapes:
    if sh.has_text_frame and len(sh.text_frame.text) > 100:
        clear_shape(sh)
        add_text(s2, 0.55, 1.25, 8.6, 3.4, [
            "Интерактивная 3D-песочница распространения радиации со статичной камерой.",
            "Три сценария: бетонные блоки; зеркало + 3 магнита + закрытая коробка;",
            "замедлитель + графитовый стержень (вторичная эмиссия).",
            "Математическое ядро на System.Numerics: каждая частица — отдельный объект.",
            "Встроенные ParticleSystem/VFX запрещены — рендер через GPU instancing.",
            "UI — отдельный модуль на событиях; F1 отключает панели без остановки ядра.",
            "Unity 6000.3.10f1, URP, сборка Windows x86_64.",
        ], size=15)
        break

# --- Slide 3: UI mechanics
s3 = prs.slides[2]
for sh in list(s3.shapes):
    if sh.has_text_frame and sh.text_frame.text.strip() == "-":
        remove_shape(sh)
add_text(s3, 0.5, 1.35, 4.05, 3.9, [
    "Информационная панель: FPS, время ядра, CPU/GPU %, частицы,",
    "объекты и твёрдые преграды (реальные метрики, иначе «н/д»).",
    "Выделение кликом + обводка Quick Outline; перетаскивание мышью",
    "без остановки симуляции; Esc — снять выделение.",
    "Панель свойств: плотность, сила магнита, размер.",
    "Панель излучателя: сфера/конус/луч, rate, speed, lifetime, power, угол.",
    "Панель дозиметров: количество, размер, расстояние.",
    "Управление: сцены, пауза, скорость ×0.25…×4, перезагрузка.",
    "F1 скрывает UI — симуляция продолжает тикать.",
], size=11)
add_picture(s3, "Assets/Screenshots/scene1_final.png", 4.75, 1.35, 4.4)
add_text(s3, 4.75, 3.4, 4.4, 0.3, ["Сцена 1: бетонные блоки, дозиметры, панели UI"], size=9, color=ACCENT)
add_text(s3, 4.75, 3.75, 4.4, 1.6, [
    "Слева — информационная панель и панель излучателя,",
    "справа — управление и свойства выделенного объекта.",
    "Все значения обновляются без остановки симуляции.",
], size=10, color=DARK)

# --- Slide 4: method
s4 = prs.slides[3]
for sh in list(s4.shapes):
    if sh.has_text_frame and sh.text_frame.text.strip() == "-":
        remove_shape(sh)
add_text(s4, 0.5, 1.3, 4.05, 3.9, [
    "Частица: struct Particle; подшаг Δs ≤ 0.12 м, ≤ 256 подшагов/кадр.",
    "Время жизни: L = L0·U(1−v, 1+v), v = 0.35.",
    "Формы потока: сфера / конус / луч (телесный угол, cos, jitter).",
    "Обратные квадраты: I = P·A / max(r², r0²), r0 = 0.25 м.",
    "Преграда: A ← A·exp(−ρ·μ·Δs) — Бугер–Ламберт–Бер.",
    "Зеркало: d' = d − 2(d·n)n.",
    "Магнит: поворот Родрига вокруг B, угол (q/m)·|B|·w·Δt.",
    "Доза: D += I·k·Δt; при D ≥ Dcrit — изотропная вторичная эмиссия.",
    "Блок-схемы: Documentation/BlockSchemes.drawio (экспорт PNG 2x).",
], size=11)
add_picture(s4, "Assets/Screenshots/scene2_final.png", 4.75, 1.3, 4.4)
add_text(s4, 4.75, 3.4, 4.4, 0.3, ["Сцена 2: зеркало → магнит → коробка со щелью"], size=9, color=ACCENT)
add_text(s4, 4.75, 3.75, 4.55, 1.5, [
    "Замер: Box dose ≈85–88 при поле A = 3.0;",
    "при выключенном A — 0.00 (луч упирается в стену).",
    "Post mirror ≈89–91, Reference 0.00.",
    "Сцена 1: 8.05 / 5.18 / 3.74 / 0.58, контроль 0.",
    "Сцена 3: стержень 92.43, кольцо 21.8…44.7.",
], size=10, color=DARK)

# --- Slide 5: interaction system
s5 = prs.slides[4]
for sh in list(s5.shapes):
    if sh.has_text_frame and sh.text_frame.text.strip() == "-":
        remove_shape(sh)
add_text(s5, 0.5, 1.3, 4.05, 3.9, [
    "Слои: Core (System.Numerics) → Runtime (SimulationRuntime) → UI (UIManager).",
    "UI общается с ядром только через свойства и события:",
    "StatsChanged, SelectionChanged, SceneChanged, DosimeterSettingsChanged.",
    "Отключение Canvas/F1 не ломает симуляцию — доказательство разделения.",
    "Рендер частиц: Graphics.RenderMeshInstanced, батч 1023, без ParticleSystem.",
    "Новый тип преграды = SimBody + SimObject; ядро не переписывается.",
    "Выделение/драг — View, не знает о математике.",
    "Тесты: dotnet run --project Tools/CoreTests → 12/12 PASS.",
    "Валидатор сцены: SandBox → Validate Scene → 0 ошибок.",
], size=11)
add_picture(s5, "Assets/Screenshots/scene3_final.png", 4.75, 1.3, 4.4)
add_text(s5, 4.75, 3.4, 4.4, 0.3, ["Сцена 3: замедлитель, стержень, кольцо дозиметров"], size=9, color=ACCENT)
add_text(s5, 4.75, 3.75, 4.55, 1.4, [
    "Производительность: плоский список структур,",
    "инстансный рендер, потолок 20 000 частиц.",
    "Метрики: FrameTimingManager / ProfilerRecorder.",
], size=10, color=DARK)

# --- Slide 6: sources
s6 = prs.slides[5]
for sh in s6.shapes:
    if sh.has_text_frame and "Ссылка на" in sh.text_frame.text:
        clear_shape(sh)
        add_text(s6, 0.7, 2.35, 8.2, 1.6, [
            "https://github.com/1iterallyMe/Sand_Box_Uranus",
            "Unity 6000.3.10f1 · URP · Windows x86_64",
            "Репозиторий должен быть публичным или выдан доступ Professor0Ice",
        ], size=18)
        break

prs.save(DST)
print("saved", DST)
