import { type ComponentType, lazy } from 'react';

/**
 * A screen loaded the first time it is opened (its own file in the build). Layout shows the CleanCom loader meanwhile.
 * `name` is the screen's export in the feature's index.ts.
 */
export function screen<M extends Record<string, unknown>, K extends keyof M & string>(load: () => Promise<M>, name: K) {
  return lazy(async () => ({ default: (await load())[name] as ComponentType }));
}
