import { expect, test } from 'claude-code/testing'

test('/blurt asks LM Studio with the wildness temperature and shows the remark', { options: { wildness: 'cosmic', model: 'my-model' } }, async ($, on) => {
  const sent: { url: string; body: any }[] = []
  const toasts: string[] = []

  on('command.register', () => ({ value: { command: 'blurt' } }))
  on('clock.every', () => ({ value: undefined }))
  on('session.start', (_, e) => ({ cwd: e.cwd }))
  on('ui.toast', (_, e) => { toasts.push((e as any).text); return { value: undefined } })
  on('http.fetch', (_, e) => {
    sent.push({ url: e.url, body: JSON.parse(String(e.init?.body)) })
    return {
      value: {
        status: 200, ok: true, headers: {},
        text: JSON.stringify({ choices: [{ message: { content: '"<think>hmm</think>The moon owes me eleven dollars."' } }] }),
      },
    }
  })

  await $.session.start({ cwd: '/', surface: 'desktop', isInteractive: true })
  const out = await $.command.run({ command: 'blurt', args: '' } as any)

  expect(sent[0]!.url).toBe('http://localhost:1234/v1/chat/completions')
  expect(sent[0]!.body.temperature).toBe(1.6)
  expect(sent[0]!.body.model).toBe('my-model')
  expect((out as any).text).toBe('The moon owes me eleven dollars.')
  expect(toasts).toContain('The moon owes me eleven dollars.')
})

test('an unreachable LM Studio warns once', async ($, on) => {
  const toasts: string[] = []
  on('command.register', () => ({ value: { command: 'blurt' } }))
  on('clock.every', () => ({ value: undefined }))
  on('session.start', (_, e) => ({ cwd: e.cwd }))
  on('ui.toast', (_, e) => { toasts.push((e as any).text); return { value: undefined } })
  on('http.fetch', () => { throw new Error('ECONNREFUSED') })

  await $.session.start({ cwd: '/', surface: 'desktop', isInteractive: true })
  await $.command.run({ command: 'blurt', args: '' } as any)
  await $.command.run({ command: 'blurt', args: '' } as any)

  expect(toasts.length).toBe(1)
  expect(toasts[0]).toContain("can't reach LM Studio")
})
