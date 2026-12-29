<p align="center">
  <strong>English</strong>　·　<a href="README.ru.md">Русский</a>
</p>

<p align="center">
  <img src="docs/vkb-master-77e30b682bff42d88dbbedc9ae26d52b-5798ADD26C82.svg" width="72" height="72" alt="VKB Master">
</p>

<h1 align="center">VKB Master</h1>

<p align="center">
  Set up VKB pedals, joysticks and throttles on Windows.<br>
  Move a control to find its axis, calibrate its range and tune the response for each game.
</p>

<p align="center">
  <a href="https://github.com/Salvehn/vkb-master/releases/latest/download/VKB-Master-x64-setup.exe"><strong>Download for Windows</strong></a>
  ·
  <a href="https://github.com/Salvehn/vkb-master/releases/latest/download/VKB-Master-x64-portable.exe"><strong>Portable</strong></a>
</p>

<p align="center">
  <img src="https://img.shields.io/github/v/release/Salvehn/vkb-master?display_name=tag&amp;sort=semver&amp;style=flat-square&amp;color=ff884e" alt="Latest release">
  <img src="https://img.shields.io/github/actions/workflow/status/Salvehn/vkb-master/windows.yml?branch=main&amp;style=flat-square&amp;label=build" alt="Build status">
  <img src="https://img.shields.io/badge/Windows-x64-0078d4?style=flat-square" alt="Windows x64">
</p>

https://github.com/user-attachments/assets/ca1f2819-8775-4914-8a51-abef28b6ec1c

<p align="center"><sub>VKB Master with simulated controller input.</sub></p>

## Features

- **Axis detection.** Press a pedal or move a lever to identify its axis.
- **Calibration.** Set the center and both endpoints for pedals and joysticks. For a throttle, measure just the two stops.
- **Game profiles.** Adjust dead zones, response curves, smoothing and inversion. Compare input and output on a live graph.
- **Diagnostics.** Check axis travel, button numbers, POV hat directions and the USB report rate.
- **Language.** By default, VKB Master uses Russian if your Windows display language is Russian and English otherwise. Click the globe in the title bar to switch instantly. The app remembers your choice.

## Devices

<p align="center">
  <img src="docs/vkb-hardware-2464530b8cc64a9cb61ecf8d209b3918-7D071B7DF60A.png" width="800" alt="T-Rudder Mk.IV, T-Rudder Mk.V, Gladiator NXT EVO, Gunfighter Mk.IV, STECS Standard Mk.II, GNX THQ, GNX SEM, GNX FSM-GA">
</p>

| Controller | Getting started |
| --- | --- |
| T-Rudder Mk.IV or Mk.V | Leave **Auto · Standalone VKB pedals** selected. If the picture shows the wrong revision, set **Pedal model** in **Devices**. |
| Pedals and joystick on one BlackBox | Select the shared controller, set **Device type** to **Pedals** and choose **Detect by motion**. Move only the pedals. |
| Gladiator, Gunfighter, STECS or GNX THQ | Choose a device and an input axis. For a throttle, select **Uncentered lever** in **Calibration**. |
| GNX SEM or FSM-GA | Open **Diagnostics** and press each button in turn. |

USB input was tested on physical T-Rudder Mk.IV pedals. Tests for the Mk.V and other devices used simulated USB reports. Available axes and buttons depend on the controller configuration.

## Game output

VKB Master uses the standard Windows HID driver and stores calibration on your PC. If your game reads the physical VKB controller directly, it receives the raw signal.

To send the adjusted signal to your game, open **Game output**, install vJoy if needed, choose an output axis and click **Enable output**. Bind that virtual axis in the game and keep VKB Master running. vJoy carries one processed axis at a time. Bind other axes and buttons directly to the controller.

If you prefer to set up the curve in the game, choose **Save curve as CSV** and enter the exported points in the game’s curve editor.

<p align="center"><sub>VKB Master is an independent project. Controller firmware and onboard settings remain unchanged.</sub></p>
