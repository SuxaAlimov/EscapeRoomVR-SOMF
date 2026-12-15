# Защита P38: 8 минут + 7 минут вопросов

В расписании видна строка P38 «VR escape room assistance», 15:15–15:30,
Po'latov Sunnat 220063 и Alimov Sukhrob 220386. Дата на снимке не видна.
Проверьте полный график и отдельное объявление о сроке отправки.

Основной экран — Poster_A1.pdf. Печатать постер и открывать отдельную большую
презентацию не требуется. Slides/Defense_with_5_Screenshots — дополнительный материал.

| Время | Кто | Что объясняет |
|---|---|---|
| 0–1 мин | Сухроб | Задача, почему ранняя/поздняя помощь мешает, исследовательский вопрос |
| 1–2 мин | Суннат | Связанные работы из Proposal и выбор baseline: agent-player отличается от human-helper |
| 2–3 мин | Сухроб | Unity capture → Python CLIP → память/граф → решение → UI |
| 3–4 мин | Суннат | Роль CV и отдельные engine-сигналы; один набор данных для сравнения |
| 4–5 мин | Сухроб | Визуальный аудит 14/20 vs 13/20; ошибка с пианино |
| 5–6 мин | Суннат | 13 окон, F1=0.50, равенство графа и generic; ограничения |
| 6–7 мин | Сухроб | Настоящий живой пример в Unity; не подменять его HTML-повтором |
| 7–8 мин | Суннат | Показать напоминание/погоню, если возникли; иначе открыть честно обозначенный PDF со скриншотами |

Короткий related-work текст на английском:
“Our submitted Proposal discusses escape-room benchmarks such as MM-Escape and
VisEscape, where the AI is the player. Our task is different: the human plays,
and the assistant chooses whether and how much to help. We compare a visual
policy, an idle timer and a matched-input generic policy. We did not reproduce
those benchmark implementations, and our current pilot does not establish a
general graph advantage.”

После 8 минут — вопросы. Каждый должен объяснить свои реальные действия,
теорию метода, входы/выходы кода и ограниченность результатов.

Заранее открыть: постер PDF, Unity, PowerShell с LIVE AGENT READY,
пять исходников в VS Code, Research_Paper.pdf и PDF пяти скриншотов.
PowerShell — только запуск; Python-процесс должен работать. Окно можно свернуть.
