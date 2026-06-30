# BurgerSim Project Plan (Unity)

## Vision
Build a restaurant workflow game where players assemble burgers in a realistic fast-food pipeline.

Core loop:
1. Receive order
2. Prepare bun + package (Starter / Indito)
3. Add sauces and toppings (Dresser / Topping)
4. Add meat, close package, finish order (Ending / Befejezo)
5. Score accuracy + speed, then continue

## Language Strategy
- Internal project language: English (code, script names, data keys).
- Player-facing language (for now): Hungarian only.
- Every UI text must come from localization keys so English can be enabled later without refactor.

Example:
- key: role.starter -> HU: Indito
- key: role.dresser -> HU: Topping
- key: role.ending -> HU: Befejezo
- key: menu.start -> HU: Jatek inditasa
- key: menu.settings -> HU: Beallitasok
- key: helper.book -> HU: Segito konyv

## Game Structure (Scenes)
1. Boot scene
- Minimal scene for startup services.
- Loads localization, config, save profile.
- Routes to Main Menu.

2. Main Menu scene
- Start Game button.
- Settings button (basic now, expandable later).
- Optional profile/stats placeholder.

3. Kitchen Gameplay scene
- Three station zones visible: Starter, Dresser, Ending.
- Incoming orders panel.
- Helper book button (always available).
- Timer, score, combo, mistake log.

4. Results scene
- Shift summary: score, completed orders, mistakes, best streak.
- Retry / back to menu.

## Core Gameplay Roles
### Starter (Indito)
Responsibilities:
- Read incoming orders from order screen.
- Choose bun type and put bun to toaster/grill.
- Choose package type (paper or box).
- Place bun base in selected package.

Implementation notes:
- Station UI: order queue + bun controls + package controls.
- Actions are drag-and-drop plus station interaction buttons.
- Bun state machine: raw -> toasted/grilled -> ready.

### Dresser (Topping)
Responsibilities:
- Add sauces and cold ingredients in recipe order.
- Drag ingredients onto bun.

Implementation notes:
- Ingredient tray with draggable items.
- Validation by recipe step index.
- Wrong-order actions can be penalized or allowed with score penalty.

### Ending (Befejezo)
Responsibilities:
- Add required cooked meat(s).
- Close burger and finalize packaging.
- Confirm order completion.

Implementation notes:
- Final assembly check before submit.
- Packaging animation + order handoff event.

## Recipes and Orders
Data-first approach with ScriptableObjects or JSON (recommended: ScriptableObjects first).

Data model:
- IngredientDefinition
- BunDefinition
- PackageDefinition
- RecipeStep
- RecipeDefinition
- OrderDefinition (recipe + modifiers + priority)

Order flow:
1. Generate order from weighted recipe pool.
2. Show order card in queue.
3. Track progress by station.
4. Validate completion and score.

## Helper Book (Always Accessible)
Requirements:
- Openable anytime in gameplay.
- Shows all unlocked recipes.
- Shows exact step order and ingredient icons.
- Supports pause or non-pause mode (configurable).

Implementation plan:
- UI panel overlay with tabs (Burgers, Ingredients, Controls).
- Search/filter later milestone.

## Input and Interaction Model
- Mouse-first for PC prototype.
- Touch-ready architecture for later mobile support.
- Use drag/drop interfaces plus raycast station targets.

Key systems:
- DraggableItem
- DropZoneValidator
- StationInteractor
- ActionFeedback (success/error visuals + sound)

## UI and UX Plan
HUD components:
- Order queue panel
- Active station panel
- Timer and score
- Helper book button (persistent)
- Pause/settings access

Feedback:
- Green confirm for correct step.
- Red warning for wrong step.
- Short textual hint in Hungarian.

Accessibility baseline:
- Large readable UI text.
- Color + icon feedback (not color-only).

## Technical Architecture (Unity)
Folder proposal:
- Assets/Scripts/Core (already integrated)
- Assets/Scripts/Game
- Assets/Scripts/Game/Orders
- Assets/Scripts/Game/Stations
- Assets/Scripts/Game/Recipes
- Assets/Scripts/Game/UI
- Assets/Scripts/Game/Localization
- Assets/Data/Recipes
- Assets/Data/Ingredients
- Assets/Prefabs/UI
- Assets/Prefabs/Stations

Recommended assembly split (later):
- BurgerSim.Core
- BurgerSim.Game
- BurgerSim.UI

Use the existing Core bootstrap for:
- config service
- input handling
- service registry
- app events

## Milestone Plan (Step-by-Step)
### Step 1: Foundation Setup
- Create scenes: Boot, MainMenu, Kitchen, Results.
- Add SceneLoader service.
- Add basic save/config profile.
Done criteria:
- Game can navigate menu -> gameplay -> results -> menu.

### Step 2: Localization Base (Hungarian-Only Output)
- Build localization table and LocalizedText component.
- Replace all UI literals with localization keys.
Done criteria:
- Main Menu and HUD are fully Hungarian from keys.

### Step 3: Recipe and Ingredient Data
- Implement ScriptableObject data for ingredients, buns, packages, recipes.
- Create 5-8 starter recipes.
Done criteria:
- Recipes load and can be rendered in UI.

### Step 4: Order Queue System
- Implement order generation, queue UI cards, timers.
- Emit events on order spawn/fail/complete.
Done criteria:
- Orders spawn continuously with visible queue updates.

### Step 5: Starter Station
- Implement bun selection, toaster/grill process, package selection, bun placement.
Done criteria:
- Starter can prepare valid package base for the next station.

### Step 6: Dresser Station
- Implement topping drag/drop and recipe-step validation.
Done criteria:
- Dresser can complete all non-meat recipe steps with feedback.

### Step 7: Ending Station
- Implement meat add, final close, submit action.
Done criteria:
- Completed burger can be validated and delivered.

### Step 8: Helper Book
- Implement always-available recipe book overlay.
Done criteria:
- Player can open recipes during active gameplay any time.

### Step 9: Scoring and Difficulty
- Add score model: accuracy, speed, streak, penalties.
- Add progression: faster orders, complex recipes, multitask pressure.
Done criteria:
- Gameplay challenge scales over time.

### Step 10: Settings and Polish
- Add settings menu (audio, sensitivity, helper behavior, language future-ready).
- Add audio cues, basic animation, particle/UI polish.
Done criteria:
- Playable vertical slice with clean UX loop.

### Step 11: QA and Balancing
- Test recipe correctness paths.
- Tune timers and penalties.
- Fix edge cases for drag/drop and order state sync.
Done criteria:
- Stable 10-15 minute session without blocking bugs.

### Step 12: Build and Release Prep
- Create PC build profile.
- Add basic analytics hooks (optional).
- Prepare content expansion pipeline.
Done criteria:
- Repeatable build process and playable demo package.

## Minimum Viable Product (MVP) Scope
Include:
- Main menu (Start + basic Settings)
- 3 roles workflow in one Kitchen scene
- 8 recipes
- Helper book available anytime
- Hungarian UI text
- Score + end-of-shift results

Exclude initially:
- Multiplayer
- Complex character movement
- Full tutorial voice-over
- Cloud save

## Suggested Next Immediate Tasks
1. Create the four scenes and wire scene transitions.
2. Implement localization key system and Hungarian table.
3. Create first 8 recipe ScriptableObjects.
4. Build Starter station interaction prototype.

---
This README is a production-oriented implementation plan. Build in the listed order to minimize rework and keep systems testable.
