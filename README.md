# Soulslike — Phase 0 (graybox combat)

Unity **6.3 LTS (6000.3.25f1)** + **URP 17.3.0**. Created from the empty template, then configured by
`Souls/1. Setup Project`, so re-running the menus is safe.

## What is here

```
Assets/_Project/
  Runtime/
    Core/        layers, combat enums, DamageInfo, IInteractable, SoulsBootstrap (pins 120 Hz logic)
    Data/        AttackDef + HitWindow + HitboxVolume  (ScriptableObject, all timing is data)
    Combat/      HealthComponent (+poise, block, parry), StaminaComponent, CombatCharacter,
                 HitboxSweeper, Hurtbox, HitRegistration, CombatStateMachine, states
    Player/      InputProvider, PlayerCombat, LockOnController, SoulsCameraController
    AI/          DummyEnemyController (runs the same states and data as the player)
    Progression/ Bonfire, WorldStateManager, SaveSystem, PlayerDeathFlow
    Debug/       DebugCombatHud (OnGUI telemetry)
  Editor/        ProjectBootstrapper, GrayboxSceneBuilder, SerializedField
  Tests/         EditMode (timing rules) + PlayMode (hit detection)
  Data/          generated AttackDef + material assets
  Scenes/        Graybox.unity
```

## Open it

1. Unity Hub → Add → pick `C:\Users\arsen\qoder\soulslike` (it is already pinned to 6000.3.25f1).
   **Do not open it with 6.6** — that rewrites the project forward and there is no downgrade path.
2. Open `Assets/_Project/Scenes/Graybox.unity`, press Play.
3. Menus: `Souls/1. Setup Project`, `Souls/2. Build Graybox Scene`, `Souls/3. Setup + Graybox`.
   Regenerating the scene never overwrites `Data/Attacks/*.asset`, so tuning survives.

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD | left stick |
| Look | mouse, arrows | right stick |
| Run | Left Shift | left stick press |
| Attack (combo) | LMB / J | RT |
| Heavy | RMB / K | B |
| Roll | Space | A |
| Guard / Parry | E / L | LT / LB |
| Lock-on | Tab | right stick press |
| Interact, rest | F, R | X, Start |
| Reset dummy | F9 | — |

## Verified by automation

`Unity -runTests` on this commit: **8 EditMode + 6 PlayMode, all passing**.

The PlayMode set is the important one — it proves the claims the combat feel rests on:

- `FullSwing_LandsExactlyOnce` — 40 samples across a swing register one hit, not 40.
- `TargetBetweenTwoSamples_IsStillHit` — both endpoint poses miss; only the sweep connects. A per-frame
  overlap test would tunnel through the target here.
- `OutsideTheWindow_NothingIsLive`, `InvulnerableTarget_TakesNoDamage`, `TurnedAwayTarget_IsABackstab`,
  `SecondSwing_CanHitTheSameTargetAgain`.

Re-run:
```
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -nographics \
  -projectPath "C:/Users/arsen/qoder/soulslike" -runTests -testPlatform playmode \
  -testResults "C:/Users/arsen/qoder/soulslike/Logs/results-play.xml"
```

## Project settings that matter

- Fixed timestep **120 Hz** (`TimeManager.asset`) and `SoulsBootstrap` re-pins it at runtime — hit windows
  are sampled on the fixed step, so the logic rate is part of the feel.
- Layers: 6 Player, 7 Enemy, 8 Hurtbox, 9 Hitbox, 10 Ground, 11 Interactable, 12 CameraBlock, 13 Projectile.
- Tags: Player, Enemy, Bonfire, Loot, Npc.
- Active input handling = **Both**; `InputProvider` prefers the new Input System and falls back to legacy.
- Render pipeline assigned in both Graphics and Quality settings (URP asset + Universal renderer).

## Deliberate Phase 0 limits

- No `.inputactions` asset yet: bindings are polled in code. Move them into an asset when a rebinding UI exists.
- No Animator Controller: attacks are timer-driven (`AttackDef.totalDurationSeconds`). `AttackState` already
  prefers a real animation state when `animatorStateName` matches one, so rigging animations changes nothing else.
- No root motion: `CombatCharacter.ApplyRootMotion` is the hook, unconnected on purpose until clips exist.
- Parry staggers the attacker and cancels its live hitbox; the riposte animation is Phase 1.
- Save writes position/checkpoint/essence only; inventory and bloodstains come with the item system.

## Next (Phase 1)

Real rig + animation set → Animator Controller with Avatar Mask → root motion → one boss with telegraphs →
WorldStateManager content (locked doors, unique kills) → UI with uGUI → NavMesh AI.
