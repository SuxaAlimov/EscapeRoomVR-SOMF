# Концовки после красной двери

Главная сцена: `Assets/Escape ROOM BEGINING SLENDRINA.unity`.

## Ключи

- Шесть золотых фрагментов остаются основной задачей: один за случайной картиной вне комнаты 1, один на открытой стене, четыре в тайниках.
  Скрытая часть меняет картину при каждом новом запуске; картину нужно уронить.
- Золотой ключ расходуется при открытии красной двери: исчезает из руки и инвентаря.
  Флаг разблокировки двери сохраняется, поэтому проход в лес продолжает работать.
- На красной двери есть объёмные цепи и замок. Ключ снимает замок, цепи расходятся,
  затем открывается створка. Декоративные цепи не блокируют игрока коллайдерами.
- Отдельный автомобильный ключ появляется в случайном тайнике дома, отличном от
  четырёх выбранных тайников золотых фрагментов. Он не влияет на счётчик фрагментов.
- На экране отдельно показаны число фрагментов из шести и наличие автомобильного ключа.
- Автомобильный ключ подбирается обычным взаимодействием и сразу попадает в карман.

## Лес и выбор

Лес и дождь создаются в начале игры за настоящим выходом, после построения NavMesh дома.
Глухой тамбур заменён проходом к двери на внешнем краю дома: после открытия видна улица.
Сохранены мокрая земля, сосны, туман, крики у красной двери и короткая сцена побега.
На тропе появилась поперечная асфальтовая дорога со старым седаном.

- Пешком: пересечь дорогу и продолжить по тропе — затемнение и `YOU WIN`.
- Машина: с автомобильным ключом подойти к водительской двери и нажать E.
  Дверь открывается, герой садится, дверь закрывается, начинается короткая поездка.
  Мышь позволяет оглядываться. На заднем сиденье появляется Slendrina.
  При взгляде на её лицо она прыгает к игроку с криком, затем чёрный экран и красная надпись `The END` с анимированной кровью.
- Даже с ключом игрок может выбрать пеший выход.
- Без ключа автомобиль закрыт; пеший финал остаётся доступным.
- Меню перезапуска и выхода пока нет.

## Проверка в Unity

1. Пройти основной квест, открыть дверь и убедиться, что золотого ключа нет в руке.
2. Без автомобильного ключа проверить закрытую машину и пройти дальше до YOU WIN.
3. В новом запуске найти автомобильный ключ, проверить, что счётчик фрагментов не изменился.
4. Открыть красную дверь, дойти до машины, войти со стороны водительской двери.
5. Во время поездки оглянуться назад: проверить видимость Slendrina, прыжок, крик и The END.
6. Проверить дождь, отсутствие деревьев на дороге и свободный пеший проход.

Unity Editor в рабочем окружении недоступен. Статические проверки не заменяют Play Mode.
Настройки автономного VR и инструкция по сборке: `VR_DEMO.md`.
Посадку в автомобиль, масштаб салона и плавность ещё нужно проверить на Meta Quest.

## Capture and boiler update

The desktop capture sequence now stages Slendrina in front of the victim, reaches for
both sides of the head, turns the view 180 degrees, drops it toward the floor and
closes black eyelids. Only then does the existing YOU'RE DEAD/blood screen appear.
XR keeps ownership of tracked head rotation; it uses the grab and eyelids, relocating
the XR origin to floor level only after blackout. No forced neck rotation in XR.

The boiler has a grated fire opening, glowing coals, flickering light and quiet crackle.
A one-shot hallucination is armed only in runs where an actual golden fragment spawns
on that boiler cache. It appears before pickup distance, uses a fullscreen image on
PC or six surrounding image panels on Quest, and does not change health/inventory.
Capture is suppressed during its 1.55-second grace window. The car key cannot arm it.

All 13 rooms receive high shelves, books/bottles, wall clocks/mirrors, corner props and
ceiling cobwebs. These meshes have no colliders; the baked navigation stays unchanged.
The body aligns its anatomical facing from shoulder bones and the face material,
then applies width/depth proportions in gameplay axes, fixing the rotated FBX axes.
Head, wrists and reaching arms have stronger movement. These changes need Play Mode
and Quest validation; no Unity Editor is installed in the execution environment.
