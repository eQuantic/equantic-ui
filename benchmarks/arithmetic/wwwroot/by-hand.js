// The same kernels written by hand, as someone who knows JavaScript would: the figure the compiler's are compared
// with. Step for step they are Kernels/*.cs, and measure.py refuses a run whose sums differ.

const MASS = 1200, GRAVITY = 9.81, HALF = 0.78, FRONT = 1.25, REAR = -1.3, HANG = -0.25, RADIUS = 0.32, REST = 0.35,
  STIFFNESS = 42000, DAMPING = 3600, GRIP = 1.15, INERTIA = 1.4, PITCH = 1900, YAW = 2100, ROLL = 520, DRAG = 0.62,
  BITE = 1.6 * 9 * RADIUS * RADIUS / INERTIA;
const SIDE = 257, CELL = 4;
const clamp = (value, low, high) => (value < low ? low : value > high ? high : value);

class Ground {
  constructor() {
    this.heights = new Float64Array(SIDE * SIDE);
    for (let row = 0; row < SIDE; row++)
      for (let column = 0; column < SIDE; column++)
        this.heights[row * SIDE + column] =
          3 * Math.sin(column * 0.07) * Math.cos(row * 0.05) + 0.15 * Math.sin(column * 0.9 + row * 0.7);
  }
  read(x, z, slope) {
    const across = x / CELL + 128, down = z / CELL + 128;
    const column = clamp(Math.floor(across), 0, SIDE - 2), row = clamp(Math.floor(down), 0, SIDE - 2);
    const u = across - column, v = down - row, at = row * SIDE + column, h = this.heights;
    const a = h[at], b = h[at + 1], c = h[at + SIDE], d = h[at + SIDE + 1];
    slope[0] = ((b - a) * (1 - v) + (d - c) * v) / CELL;
    slope[1] = ((c - a) * (1 - u) + (d - b) * u) / CELL;
    return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v;
  }
}

class Vec3 {
  constructor(x, y, z) { this.x = x; this.y = y; this.z = z; }
  add(o) { return new Vec3(this.x + o.x, this.y + o.y, this.z + o.z); }
  sub(o) { return new Vec3(this.x - o.x, this.y - o.y, this.z - o.z); }
  times(s) { return new Vec3(this.x * s, this.y * s, this.z * s); }
  dot(o) { return this.x * o.x + this.y * o.y + this.z * o.z; }
  cross(o) { return new Vec3(this.y * o.z - this.z * o.y, this.z * o.x - this.x * o.z, this.x * o.y - this.y * o.x); }
  unit() { return this.times(1 / Math.sqrt(this.dot(this))); }
}

class Turn {
  constructor(x, y, z, w) { this.x = x; this.y = y; this.z = z; this.w = w; }
  rotate(v) {
    const axis = new Vec3(this.x, this.y, this.z), twice = axis.cross(v).times(2);
    return v.add(twice.times(this.w)).add(axis.cross(twice));
  }
  unrotate(v) { return new Turn(-this.x, -this.y, -this.z, this.w).rotate(v); }
  spun(s, time) {
    const half = time * 0.5, { x: X, y: Y, z: Z, w: W } = this;
    const x = X + half * (s.x * W + s.y * Z - s.z * Y), y = Y + half * (s.y * W + s.z * X - s.x * Z);
    const z = Z + half * (s.z * W + s.x * Y - s.y * X), w = W - half * (s.x * X + s.y * Y + s.z * Z);
    const scale = 1 / Math.sqrt(x * x + y * y + z * z + w * w);
    return new Turn(x * scale, y * scale, z * scale, w * scale);
  }
}

class VectorVehicle {
  constructor(ground, x, z) {
    this.ground = ground;
    this.slope = new Float64Array(2);
    this.wheels = [[-HALF, FRONT], [HALF, FRONT], [-HALF, REAR], [HALF, REAR]].map(([mx, mz], i) =>
      ({ mount: new Vec3(mx, HANG, mz), steers: i < 2, drives: i > 1, spin: 0, load: 0 }));
    this.place = new Vec3(x, ground.read(x, z, this.slope) + 0.85, z);
    this.speed = new Vec3(0, 0, 0);
    this.spin = new Vec3(0, 0, 0);
    this.turn = new Turn(0, 0, 0, 1);
  }
  get sum() { const p = this.place, v = this.speed; return p.x + p.y + p.z + v.x + v.y + v.z + this.turn.w; }
  step(time, throttle, brake, steer) {
    const { turn, place, speed, spin, slope } = this;
    let force = new Vec3(0, -MASS * GRAVITY, 0).sub(speed.times(DRAG * Math.sqrt(speed.dot(speed))));
    let torque = new Vec3(0, 0, 0);
    for (const wheel of this.wheels) {
      const arm = turn.rotate(wheel.mount), at = place.add(arm);
      const squash = REST + RADIUS - (at.y - this.ground.read(at.x, at.z, slope));
      const push = wheel.drives ? throttle * 900 : 0;
      if (squash <= 0) { wheel.load = 0; wheel.spin += push / INERTIA * time; continue; }
      const normal = new Vec3(-slope[0], 1, -slope[1]).unit(), velocity = speed.add(spin.cross(arm));
      wheel.load = Math.max(0, STIFFNESS * squash - DAMPING * velocity.dot(normal));
      const angle = wheel.steers ? steer : 0, facing = turn.rotate(new Vec3(Math.sin(angle), 0, Math.cos(angle)));
      const forward = facing.sub(normal.times(facing.dot(normal))).unit(), side = normal.cross(forward);
      const along = velocity.dot(forward), across = velocity.dot(side);
      const pace = Math.max(Math.abs(along), 3), slip = (wheel.spin * RADIUS - along) / pace;
      const drift = Math.atan2(across, Math.abs(along) + 0.5), limit = GRIP * wheel.load;
      let pull = limit * Math.sin(1.6 * Math.atan(9 * slip)), hold = -limit * Math.sin(1.4 * Math.atan(8 * drift));
      const total = Math.sqrt(pull * pull + hold * hold);
      if (total > limit) { pull *= limit / total; hold *= limit / total; }
      const contact = normal.times(wheel.load).add(forward.times(pull)).add(side.times(hold));
      force = force.add(contact);
      torque = torque.add(arm.sub(normal.times(RADIUS * 0.5)).cross(contact));
      const stop = clamp(wheel.spin * 400, -brake * 1400, brake * 1400);
      wheel.spin += (push - stop - pull * RADIUS) / INERTIA * time / (1 + limit * BITE / pace * time);
    }
    this.speed = speed.add(force.times(time / MASS));
    const inside = turn.unrotate(torque), gain = new Vec3(inside.x / PITCH, inside.y / YAW, inside.z / ROLL);
    this.spin = spin.add(turn.rotate(gain).times(time)).times(1 - 0.6 * time);
    this.place = place.add(this.speed.times(time));
    this.turn = turn.spun(this.spin, time);
  }
}

class FlatVehicle {
  constructor(ground, x, z) {
    this.ground = ground;
    this.slope = new Float64Array(2);
    this.mountX = new Float64Array([-HALF, HALF, -HALF, HALF]);
    this.mountZ = new Float64Array([FRONT, FRONT, REAR, REAR]);
    this.wheelSpin = new Float64Array(4);
    this.px = x; this.py = ground.read(x, z, this.slope) + 0.85; this.pz = z;
    this.vx = this.vy = this.vz = this.wx = this.wy = this.wz = this.qx = this.qy = this.qz = 0; this.qw = 1;
  }
  get sum() { return this.px + this.py + this.pz + this.vx + this.vy + this.vz + this.qw; }
  step(time, throttle, brake, steer) {
    const { px, py, pz, qx, qy, qz, qw, slope, wheelSpin } = this;
    let { vx: bvx, vy: bvy, vz: bvz, wx, wy, wz } = this;
    const rx = 1 - 2 * (qy * qy + qz * qz), ry = 2 * (qx * qy + qz * qw), rz = 2 * (qx * qz - qy * qw);
    const ux = 2 * (qx * qy - qz * qw), uy = 1 - 2 * (qx * qx + qz * qz), uz = 2 * (qy * qz + qx * qw);
    const fx = 2 * (qx * qz + qy * qw), fy = 2 * (qy * qz - qx * qw), fz = 1 - 2 * (qx * qx + qy * qy);
    const drag = DRAG * Math.sqrt(bvx * bvx + bvy * bvy + bvz * bvz);
    let forceX = -bvx * drag, forceY = -MASS * GRAVITY - bvy * drag, forceZ = -bvz * drag;
    let torqueX = 0, torqueY = 0, torqueZ = 0;
    for (let i = 0; i < 4; i++) {
      const mx = this.mountX[i], mz = this.mountZ[i];
      const ax = rx * mx + ux * HANG + fx * mz, ay = ry * mx + uy * HANG + fy * mz, az = rz * mx + uz * HANG + fz * mz;
      const squash = REST + RADIUS - (py + ay - this.ground.read(px + ax, pz + az, slope));
      const push = i > 1 ? throttle * 900 : 0;
      if (squash <= 0) { wheelSpin[i] += push / INERTIA * time; continue; }
      let nx = -slope[0], nz = -slope[1];
      const ny = 1 / Math.sqrt(nx * nx + 1 + nz * nz);
      nx *= ny; nz *= ny;
      const vx = bvx + wy * az - wz * ay, vy = bvy + wz * ax - wx * az, vz = bvz + wx * ay - wy * ax;
      const load = Math.max(0, STIFFNESS * squash - DAMPING * (vx * nx + vy * ny + vz * nz));
      const angle = i < 2 ? steer : 0, s = Math.sin(angle), c = Math.cos(angle);
      let hx = rx * s + fx * c, hy = ry * s + fy * c, hz = rz * s + fz * c;
      const into = hx * nx + hy * ny + hz * nz;
      hx -= nx * into; hy -= ny * into; hz -= nz * into;
      const scale = 1 / Math.sqrt(hx * hx + hy * hy + hz * hz);
      hx *= scale; hy *= scale; hz *= scale;
      const sx = ny * hz - nz * hy, sy = nz * hx - nx * hz, sz = nx * hy - ny * hx;
      const along = vx * hx + vy * hy + vz * hz, across = vx * sx + vy * sy + vz * sz;
      const spin = wheelSpin[i], pace = Math.max(Math.abs(along), 3), slip = (spin * RADIUS - along) / pace;
      const drift = Math.atan2(across, Math.abs(along) + 0.5), limit = GRIP * load;
      let pull = limit * Math.sin(1.6 * Math.atan(9 * slip)), hold = -limit * Math.sin(1.4 * Math.atan(8 * drift));
      const total = Math.sqrt(pull * pull + hold * hold);
      if (total > limit) { pull *= limit / total; hold *= limit / total; }
      const cx = nx * load + hx * pull + sx * hold, cy = ny * load + hy * pull + sy * hold, cz = nz * load + hz * pull + sz * hold;
      forceX += cx; forceY += cy; forceZ += cz;
      const drop = RADIUS * 0.5, bx = ax - nx * drop, by = ay - ny * drop, bz = az - nz * drop;
      torqueX += by * cz - bz * cy; torqueY += bz * cx - bx * cz; torqueZ += bx * cy - by * cx;
      const stop = clamp(spin * 400, -brake * 1400, brake * 1400);
      wheelSpin[i] = spin + (push - stop - pull * RADIUS) / INERTIA * time / (1 + limit * BITE / pace * time);
    }
    const per = 1 / MASS;
    bvx += forceX * time * per; bvy += forceY * time * per; bvz += forceZ * time * per;
    const pitch = (torqueX * rx + torqueY * ry + torqueZ * rz) / PITCH * time;
    const yaw = (torqueX * ux + torqueY * uy + torqueZ * uz) / YAW * time;
    const roll = (torqueX * fx + torqueY * fy + torqueZ * fz) / ROLL * time, calm = 1 - 0.6 * time;
    wx = (wx + rx * pitch + ux * yaw + fx * roll) * calm;
    wy = (wy + ry * pitch + uy * yaw + fy * roll) * calm;
    wz = (wz + rz * pitch + uz * yaw + fz * roll) * calm;
    this.vx = bvx; this.vy = bvy; this.vz = bvz; this.wx = wx; this.wy = wy; this.wz = wz;
    this.px = px + bvx * time; this.py = py + bvy * time; this.pz = pz + bvz * time;
    const half = time * 0.5;
    const x = qx + half * (wx * qw + wy * qz - wz * qy), y = qy + half * (wy * qw + wz * qx - wx * qz);
    const z = qz + half * (wz * qw + wx * qy - wy * qx), w = qw - half * (wx * qx + wy * qy + wz * qz);
    const unit = 1 / Math.sqrt(x * x + y * y + z * z + w * w);
    this.qx = x * unit; this.qy = y * unit; this.qz = z * unit; this.qw = w * unit;
  }
}

class Band {
  constructor(rate, cut, sharpness) {
    const g = Math.tan(Math.PI * cut / rate), k = 1 / sharpness;
    this.a1 = 1 / (1 + g * (g + k)); this.a2 = g * this.a1; this.a3 = g * this.a2; this.first = this.second = 0;
  }
  run(sample) {
    const high = sample - this.second, band = this.a1 * this.first + this.a2 * high;
    const low = this.second + this.a2 * this.first + this.a3 * high;
    this.first = 2 * band - this.first; this.second = 2 * low - this.second;
    return low;
  }
}

const LINE = 4096, FIRES = [0, 0.25, 0.5, 0.75];
class EngineVoice {
  constructor(rate) {
    this.rate = rate; this.seed = 1234567; this.at = 0; this.phase = 0; this.speed = 900; this.before = 0; this.level = 0; this.sum = 0;
    this.last = new Float64Array(4); this.pipe = new Float64Array(LINE); this.box = new Float64Array(LINE);
    this.low = new Band(rate, 1200, 0.75); this.high = new Band(rate, 3000, 0.7); this.air = new Band(rate, 420, 1.6);
    this.gas = new Band(rate, 1500, 0.8); this.rasp = new Band(rate, 900, 0.8);
  }
  noise() {
    let s = this.seed; s ^= s << 13; s ^= s >>> 17; s ^= s << 5; this.seed = s;
    return (s >>> 0) / 2147483648 - 1;
  }
  fill(block, speed, load) {
    const { pipe, box, last } = this, mask = LINE - 1;
    for (let i = 0; i < block.length; i++) {
      this.speed += (speed - this.speed) * 0.0008;
      this.phase += this.speed / 120 / this.rate;
      if (this.phase >= 1) this.phase -= 1;
      let pulse = 0;
      for (let c = 0; c < 4; c++) {
        let since = this.phase - FIRES[c]; if (since < 0) since += 1;
        const beat = since < 0.12 ? Math.sin(since / 0.12 * Math.PI) * (0.35 + 0.65 * load) : 0;
        last[c] += (beat - last[c]) * 0.35; pulse += last[c];
      }
      const noise = this.noise(), gas = this.gas.run(noise) * pulse * 0.4, at = this.at;
      const back = pipe[(at - 240) & mask], front = pulse + gas - back * 0.55;
      pipe[at] = front;
      const room = box[(at - 611) & mask] * 0.4 + box[(at - 890) & mask] * 0.25;
      box[at] = back + room * 0.6;
      this.at = (at + 1) & mask;
      let tone = this.low.run(front + room) + this.high.run(back) * 0.4 + this.air.run(noise) * 0.1 * load;
      tone += this.rasp.run(tone * tone) * 0.3;
      this.level += (tone - this.level) * 0.002;
      const out = Math.tanh((tone - this.level) * 1.6);
      block[i] = out * 0.7 + this.before * 0.3; this.before = out;
    }
    this.sum += Math.abs(block[0]) + Math.abs(block[block.length - 1]);
  }
}

function cars(Kind, count, steps, rate) {
  const ground = new Ground(), all = [];
  for (let i = 0; i < count; i++) all.push(new Kind(ground, (i % 5) * 12 - 24, Math.floor(i / 5) * 14 - 21));
  for (let step = 0; step < steps; step++)
    for (let i = 0; i < count; i++)
      all[i].step(1 / rate, 0.7, (step + i * 37) % 2400 < 240 ? 0.6 : 0, 0.25 * Math.sin(step * 0.002 + i));
  return all.reduce((sum, car) => sum + car.sum, 0);
}

export function run(kernel, count, steps, rate) {
  if (kernel === 'vectors') return cars(VectorVehicle, count, steps, rate);
  if (kernel === 'flat') return cars(FlatVehicle, count, steps, rate);
  if (kernel !== 'voice') throw new Error(`No kernel named ${kernel}.`);
  const voice = new EngineVoice(rate), block = new Float64Array(128);
  for (let i = 0; i < steps; i++) { const push = 0.5 + 0.5 * Math.sin(i * 0.01); voice.fill(block, 1200 + 5200 * push, push); }
  return voice.sum;
}
