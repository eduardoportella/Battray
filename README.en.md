<img src="docs/img/logo.png" width="96" alt="Battray icon">

# Battray

[Português](README.md) · **English**

Battray fork targeting the **Redragon M917-PRO** mouse and **Redragon K707-RGB-PRO** keyboard, showing their charge in the Windows system tray without the vendor app. An initial K707 hardware read returned 83%; mouse support remains experimental.

![Tray icons in each state](docs/img/tray-icons.png)

Each device has its own icon, and the color shows the level:

| Color | Meaning |
|---|---|
| White | above 50% |
| Yellow | 21 to 50% |
| Red | 20% or less |
| Green | charging |
| Gray | no reading |

The app's interface is in Brazilian Portuguese.

## Usage

- **Hover over an icon:** shows the percentage, the status and the color legend.
- **Left-click:** reads the battery right away. Otherwise it reads every 2 minutes.
- **Right-click:** opens a menu with the time of the last reading, *Atualizar agora* (refresh now), *Iniciar com o Windows* (start with Windows) and *Sair* (exit).

There is also a terminal version, which reads once and exits:

```
> Battray-cli.exe
M917 Pro: 89% (descarregando)
K707 Pro: 88% (descarregando)
```

## Supported devices

| Device | Connection | USB (VID:PID) |
|---|---|---|
| Redragon K707-RGB-PRO | 2.4 GHz dongle | `3554:FA09` |
| Redragon M917-PRO (receiver identified during testing) | 2.4 GHz dongle | `25A7:FA7C` |
| Redragon M917-PRO (IDs reported for M917 GB Pro) | 2.4 GHz dongle | `3554:F5D5` |
| Redragon M917-PRO (IDs reported for M917 GB Pro) | USB cable | `3554:F55E` |

Bluetooth and direct USB cable polling for the keyboard are not supported. These IDs can be shared with other models, so this fork targets a setup using only the two peripherals listed. The original providers remain in the source tree.

## Diagnostics

Close the vendor applications and any running instance of Battray. With the devices awake and the dongles connected, run:

```powershell
dotnet run --project Battray.Cli -- --list-hid
$env:BATTRAY_DEBUG = '1'
dotnet run --project Battray.Cli
Remove-Item Env:BATTRAY_DEBUG
```

Compare the reported battery levels with the vendor app.

## Build

You need 64-bit Windows and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/eduardoportella/Battray.git
cd Battray
dotnet publish Battray.Tray -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
dotnet publish Battray.Cli -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
```

Use the executables in the `dist` folder. To run on another PC, install the .NET 8 Desktop Runtime there, or build with `--self-contained true` for a larger file with no dependencies.

## Windows warning on first run

The first time you open the executables from the Releases page, Windows may show the message **"Windows protected your PC"**. It appears because the files are not digitally signed.

Battray is a small project made for personal use, and the cost of a signing certificate would not make sense for it.

To open it anyway, click **More info** and then **Run anyway**. If you would rather not trust a prebuilt executable, all the code is here and you can build your own, as explained above.

## Common questions

**An icon stays gray right after login.** The device is probably asleep, or the dongle has not answered yet. Battray tries again every 5 seconds, up to 12 times, and then every 2 minutes.

**I can't see the icons.** Windows 11 hides new icons behind the `^` arrow. Drag them to the taskbar to keep them visible.

## Documentation

- [Redragon adaptation and validation](docs/redragon.md) (Portuguese).
- [AULA F75 battery protocol](docs/aula-f75-protocol.md): how the reading was found, and the message format.
- [Development guide](docs/development.md): code layout and how to add a device.

## License

[MIT](LICENSE). USB access uses the [HidSharp](https://www.nuget.org/packages/HidSharp) library, licensed under Apache 2.0.

Fork of [dellabeneta/Battray](https://github.com/dellabeneta/Battray); independent project not affiliated with Redragon. Trademarks belong to their owners.
