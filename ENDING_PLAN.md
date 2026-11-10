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
foot exit at z=360 m. The forest has 960 irregular, textured pines; rain uses tapered
transparent streaks with an Android particle budget. Both original endings remain.

Slendrina summons a four-limbed crawling child, based on the supplied references.
It has an original sculpted head, sockets, mouth cavity, teeth and an animated jaw.
The player gets a focused-play countdown from 03:00 and English escape instructions.
The child starts about 0.70 m high. At 60 seconds it writhes/roars and grows to about
8.96 m over six seconds; the hero speaks an English reaction with matching subtitles.
At 180 seconds the foot exit unlocks. A player carrying the separate car key can
board the car and escape immediately, including before the countdown reaches zero. Reaching a locked car without its separate house key still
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
light/ambient level briefly and plays delayed rolling thunder. The car plays a licensed recording of a real car alarm and flashes both its front
and rear lenses/lights to help navigation.

Unity Play Mode, Quest rendering/performance and final audio/headphone balance are
not tested in this workspace: no Unity Editor is installed. See VR_DEMO.md for checks.

## Crawler, early car escape and exterior update

- The face-card construction was removed. Models/SlendrinaChild/SlendrinaChild.fbx contains the
  original organic torso/head, four articulated limbs, clawed hands and jaw. The
  authoring script lives in Tools/Art; users need only the committed FBX, not Blender.
  Runtime links use a known Y axis so FBX coordinate conventions cannot rotate them.
- The child is dog-sized for the first minute, then grows with writhing limbs, head
  motion and a cry. The generated hero line says: "What the hell is that? I need to
  get out of here!" The original escape score ducks beneath this line.
- Early car boarding requires only the car key and the driver's door. The pursuit
  stops, but rain and thunder continue. A planar driver's-side mirror reflects the
  actual creature looking at the sky and roaring; an additional lightning strike
  accompanies it. Desktop view initially faces the mirror; XR keeps tracked rotation.
- The mirror renders separate reflected eye views in XR (256 px, throttled to 10 Hz),
  or one desktop view (512 px, 15 Hz), only while visible during the car sequence.
  It is not an overlay image. The existing back-seat Slendrina reveal follows at
  eight seconds and still ends in The END with the original bloody artwork.
- The exterior now has a decayed facade, black boarded windows, broken roof boards,
  exposed rafters, an old chimney, ivy and rubble. Physical walls leave a 2.6 m
  central doorway, wider than the existing red-door frame.
- Forest density increased to 960 pines. Fallen logs stay off the central trail;
  small ground branches and leaf litter are decorative. Wind-blown leaves use a
  low particle budget and a serrated leaf shader. Their meshes are batched.
- Third-party audio credits are included in StreamingAssets for exported builds.

Checks performed: C# syntax/local scopes; FBX re-import/hierarchy/UVs/head volume;
960-tree path/clearance with both fallen logs; resource GUIDs, mirrored camera math,
scene synchronization and non-clipping audio. Unity Play Mode and actual Quest
performance/reflection rendering still require a run in the editor/on the headset.

## Native metre geometry fix

Runtime FBX loading, bounds-based model sizing, reparenting imported head/hand
transforms and joint rescaling were removed. The Blender exporter now bakes each
part into a declared metre coordinate system, preserving UVs and normals in a small
versioned .bytes resource. All rig group scales are identity; only the common model
normalization and growth scale are applied. This avoids the oversized rounded
parts caused by mixing FBX local mesh bounds and imported hierarchy scales.

The editor's Validate child proportions checks the actual reconstructed vertices,
four knee-joint sizes and head depth before Android builds. The source FBX remains
under Models, outside Resources. Front side glass is lowered 0.33 m for a clear
line of sight toward the driver's mirror. Unity Play Mode still needs verification.
