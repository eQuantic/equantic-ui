/**
 * Whether the page runs in Firefox, told by a member of its window no other engine has: where the engines answer the same
 * question differently and none says which way it does, the rule is chosen by the engine.
 */
export function isFirefox(): boolean {
  return typeof window !== 'undefined' && 'mozInnerScreenX' in window;
}
