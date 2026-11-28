import { atom, read, update } from 'claude-code'
import type { EngineInterface, Register } from 'claude-code'

import type { Remark } from '../types'

const last = atom({ plugin: 'out-of-pocket', key: 'last' } as const, null as Remark | null)
const isHidden = atom({ plugin: 'out-of-pocket', key: 'isHidden' } as const, false)

type Level = { temperature: number; vibe: string }

const LEVELS: Record<string, Level> = {
  mild: {
    temperature: 0.8,
    vibe: 'a quirky, slightly odd remark, like a coworker who has had one too many coffees',
  },
  weird: {
    temperature: 1.1,
    vibe: 'a genuinely strange non sequitur, like an overheard sentence from a stranger on a bus',
  },
  unhinged: {
    temperature: 1.35,
    vibe: 'a completely out-of-pocket, unhinged, chaotic statement nobody asked for, delivered with total confidence',
  },
  cosmic: {
    temperature: 1.6,
    vibe: 'a deranged cosmic-horror shower thought mixing the mundane with the incomprehensible, as if reality is glitching',
  },
}

const SEEDS = [
  'pigeons', 'tax law', 'your left sock', 'medieval peasants', 'microwaves', 'the moon',
  'raccoons', 'IKEA furniture', 'ancient Rome', 'cheese', 'dentists', 'the ocean floor',
  'printers', 'geese', 'spreadsheets', 'haunted vending machines', 'frogs', 'elevators',
  'grandmas', 'the concept of Tuesday', 'traffic cones', 'soup', 'lighthouses', 'crabs',
]

const pick = <T,>(xs: readonly T[]): T => xs[Math.floor(Math.random() * xs.length)]!

type Cfg = { level: Level; baseUrl: string; model: string }

let inFlight: Promise<string | null> | null = null
let hasWarned = false

function blurt($: EngineInterface, cfg: Cfg): Promise<string | null> {
  // A manual /blurt during a timed one shares its answer.
  inFlight ??= ask($, cfg).finally(() => {
    inFlight = null
  })
  return inFlight
}

async function ask($: EngineInterface, cfg: Cfg): Promise<string | null> {
  try {
    const body: Record<string, unknown> = {
      messages: [
        {
          role: 'system',
          content:
            'You blurt out ONE random sentence, unprompted, as a running gag. ' +
            `Style: ${cfg.level.vibe}. ` +
            'No preamble, no quotes, no hashtags, no emojis, no explanation. Under 30 words. Keep it SFW.',
        },
        { role: 'user', content: `Say something random. Loosely inspired by: ${pick(SEEDS)}.` },
      ],
      temperature: cfg.level.temperature,
      max_tokens: 80,
      stream: false,
    }
    if (cfg.model) body.model = cfg.model

    const res = await $.http.fetch(`${cfg.baseUrl}/chat/completions`, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(body),
    })
    if (!res.ok) throw new Error(`LM Studio answered ${res.status}`)

    const data = JSON.parse(res.text)
    let text: string = data?.choices?.[0]?.message?.content ?? ''
    // Strip reasoning blocks some local models emit, plus stray quotes.
    text = text.replace(/<think>[\s\S]*?<\/think>/g, '').trim().replace(/^["'“]+|["'”]+$/g, '')
    if (!text) return null

    hasWarned = false
    await update($, last, () => text)
    $.ui.toast(text, { timeoutMs: 10000 })
    return text
  } catch (err) {
    if (!hasWarned) {
      hasWarned = true
      $.ui.toast(`out-of-pocket: can't reach LM Studio at ${cfg.baseUrl} (${String(err).slice(0, 120)})`)
    }
    return null
  }
}

export const register: Register = (on, options) => {
  const wildness = String(options.wildness ?? 'unhinged')
  const level = LEVELS[wildness] ?? LEVELS.unhinged!
  const minutes = Math.max(0.25, Number(options.intervalMinutes ?? 5) || 5)
  const baseUrl = String(options.baseUrl ?? 'http://localhost:1234/v1').replace(/\/+$/, '')
  const model = String(options.model ?? '')
  const isEnabled = options.enabled !== false

  const cfg: Cfg = { level, baseUrl, model }

  on('session.start', async ($, e, next) => {
    const result = await next(e)

    $.command.register({
      name: 'blurt',
      description: 'Ask LM Studio for a random out-of-pocket remark right now',
    })

    if (isEnabled) {
      $.clock.every(minutes * 60_000, () => blurt($, cfg))
    }

    return result
  })

  on('command.run', { command: 'blurt' }, async ($, e, next) => {
    await update($, isHidden, () => false)
    const text = await blurt($, cfg)
    return { text: text ?? 'Nothing yet: is LM Studio running with a model loaded?' }
  })

  on('ui.render', { component: 'AbovePrompt' }, async ($, e, next) => {
    const text = await read($, last)
    if (!isEnabled || e.props.hasSurvey || text === null || (await read($, isHidden))) {
      return next(e)
    }

    const { Box, Button, Text } = $.ui.resolve(e)

    return (
      <Box>
        <Text italic>🗯 {text} </Text>
        <Button key="hide" label="Hide" onPress={() => update($, isHidden, () => true)} />
      </Box>
    )
  })
}
