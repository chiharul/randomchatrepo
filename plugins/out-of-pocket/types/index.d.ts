export type Remark = string

declare module 'claude-code' {
  interface PluginState {
    'out-of-pocket': { last: Remark | null; isHidden: boolean }
  }
}
