# Playtest checklist

Run before a release build. Start each pass from a **new slot** (title → empty slot) unless noted.

## Setup
- [ ] Emberway → Setup → Phase 7 Bosses & Biomes, Phase 8 Presentation; World → Rebuild Rooms (no errors in the Console)
- [ ] EditMode tests green (`WorldTests.AllRooms_AreValidAndLinked`, `DialogueTests`, `NewGamePlusTests`, …)

## First hour (Forest)
- [ ] Title: new game, continue, delete a slot; settings change volume and persist after restart
- [ ] Hut tutorial notices, rest at the hearth (heals, saves)
- [ ] Clearing: hunters talk once; the net stays locked until both hunters fall; strike the net, dragon joins
- [ ] Parry: perfect parry reflects a gunner shot; imperfect parry leaves recoverable damage
- [ ] Hunters' camp: intro dialogue, boss bar, seals; victory dialogue, sparks, `evolve2` cutscene, Fireball granted
- [ ] Bramble burns with Fireball; heart shards, spark jars stay collected after a reload

## Gloom & Cinder
- [ ] Dark rooms are nearly black until Candle Light (Gloom_03 shrine)
- [ ] Gloomwing: arena seals, flies; victory → `evolve3`, double jump works
- [ ] Cinder: spitters, lava/thorns return Mira to safe ground; Ashen Warden dialogue → fight → `peak` cutscene
- [ ] Fast travel between two lit hearths; map shows visited rooms, hearths, bosses

## The ending
- [ ] Gateway_01 arrival dialogue; walking into the gate in Gateway_02 locks controls, gate flares
- [ ] `finale_gate` dialogue → `finale` cutscene → credits (hold Confirm to speed up) → title
- [ ] Continue the slot: Mira wakes in the Hut, the dragon is gone, the scale glows on its stand
- [ ] Quitting during the credits still keeps the ending (continue → Hut, memento)

## New Game+
- [ ] Interact with the memento: confirmation notice; second press breaks it and reloads the slot
- [ ] Slot shows `NG+`; skills, sparks, heart count kept; abilities, dragon stage and map reset
- [ ] Remix enemies appear (e.g. Forest_01); enemies hit harder (1, 2, 1, 2 hearts) and take more hits to stagger
- [ ] Ending plays `finale_ng`

## Feel and robustness
- [ ] Pause during dialogue is blocked; pause during a fight works; quit to title from pause saves
- [ ] Rebind Jump, use it, reset to defaults
- [ ] Death in a boss fight: room reloads, seals open, the intro dialogue doesn't replay
- [ ] Release build: launches fullscreen, 60 fps steady in the busiest room (Cinder_Boss), no errors in `Player.log`
