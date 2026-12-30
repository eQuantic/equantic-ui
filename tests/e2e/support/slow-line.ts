import { createConnection, createServer, type AddressInfo, type Socket } from 'node:net';

/**
 * A slow line in front of a server, for what only a real one shows: the bytes a browser already gave up
 * go on arriving at the server for a while. It carries bytes and knows nothing of requests, so a request
 * the browser cuts is cut there too, and what the line still holds of it is delivered at the line's pace.
 * A network the browser itself slows down (`Network.emulateNetworkConditions`) drops those bytes with the
 * request.
 */
export interface SlowLine {
  readonly port: number;
  /** How many bytes it handed the server so far. */
  readonly carried: number;
  close(): Promise<void>;
}

/** How many bytes the line holds before it asks the browser to wait. */
const HELD = 2 * 1024 * 1024;
/** How many times a second it hands the server what it may carry. */
const TICKS = 20;

export async function slowLine(serverPort: number, bytesPerSecond: number): Promise<SlowLine> {
  const sockets = new Set<Socket>();
  let carried = 0;
  const line = createServer((browser) => {
    const server = createConnection({ port: serverPort, host: 'localhost' });
    const held: Buffer[] = [];
    let size = 0;
    let gone = false;
    const keep = (socket: Socket) => {
      sockets.add(socket);
      socket.on('close', () => sockets.delete(socket));
      socket.on('error', () => {});
    };
    keep(browser);
    keep(server);

    browser.on('data', (bytes: Buffer) => {
      held.push(bytes);
      size += bytes.length;
      if (size >= HELD) browser.pause();
    });
    browser.on('close', () => (gone = true));
    const carry = setInterval(() => {
      for (let left = Math.ceil(bytesPerSecond / TICKS); left > 0 && held.length > 0; ) {
        const [first] = held;
        const taken = first.subarray(0, left);
        if (taken.length === first.length) held.shift();
        else held[0] = first.subarray(taken.length);
        left -= taken.length;
        size -= taken.length;
        carried += taken.length;
        server.write(taken);
      }
      if (size < HELD) browser.resume();
      if (gone && held.length === 0) server.destroy();
    }, 1000 / TICKS);
    server.on('data', (bytes: Buffer) => browser.write(bytes));
    server.on('close', () => {
      clearInterval(carry);
      browser.destroy();
    });
  });
  await new Promise<void>((resolve) => line.listen(0, 'localhost', resolve));
  return {
    port: (line.address() as AddressInfo).port,
    get carried() {
      return carried;
    },
    close: () =>
      new Promise((resolve) => {
        line.close(() => resolve());
        for (const socket of sockets) socket.destroy();
      }),
  };
}
