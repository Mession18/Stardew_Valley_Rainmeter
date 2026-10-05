# StardewUI Development Archive

## Current Version

Final local build: v1.0.0

## Architecture

Modules:
- Clock
- Calendar
- Agenda
- Hotbar
- Vitals

## Completed

- Modular desktop layout
- Proportional resize
- Rainmeter movement/locking
- Calendar lunar/solar system
- Holiday and solar terms
- Recurring tasks
- Pomodoro and countdown
- Custom event appearance
- Custom icons
- Independent task editor
- Multi filter menu

## Build Pipeline

Build.cmd -> candidate build
Test.cmd -> regression
Deploy.cmd -> local deployment

## Important Files

README.md
AGENTS.md
config/build.json
docs/
src/Helper
src/Native
src/StardewUI

## Future Development Notes

Before adding features:
1. Add isolated regression test.
2. Build candidate.
3. Run full Test.cmd.
4. Deploy locally.
5. Update README.

Never commit user data:
- data/desktop.json
- custom icons
- personal shortcuts
- weather settings

## Release History

1.0.0 is the unified release containing all current features.
Previous experimental releases should not be used as distribution versions.
