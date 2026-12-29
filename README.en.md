<p align="center">
  <img src="docs/vkb-master-77e30b682bff42d88dbbedc9ae26d52b-5798ADD26C82.svg" width="72" height="72" alt="VKB Master">
</p>

<h1 align="center">VKB Master</h1>

<p align="center">
  Tune VKB pedals, joysticks and throttles on Windows.<br>
  Move a control to find its axis, calibrate the travel and shape the response for each game.
</p>

<p align="center">
  <a href="README.md">Русский</a>　·　<strong>English</strong>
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

https://github.com/user-attachments/assets/2ec7a4bd-e7d8-4d5a-947f-faa73eb0d1cd

<p align="center"><sub>VKB Master with simulated input. The app interface is in Russian.</sub></p>

## Highlights

- **Axis detection.** Press a pedal or move a lever to identify its axis.
- **Calibration.** Set the centre and both endpoints for pedals and sticks, or use just the two stops for a throttle.
- **Game profiles.** Adjust dead zones, curvature, smoothing and inversion. Compare the raw and processed signals on a live graph.
- **Diagnostics.** Check axis travel, button numbers, POV directions and the USB report rate.

## Devices

<p align="center">
  <img src="docs/vkb-hardware-2464530b8cc64a9cb61ecf8d209b3918-7D071B7DF60A.png" width="800" alt="T-Rudder Mk.IV, T-Rudder Mk.V, Gladiator NXT EVO, Gunfighter Mk.IV, STECS Standard Mk.II, GNX THQ, GNX SEM, GNX FSM-GA">
</p>

| Controller | Getting started |
| --- | --- |
| T-Rudder Mk.IV and Mk.V | Use automatic selection. If Windows omits the revision, choose it under “Модель педалей”. |
| Pedals and stick sharing one BlackBox | Select the controller, choose “Педали” and move the pedals to find the axis. |
| Gladiator, Gunfighter, STECS, GNX THQ | Select a device and axis. Use “Рычаг без центра” for throttle travel. |
| GNX SEM and FSM-GA | Open “Диагностика” and press each button in turn. |

USB input was tested on physical T-Rudder Mk.IV pedals. Mk.V and other devices were tested with simulated reports. Available axes and buttons depend on the controller configuration.

## In-game output

VKB Master uses the standard Windows HID driver and stores calibration locally. Games bound directly to a physical device receive the raw signal. To use the adjusted response, bind the virtual vJoy axis in your game or copy the curve manually using the exported CSV values.

vJoy carries one processed axis at a time. Bind other axes and buttons directly in the game.

<p align="center"><sub>An independent project. Controller firmware and onboard settings remain unchanged.</sub></p>
