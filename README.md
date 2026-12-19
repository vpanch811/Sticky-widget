# Sticky-widget

A floating sticky-note bundle for Windows 10 and 11 with the .NET Framework 4.8 desktop runtime.

## Start

First build StickyWidget.exe using the instructions below, then double-click it. The yellow bundle appears on screen. Click it to create a note, or drag a sheet from the bundle and release it where you want it.

## Use notes

- Click inside a note and type. The handwriting-style font is fixed.
- Open the three-dot menu to select General, To-do list, or Quote of the day, and to change the background or text color.
- Select text and use H to highlight, U to underline, or + to add a bracketed annotation.
- In a to-do list, type a task at the bottom and press Enter. Check tasks to mark them complete.
- Drag the note's top edge to move it. Drag the lower-right corner to resize it.
- Click × to delete a note. Right-click the bundle and choose Save and quit to exit.
- Hold Shift while dragging the bundle to move it.
- Right-click the bundle and choose Bring all notes into view to recover misplaced notes. Off-screen notes are also repositioned at startup.

Notes and positions are saved automatically in %LOCALAPPDATA%\StickyWidget\notes.xml. The bundle and notes appear when the Windows desktop or StickyWidget is active. They hide when another app is active. Press Win+D to return to the desktop. Quotes are inserted when an empty note is changed to Quote of the day.

## Build from source

Run build.ps1 in PowerShell on Windows with .NET Framework 4.x installed. It produces StickyWidget.exe alongside the source.



