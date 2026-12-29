<p align="center">
  <img src="docs/vkb-master-77e30b682bff42d88dbbedc9ae26d52b-5798ADD26C82.svg" width="72" height="72" alt="VKB Master">
</p>

<h1 align="center">VKB Master</h1>

<p align="center">
  Настройка педалей, джойстиков и РУД VKB для Windows.<br>
  Найдите ось по движению, откалибруйте её и настройте отклик под игру.
</p>

<p align="center">
  <strong>Русский</strong>　·　<a href="README.en.md">English</a>
</p>

<p align="center">
  <a href="https://github.com/Salvehn/vkb-master/releases/latest/download/VKB-Master-x64-setup.exe"><strong>Скачать для Windows</strong></a>
  ·
  <a href="https://github.com/Salvehn/vkb-master/releases/latest/download/VKB-Master-x64-portable.exe"><strong>Без установки</strong></a>
</p>

<p align="center">
  <img src="https://img.shields.io/github/v/release/Salvehn/vkb-master?display_name=tag&amp;sort=semver&amp;style=flat-square&amp;color=ff884e" alt="Версия">
  <img src="https://img.shields.io/github/actions/workflow/status/Salvehn/vkb-master/windows.yml?branch=main&amp;style=flat-square&amp;label=build" alt="Статус сборки">
  <img src="https://img.shields.io/badge/Windows-x64-0078d4?style=flat-square" alt="Windows x64">
</p>

https://github.com/user-attachments/assets/2ec7a4bd-e7d8-4d5a-947f-faa73eb0d1cd

<p align="center"><sub>Интерфейс VKB Master с тестовыми данными.</sub></p>

## Возможности

- **Поиск оси.** Нажмите на педаль или сдвиньте рычаг. Программа покажет, какая ось отреагировала.
- **Калибровка.** Для педалей и джойстика измерьте центр и крайние положения. Для тяги достаточно двух упоров.
- **Профили для игр.** Задайте мёртвые зоны, кривую, сглаживание и инверсию. Сравните исходный сигнал с результатом на графике.
- **Диагностика.** Проверьте ход осей, номера кнопок, направления переключателя обзора и частоту USB-отчётов.

## Устройства

<p align="center">
  <img src="docs/vkb-hardware-2464530b8cc64a9cb61ecf8d209b3918-7D071B7DF60A.png" width="800" alt="T-Rudder Mk.IV, T-Rudder Mk.V, Gladiator NXT EVO, Gunfighter Mk.IV, STECS Standard Mk.II, GNX THQ, GNX SEM, GNX FSM-GA">
</p>

| Контроллер | Как начать |
| --- | --- |
| T-Rudder Mk.IV и Mk.V | Оставьте автовыбор. Если ревизия не определилась, укажите её в поле «Модель педалей». |
| Педали и джойстик на одном BlackBox | Выберите общий контроллер, назначение «Педали» и найдите ось по движению. |
| Gladiator, Gunfighter, STECS, GNX THQ | Выберите устройство и нужную ось. Для тяги включите режим «Рычаг без центра». |
| GNX SEM и FSM-GA | Откройте «Диагностику» и нажимайте кнопки по очереди. |

На реальных T-Rudder Mk.IV проверено чтение сигнала по USB. Для Mk.V и других моделей использовались тестовые данные. Доступные оси и кнопки зависят от конфигурации контроллера.

## Вывод в игру

VKB Master работает со штатным драйвером Windows и хранит калибровку локально. При прямой привязке к устройству игра получает исходный сигнал. Чтобы применить профиль в игре, назначьте виртуальную ось vJoy или перенесите кривую вручную по точкам из CSV.

Через vJoy можно передавать одну обработанную ось за раз. Остальные оси и кнопки назначайте в игре напрямую.

<p align="center"><sub>Независимый проект. Прошивка и настройки в памяти контроллера остаются без изменений.</sub></p>
