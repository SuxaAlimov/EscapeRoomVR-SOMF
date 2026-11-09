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
A one-shot hallucination is armed every run, independently of fragment locations.
It appears on approaching the boiler, uses a fullscreen image on
PC or six surrounding image panels on Quest, and does not change health/inventory.
Capture is suppressed during its 1.55-second grace window. No key or inventory state is needed to trigger it.

All 13 rooms receive high shelves, books/bottles, wall clocks/mirrors, corner props and
ceiling cobwebs. These meshes have no colliders; the baked navigation stays unchanged.
The body aligns its anatomical facing from shoulder bones and the face material,
then applies width/depth proportions in gameplay axes, fixing the rotated FBX axes.
Head, wrists and reaching arms have stronger movement. These changes need Play Mode
and Quest validation; no Unity Editor is installed in the execution environment.

## Extended forest pursuit

The outdoor terrain now extends 432 m, with the road/car at local z=320 m and the
foot exit at z=360 m. The forest has 520 irregular, textured pines; rain uses tapered
transparent streaks with an Android particle budget. Both original endings remain.

Slendrina raises/sweeps her arms to summon a six-metre spider-bodied child with an
upside-down human face. Eight jointed legs animate from actual travel distance.
The player gets a focused-play countdown from 03:00 and English escape instructions.
At 60 seconds the creature grows smoothly from about 3x to 5x player height, roaring.
At 180 seconds both exits unlock; the hunter continues until the player actually
escapes or boards the car. Reaching a locked car without its separate house key still
requires escape on foot. Car boarding retains the existing rear-seat Slendrina ending.

The hunter uses a physical character controller and an outdoor A* grid with diagonal
corner checks. Trees/logs block its routes; catching also requires an unobstructed
sightline. It is slightly slower than the player's current platform movement speed,
so constant running and choosing a clear route can keep it behind. Turning, waiting
and the fallen logs create the risk of capture. This balance needs real playtesting.
A forest capture fades to the existing bloody YOU'RE DEAD artwork.

Two nearby trees are warned, struck and toppled at 35 and 105 seconds. Their trunks
become solid only after landing, and the hunter recalculates its map. Each log crosses
one side of the trail, leaving the other side open. Lightning brightens the outdoor
light/ambient level briefly and plays delayed rolling thunder. The car emits a modest
repeating two-tone alarm and blinks its headlights to help navigation.

Unity Play Mode, Quest rendering/performance and final audio/headphone balance are
not tested in this workspace: no Unity Editor is installed. See VR_DEMO.md for checks.
