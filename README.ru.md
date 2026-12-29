<p align="center">
  <a href="README.md">English</a>　·　<strong>Русский</strong>
</p>

<p align="center">
  <img src="docs/vkb-master-77e30b682bff42d88dbbedc9ae26d52b-5798ADD26C82.svg" width="72" height="72" alt="VKB Master">
</p>

<h1 align="center">VKB Master</h1>

<p align="center">
  Настройка педалей, джойстиков и РУД VKB для Windows.<br>
  Найдите ось по движению, откалибруйте её и настройте отклик под игру.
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

https://github.com/user-attachments/assets/3597a3f5-dc08-47c2-b529-337dfff7f365

<p align="center"><sub>Интерфейс VKB Master с тестовыми данными.</sub></p>

## Возможности

- **Поиск оси.** Нажмите на педаль или сдвиньте рычаг. Программа покажет, какая ось отреагировала.
- **Калибровка.** Для педалей и джойстика измерьте центр и крайние положения. Для тяги достаточно двух упоров.
- **Профили для игр.** Задайте мёртвые зоны, кривую, сглаживание и инверсию. Сравните вход и выход на графике в реальном времени.
- **Диагностика.** Проверьте ход осей, номера кнопок, направления переключателя обзора (POV) и частоту отчётов USB.
- **Язык.** По умолчанию VKB Master выбирает русский язык, если он задан для интерфейса Windows, и английский во всех остальных случаях. Нажмите на глобус в заголовке окна, чтобы сменить язык. Выбор применяется сразу и сохраняется.

## Устройства

<p align="center">
  <img src="docs/vkb-hardware-2464530b8cc64a9cb61ecf8d209b3918-7D071B7DF60A.png" width="800" alt="T-Rudder Mk.IV, T-Rudder Mk.V, Gladiator NXT EVO, Gunfighter Mk.IV, STECS Standard Mk.II, GNX THQ, GNX SEM, GNX FSM-GA">
</p>

| Контроллер | Как начать |
| --- | --- |
| T-Rudder Mk.IV и Mk.V | Оставьте **Автовыбор · Отдельные педали VKB**. Если на экране другая ревизия, откройте **Устройства** и укажите **Модель педалей**. |
| Педали и джойстик на одном BlackBox | Выберите общий контроллер, назначение **Педали** и пункт **Найти по движению**. Двигайте только педали. |
| Gladiator, Gunfighter, STECS, GNX THQ | Выберите устройство и входную ось. Для тяги на вкладке **Калибровка** включите режим **Рычаг без центра**. |
| GNX SEM и FSM-GA | Откройте **Диагностику** и нажимайте кнопки по очереди. |

На физических педалях T-Rudder Mk.IV проверено чтение сигнала по USB. Для Mk.V и других моделей использовались тестовые отчёты USB. Доступные оси и кнопки зависят от конфигурации контроллера.

## Вывод в игру

VKB Master работает со штатным драйвером HID от Windows и хранит калибровку на компьютере. Если игра читает физический контроллер VKB напрямую, она получает исходный сигнал.

Чтобы передать в игру обработанный сигнал, откройте **Вывод в игру**. Установите vJoy, если его ещё нет, выберите выходную ось и нажмите **Включить вывод**. Назначьте эту виртуальную ось в игре и оставьте VKB Master запущенным. Через vJoy можно передавать одну обработанную ось за раз. Остальные оси и кнопки назначайте напрямую на контроллер VKB.

Если удобнее настроить кривую в самой игре, нажмите **Сохранить кривую в CSV** и перенесите точки из файла в редактор кривых игры.

<p align="center"><sub>VKB Master — независимый проект. Прошивка и настройки в памяти контроллера остаются без изменений.</sub></p>
