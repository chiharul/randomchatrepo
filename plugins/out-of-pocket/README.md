# out-of-pocket

A Claude Code mod that asks your local LM Studio model for a random, out-of-pocket
remark on a timer. Each remark shows up as a toast and in a band above the prompt
(it has a Hide button). Type `/blurt` to get one right away.

## Setup

1. In LM Studio, load a model and start the local server (Developer tab, default port 1234).
2. Change the settings in the plugin config menu, or in `~/.claude/settings.json`:

```json
"pluginConfigs": {
  "out-of-pocket": {
    "options": {
      "wildness": "cosmic",
      "intervalMinutes": 2,
      "baseUrl": "http://localhost:1234/v1",
      "model": "",
      "enabled": true
    }
  }
}
```

| Setting | What it does |
| --- | --- |
| `wildness` | `mild`, `weird`, `unhinged` (default) or `cosmic`. Changes both the prompt and the temperature (0.8 up to 1.6) |
| `intervalMinutes` | Minutes between messages (default 5, minimum 0.25) |
| `baseUrl` | LM Studio's OpenAI-compatible URL |
| `model` | Model id; leave empty to use whatever is loaded |
| `enabled` | Turns the timer and band off without uninstalling |

If LM Studio can't be reached, the mod shows one warning toast and stays quiet until a request works again.
