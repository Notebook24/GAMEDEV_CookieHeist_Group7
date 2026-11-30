# Gen Alpha Simulator

*A first-person adversarial UI survival game built in Unity (3D).*

## Group Members

**Group 7**

| Name | Role |
|------|------|
| Joramm Dela Torre | Mini Games, README Content |
| Alain Zuriel Marcos | GitHub Repository Creation, Mini Games, Technical Presentation |
| Nykko Vanguardia | Player Controller, Survival Mechanics, Mini Games, Level Engineering  |
| VL "Kei" Saguin | Core State & Architecture, SFX |

## Description

Roam around your apartment with a tablet in hand, juggling rapid-fire digital distractions while keeping watch for Mom. Because Gen Alpha attention spans drop fast, you have to keep playing mini-games and doomscrolling to stave off boredom while checking your surroundings, and putting the screen away before she catches you.

## Controls

| Input | Action |
| :--- | :--- |
| **W / A / S / D** | Move forward / left / backward / right |
| **Mouse** | Look around (vertical camera tilt clamped to `-90°` / `90°`) |
| **Spacebar** | Open / close Tablet (iPad) |
| **Left Mouse Button** | Interact with tablet apps and mini-games |
| **Left Shift** *(Hold)* | Sprint (increases speed by 1.8x) |
| **Left Control** *(Press)* | Crouch (Press again to uncrouch) |

## Core Mechanics

- **Tablet (iPad):** Your main source of entertainment. Open it to play mini-games and doomscroll to keep your stimulation from dropping.
- **Stimulation:** Your boredom meter. Using your tablet replenishes stimulation, while staying off-screen causes it to drain. If it reaches `0`, it's Game Over.

## Objective

- **Win:** Complete **10 apps / mini-games** on your tablet.
- **Lose:** Get caught by **Mom** or let your **Stimulation** meter hit zero.

## Built With

- **Engine:** Unity 6 (`6000.6`)
- **Language:** C#
