/**
 * The browser's answer to `ICodeServer`: a name opens an editor, whose questions are posted to the app's own server
 * (`UseCodeServer`). What is asked, about which text and when is `ServedCode`'s, written once in C#. This is its line, one
 * request for each question, which the next key aborts and the server then ends.
 */

import { addressInCulture } from '../../utils/culture';
import type { CancellationToken } from '../../utils/cancellation';
import { hydrate, type HydratableConstructor } from '../../utils/hydrate';
import type { CodeQuestion } from '../components/CodeQuestion';
import { CodeReply } from '../components/CodeReply';
import { ServedCode } from '../components/ServedCode';

export class WebCodeServer {
  open(name: string, path = ''): ServedCode {
    return new ServedCode(name, path, this);
  }

  async askAsync(question: CodeQuestion, cancellation: CancellationToken): Promise<CodeReply> {
    cancellation.throwIfCancellationRequested();
    const controller = new AbortController();
    const registration = cancellation.register(() => controller.abort());
    try {
      const response = await fetch(addressInCulture('/api/_equantic/code'), {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(question),
        signal: controller.signal,
      });
      if (response.ok)
        return hydrate(
          await response.json(),
          CodeReply as unknown as HydratableConstructor,
        ) as CodeReply;
      const reply = CodeReply.ofStatus(response.status);
      if (reply === null) throw new Error(`The code server answered HTTP ${response.status}.`);
      return reply;
    } catch (error) {
      // The key that aborted the request, as .NET says it. A token cancelled after an answer failed changes nothing.
      if (controller.signal.aborted) cancellation.throwIfCancellationRequested();
      throw error;
    } finally {
      registration.dispose();
    }
  }
}
