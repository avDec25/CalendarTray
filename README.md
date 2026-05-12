# CalendarTray

CalendarTray is a native Windows calendar utility that lives in the taskbar notification area and shows a compact calendar flyout on hover or click.

The first version intentionally renders calendar information only. It does not include MSN, news, weather, ads, or web content.

## Features

- Taskbar notification-area icon showing today's date.
- Hover preview with a short delay.
- Left-click to open the calendar.
- Right-click menu with open and quit actions.
- Month grid with current-day highlight.
- Previous, next, and today controls.
- Calendar-only local rendering.

## Requirements

- Windows 10/11.
- .NET 8 SDK with Windows desktop workload.

## Run

```powershell
dotnet run --project .\CalendarTray\CalendarTray.csproj
```

## Build

```powershell
dotnet build .\CalendarTray\CalendarTray.csproj
```

## Notes

This project uses WPF for the flyout and Windows Forms `NotifyIcon` for the tray integration. That keeps the MVP native, small, and dependency-free while still using Windows notification-area behavior.
