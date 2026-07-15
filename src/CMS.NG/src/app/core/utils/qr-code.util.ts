/**
 * Dependency-free QR Code (Model 2) generator, byte mode.
 *
 * Vendored so the CMS pulls in no runtime QR package and unit tests run fully
 * offline. Ported from the public-domain algorithm popularised by Kazuhiko
 * Arase's `qrcode-generator` (MIT). Supports versions 1–10, which covers any
 * URL up to ~200 bytes — far more than the course-detail links we render.
 *
 * Public surface:
 *   - `toQrMatrix(text, ec?)`   → boolean[][] (true = dark module)
 *   - `toQrDataUrl(text, opts?)`→ PNG data URL, drawn on a <canvas>
 */

export type QrErrorCorrectionLevel = 'L' | 'M' | 'Q' | 'H';

export interface QrRenderOptions {
  /** Error-correction level. Defaults to 'M'. */
  ec?: QrErrorCorrectionLevel;
  /** Pixel size of a single module. Defaults to 6. */
  cellSize?: number;
  /** Quiet-zone width, in modules, on every side. Defaults to 4 (spec minimum). */
  margin?: number;
  /** Foreground (dark) colour. Defaults to '#000000'. */
  dark?: string;
  /** Background (light) colour. Defaults to '#ffffff'. */
  light?: string;
}

// --- Galois field arithmetic (GF(256), primitive polynomial 0x11d) ----------

const EXP_TABLE: number[] = new Array<number>(256);
const LOG_TABLE: number[] = new Array<number>(256);
for (let i = 0; i < 8; i++) EXP_TABLE[i] = 1 << i;
for (let i = 8; i < 256; i++) {
  EXP_TABLE[i] = EXP_TABLE[i - 4] ^ EXP_TABLE[i - 5] ^ EXP_TABLE[i - 6] ^ EXP_TABLE[i - 8];
}
for (let i = 0; i < 255; i++) LOG_TABLE[EXP_TABLE[i]] = i;

function glog(n: number): number {
  if (n < 1) throw new Error(`glog(${n})`);
  return LOG_TABLE[n];
}

function gexp(n: number): number {
  while (n < 0) n += 255;
  while (n >= 256) n -= 255;
  return EXP_TABLE[n];
}

// --- Polynomials over GF(256) ------------------------------------------------

class Polynomial {
  private readonly num: number[];

  constructor(num: number[], shift: number) {
    let offset = 0;
    while (offset < num.length && num[offset] === 0) offset++;
    this.num = new Array<number>(num.length - offset + shift).fill(0);
    for (let i = 0; i < num.length - offset; i++) this.num[i] = num[i + offset];
  }

  get(index: number): number {
    return this.num[index];
  }

  get length(): number {
    return this.num.length;
  }

  multiply(other: Polynomial): Polynomial {
    const num = new Array<number>(this.length + other.length - 1).fill(0);
    for (let i = 0; i < this.length; i++) {
      for (let j = 0; j < other.length; j++) {
        num[i + j] ^= gexp(glog(this.get(i)) + glog(other.get(j)));
      }
    }
    return new Polynomial(num, 0);
  }

  mod(other: Polynomial): Polynomial {
    if (this.length - other.length < 0) return this;
    const ratio = glog(this.get(0)) - glog(other.get(0));
    const num = this.num.slice();
    for (let i = 0; i < other.length; i++) num[i] ^= gexp(glog(other.get(i)) + ratio);
    return new Polynomial(num, 0).mod(other);
  }
}

function errorCorrectionPolynomial(ecLength: number): Polynomial {
  let poly = new Polynomial([1], 0);
  for (let i = 0; i < ecLength; i++) poly = poly.multiply(new Polynomial([1, gexp(i)], 0));
  return poly;
}

// --- Reed–Solomon block layout, versions 1–10 (L, M, Q, H) ------------------
// Each entry is a flat list of [blockCount, totalCount, dataCount] triples.

const EC_INDEX: Record<QrErrorCorrectionLevel, number> = { L: 0, M: 1, Q: 2, H: 3 };

// prettier-ignore
const RS_BLOCK_TABLE: number[][] = [
  [1, 26, 19], [1, 26, 16], [1, 26, 13], [1, 26, 9],                       // 1
  [1, 44, 34], [1, 44, 28], [1, 44, 22], [1, 44, 16],                      // 2
  [1, 70, 55], [1, 70, 44], [2, 35, 17], [2, 35, 13],                      // 3
  [1, 100, 80], [2, 50, 32], [2, 50, 24], [4, 25, 9],                      // 4
  [1, 134, 108], [2, 67, 43], [2, 33, 15, 2, 34, 16], [2, 33, 11, 2, 34, 12], // 5
  [2, 86, 68], [4, 43, 27], [4, 43, 19], [4, 43, 15],                      // 6
  [2, 98, 78], [4, 49, 31], [2, 32, 14, 4, 33, 15], [4, 39, 13, 1, 40, 14], // 7
  [2, 121, 97], [2, 60, 38, 2, 61, 39], [4, 40, 18, 2, 41, 19], [4, 40, 14, 2, 41, 15], // 8
  [2, 146, 116], [3, 58, 36, 2, 59, 37], [4, 36, 16, 4, 37, 17], [4, 36, 12, 4, 37, 13], // 9
  [2, 86, 68, 2, 87, 69], [4, 69, 43, 1, 70, 44], [6, 43, 19, 2, 44, 20], [6, 43, 15, 2, 44, 16], // 10
];

const MAX_VERSION = 10;

interface RsBlock {
  totalCount: number;
  dataCount: number;
}

function rsBlocks(version: number, ec: QrErrorCorrectionLevel): RsBlock[] {
  const table = RS_BLOCK_TABLE[(version - 1) * 4 + EC_INDEX[ec]];
  const blocks: RsBlock[] = [];
  for (let i = 0; i < table.length; i += 3) {
    const [count, total, data] = [table[i], table[i + 1], table[i + 2]];
    for (let j = 0; j < count; j++) blocks.push({ totalCount: total, dataCount: data });
  }
  return blocks;
}

// --- Alignment-pattern centres, versions 1–10 -------------------------------

// prettier-ignore
const PATTERN_POSITION_TABLE: number[][] = [
  [], [6, 18], [6, 22], [6, 26], [6, 30],
  [6, 34], [6, 22, 38], [6, 24, 42], [6, 26, 46], [6, 28, 50],
];

// --- BCH codes for format & version information -----------------------------

const G15 = 0b101_0011_0111;
const G15_MASK = 0b101_0100_0001_0010;
const G18 = 0b1_1111_0010_0101;

function bchDigit(data: number): number {
  let digit = 0;
  while (data !== 0) {
    digit++;
    data >>>= 1;
  }
  return digit;
}

function bchTypeInfo(data: number): number {
  let d = data << 10;
  while (bchDigit(d) - bchDigit(G15) >= 0) d ^= G15 << (bchDigit(d) - bchDigit(G15));
  return ((data << 10) | d) ^ G15_MASK;
}

function bchTypeNumber(data: number): number {
  let d = data << 12;
  while (bchDigit(d) - bchDigit(G18) >= 0) d ^= G18 << (bchDigit(d) - bchDigit(G18));
  return (data << 12) | d;
}

// EC bits as they appear in the format string (M=00, L=01, H=10, Q=11).
const EC_FORMAT_BITS: Record<QrErrorCorrectionLevel, number> = { L: 1, M: 0, Q: 3, H: 2 };

// --- Mask functions ----------------------------------------------------------

type MaskFn = (row: number, col: number) => boolean;

const MASK_FUNCTIONS: MaskFn[] = [
  (i, j) => (i + j) % 2 === 0,
  (i) => i % 2 === 0,
  (_i, j) => j % 3 === 0,
  (i, j) => (i + j) % 3 === 0,
  (i, j) => (Math.floor(i / 2) + Math.floor(j / 3)) % 2 === 0,
  (i, j) => ((i * j) % 2) + ((i * j) % 3) === 0,
  (i, j) => (((i * j) % 2) + ((i * j) % 3)) % 2 === 0,
  (i, j) => (((i * j) % 3) + ((i + j) % 2)) % 2 === 0,
];

// --- Bit buffer --------------------------------------------------------------

class BitBuffer {
  readonly buffer: number[] = [];
  length = 0;

  put(num: number, len: number): void {
    for (let i = 0; i < len; i++) this.putBit(((num >>> (len - i - 1)) & 1) === 1);
  }

  putBit(bit: boolean): void {
    const byteIndex = Math.floor(this.length / 8);
    if (this.buffer.length <= byteIndex) this.buffer.push(0);
    if (bit) this.buffer[byteIndex] |= 0x80 >>> (this.length % 8);
    this.length++;
  }
}

// --- Data codewords ----------------------------------------------------------

function lengthInBits(version: number): number {
  // Byte-mode character-count indicator: 8 bits for versions 1–9, 16 for 10+.
  return version < 10 ? 8 : 16;
}

function createData(version: number, ec: QrErrorCorrectionLevel, bytes: number[]): number[] {
  const blocks = rsBlocks(version, ec);
  const buffer = new BitBuffer();
  buffer.put(4, 4); // byte mode indicator
  buffer.put(bytes.length, lengthInBits(version));
  for (const b of bytes) buffer.put(b, 8);

  let totalDataCount = 0;
  for (const block of blocks) totalDataCount += block.dataCount;
  const totalBits = totalDataCount * 8;

  if (buffer.length + 4 <= totalBits) buffer.put(0, 4); // terminator
  while (buffer.length % 8 !== 0) buffer.putBit(false);
  while (buffer.length < totalBits) {
    buffer.put(0xec, 8);
    if (buffer.length >= totalBits) break;
    buffer.put(0x11, 8);
  }

  return interleave(buffer, blocks);
}

function interleave(buffer: BitBuffer, blocks: RsBlock[]): number[] {
  let offset = 0;
  let maxDcCount = 0;
  let maxEcCount = 0;
  const dcData: number[][] = [];
  const ecData: number[][] = [];

  for (let r = 0; r < blocks.length; r++) {
    const dcCount = blocks[r].dataCount;
    const ecCount = blocks[r].totalCount - dcCount;
    maxDcCount = Math.max(maxDcCount, dcCount);
    maxEcCount = Math.max(maxEcCount, ecCount);

    dcData[r] = new Array<number>(dcCount);
    for (let i = 0; i < dcCount; i++) dcData[r][i] = 0xff & buffer.buffer[i + offset];
    offset += dcCount;

    const rsPoly = errorCorrectionPolynomial(ecCount);
    const rawPoly = new Polynomial(dcData[r], rsPoly.length - 1);
    const modPoly = rawPoly.mod(rsPoly);

    ecData[r] = new Array<number>(rsPoly.length - 1);
    for (let i = 0; i < ecData[r].length; i++) {
      const modIndex = i + modPoly.length - ecData[r].length;
      ecData[r][i] = modIndex >= 0 ? modPoly.get(modIndex) : 0;
    }
  }

  let totalCodeCount = 0;
  for (const block of blocks) totalCodeCount += block.totalCount;

  const data = new Array<number>(totalCodeCount);
  let index = 0;
  for (let i = 0; i < maxDcCount; i++) {
    for (let r = 0; r < blocks.length; r++) if (i < dcData[r].length) data[index++] = dcData[r][i];
  }
  for (let i = 0; i < maxEcCount; i++) {
    for (let r = 0; r < blocks.length; r++) if (i < ecData[r].length) data[index++] = ecData[r][i];
  }
  return data;
}

// --- Module matrix -----------------------------------------------------------

type Modules = (boolean | null)[][];

class QrModel {
  readonly moduleCount: number;
  private modules: Modules;
  private dataCache: number[] | null = null;

  constructor(
    private readonly version: number,
    private readonly ec: QrErrorCorrectionLevel,
    private readonly bytes: number[],
  ) {
    this.moduleCount = version * 4 + 17;
    this.modules = this.blankModules();
  }

  private blankModules(): Modules {
    return Array.from({ length: this.moduleCount }, () =>
      new Array<boolean | null>(this.moduleCount).fill(null),
    );
  }

  make(): boolean[][] {
    this.build(false, this.bestMaskPattern());
    // Every module is set once building completes; assert the concrete type.
    return this.modules as boolean[][];
  }

  private bestMaskPattern(): number {
    let minLostPoint = 0;
    let pattern = 0;
    for (let i = 0; i < 8; i++) {
      this.build(true, i);
      const lostPoint = getLostPoint(this.modules as boolean[][]);
      if (i === 0 || minLostPoint > lostPoint) {
        minLostPoint = lostPoint;
        pattern = i;
      }
    }
    return pattern;
  }

  private build(test: boolean, maskPattern: number): void {
    this.modules = this.blankModules();
    this.setupProbePattern(0, 0);
    this.setupProbePattern(this.moduleCount - 7, 0);
    this.setupProbePattern(0, this.moduleCount - 7);
    this.setupAdjustPattern();
    this.setupTimingPattern();
    this.setupTypeInfo(test, maskPattern);
    if (this.version >= 7) this.setupTypeNumber(test);
    if (this.dataCache === null) this.dataCache = createData(this.version, this.ec, this.bytes);
    this.mapData(this.dataCache, maskPattern);
  }

  private setupProbePattern(row: number, col: number): void {
    for (let r = -1; r <= 7; r++) {
      if (row + r <= -1 || this.moduleCount <= row + r) continue;
      for (let c = -1; c <= 7; c++) {
        if (col + c <= -1 || this.moduleCount <= col + c) continue;
        const isDark =
          (r >= 0 && r <= 6 && (c === 0 || c === 6)) ||
          (c >= 0 && c <= 6 && (r === 0 || r === 6)) ||
          (r >= 2 && r <= 4 && c >= 2 && c <= 4);
        this.modules[row + r][col + c] = isDark;
      }
    }
  }

  private setupAdjustPattern(): void {
    const pos = PATTERN_POSITION_TABLE[this.version - 1];
    for (const row of pos) {
      for (const col of pos) {
        if (this.modules[row][col] !== null) continue;
        for (let r = -2; r <= 2; r++) {
          for (let c = -2; c <= 2; c++) {
            this.modules[row + r][col + c] =
              r === -2 || r === 2 || c === -2 || c === 2 || (r === 0 && c === 0);
          }
        }
      }
    }
  }

  private setupTimingPattern(): void {
    for (let r = 8; r < this.moduleCount - 8; r++) {
      if (this.modules[r][6] !== null) continue;
      this.modules[r][6] = r % 2 === 0;
    }
    for (let c = 8; c < this.moduleCount - 8; c++) {
      if (this.modules[6][c] !== null) continue;
      this.modules[6][c] = c % 2 === 0;
    }
  }

  private setupTypeInfo(test: boolean, maskPattern: number): void {
    const data = (EC_FORMAT_BITS[this.ec] << 3) | maskPattern;
    const bits = bchTypeInfo(data);

    for (let i = 0; i < 15; i++) {
      const mod = !test && ((bits >> i) & 1) === 1;
      if (i < 6) this.modules[i][8] = mod;
      else if (i < 8) this.modules[i + 1][8] = mod;
      else this.modules[this.moduleCount - 15 + i][8] = mod;
    }
    for (let i = 0; i < 15; i++) {
      const mod = !test && ((bits >> i) & 1) === 1;
      if (i < 8) this.modules[8][this.moduleCount - i - 1] = mod;
      else if (i < 9) this.modules[8][15 - i - 1 + 1] = mod;
      else this.modules[8][15 - i - 1] = mod;
    }
    this.modules[this.moduleCount - 8][8] = !test; // fixed dark module
  }

  private setupTypeNumber(test: boolean): void {
    const bits = bchTypeNumber(this.version);
    for (let i = 0; i < 18; i++) {
      const mod = !test && ((bits >> i) & 1) === 1;
      this.modules[Math.floor(i / 3)][(i % 3) + this.moduleCount - 8 - 3] = mod;
    }
    for (let i = 0; i < 18; i++) {
      const mod = !test && ((bits >> i) & 1) === 1;
      this.modules[(i % 3) + this.moduleCount - 8 - 3][Math.floor(i / 3)] = mod;
    }
  }

  private mapData(data: number[], maskPattern: number): void {
    let inc = -1;
    let row = this.moduleCount - 1;
    let bitIndex = 7;
    let byteIndex = 0;
    const mask = MASK_FUNCTIONS[maskPattern];

    for (let col = this.moduleCount - 1; col > 0; col -= 2) {
      if (col === 6) col--;
      for (;;) {
        for (let c = 0; c < 2; c++) {
          if (this.modules[row][col - c] === null) {
            let dark = false;
            if (byteIndex < data.length) dark = ((data[byteIndex] >>> bitIndex) & 1) === 1;
            if (mask(row, col - c)) dark = !dark;
            this.modules[row][col - c] = dark;
            bitIndex--;
            if (bitIndex === -1) {
              byteIndex++;
              bitIndex = 7;
            }
          }
        }
        row += inc;
        if (row < 0 || this.moduleCount <= row) {
          row -= inc;
          inc = -inc;
          break;
        }
      }
    }
  }
}

// --- Mask penalty scoring ----------------------------------------------------

function getLostPoint(modules: boolean[][]): number {
  const n = modules.length;
  let lostPoint = 0;

  // Rule 1: runs of same-colour modules in a 3×3 neighbourhood.
  for (let row = 0; row < n; row++) {
    for (let col = 0; col < n; col++) {
      let sameCount = 0;
      const dark = modules[row][col];
      for (let r = -1; r <= 1; r++) {
        if (row + r < 0 || n <= row + r) continue;
        for (let c = -1; c <= 1; c++) {
          if (col + c < 0 || n <= col + c) continue;
          if (r === 0 && c === 0) continue;
          if (dark === modules[row + r][col + c]) sameCount++;
        }
      }
      if (sameCount > 5) lostPoint += 3 + sameCount - 5;
    }
  }

  // Rule 2: 2×2 blocks of one colour.
  for (let row = 0; row < n - 1; row++) {
    for (let col = 0; col < n - 1; col++) {
      let count = 0;
      if (modules[row][col]) count++;
      if (modules[row + 1][col]) count++;
      if (modules[row][col + 1]) count++;
      if (modules[row + 1][col + 1]) count++;
      if (count === 0 || count === 4) lostPoint += 3;
    }
  }

  // Rule 3: finder-like 1:1:3:1:1 patterns.
  for (let row = 0; row < n; row++) {
    for (let col = 0; col < n - 6; col++) {
      if (
        modules[row][col] &&
        !modules[row][col + 1] &&
        modules[row][col + 2] &&
        modules[row][col + 3] &&
        modules[row][col + 4] &&
        !modules[row][col + 5] &&
        modules[row][col + 6]
      ) {
        lostPoint += 40;
      }
    }
  }
  for (let col = 0; col < n; col++) {
    for (let row = 0; row < n - 6; row++) {
      if (
        modules[row][col] &&
        !modules[row + 1][col] &&
        modules[row + 2][col] &&
        modules[row + 3][col] &&
        modules[row + 4][col] &&
        !modules[row + 5][col] &&
        modules[row + 6][col]
      ) {
        lostPoint += 40;
      }
    }
  }

  // Rule 4: overall dark-module balance.
  let darkCount = 0;
  for (let row = 0; row < n; row++) {
    for (let col = 0; col < n; col++) if (modules[row][col]) darkCount++;
  }
  const ratio = Math.abs((100 * darkCount) / (n * n) - 50) / 5;
  lostPoint += ratio * 10;

  return lostPoint;
}

// --- Public API --------------------------------------------------------------

function toBytes(text: string): number[] {
  if (typeof TextEncoder !== 'undefined') return Array.from(new TextEncoder().encode(text));
  // Minimal UTF-8 fallback for environments without TextEncoder.
  const out: number[] = [];
  for (const ch of text) {
    let code = ch.codePointAt(0)!;
    if (code < 0x80) out.push(code);
    else if (code < 0x800) out.push(0xc0 | (code >> 6), 0x80 | (code & 0x3f));
    else if (code < 0x10000)
      out.push(0xe0 | (code >> 12), 0x80 | ((code >> 6) & 0x3f), 0x80 | (code & 0x3f));
    else
      out.push(
        0xf0 | (code >> 18),
        0x80 | ((code >> 12) & 0x3f),
        0x80 | ((code >> 6) & 0x3f),
        0x80 | (code & 0x3f),
      );
  }
  return out;
}

function smallestVersion(byteLength: number, ec: QrErrorCorrectionLevel): number {
  for (let version = 1; version <= MAX_VERSION; version++) {
    let totalDataCount = 0;
    for (const block of rsBlocks(version, ec)) totalDataCount += block.dataCount;
    const available = totalDataCount * 8 - 4 - lengthInBits(version);
    if (byteLength * 8 <= available) return version;
  }
  throw new Error(`Text too long for a version ≤${MAX_VERSION} QR code (${byteLength} bytes).`);
}

/** Builds the module matrix for `text`. `true` = a dark module. */
export function toQrMatrix(text: string, ec: QrErrorCorrectionLevel = 'M'): boolean[][] {
  const bytes = toBytes(text);
  const version = smallestVersion(bytes.length, ec);
  return new QrModel(version, ec, bytes).make();
}

/** Renders `text` to a PNG data URL via an off-screen <canvas>. */
export function toQrDataUrl(text: string, opts: QrRenderOptions = {}): string {
  const { ec = 'M', cellSize = 6, margin = 4, dark = '#000000', light = '#ffffff' } = opts;
  const modules = toQrMatrix(text, ec);
  const count = modules.length;
  const size = (count + margin * 2) * cellSize;

  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d');
  if (!ctx) throw new Error('Canvas 2D context unavailable.');

  ctx.fillStyle = light;
  ctx.fillRect(0, 0, size, size);
  ctx.fillStyle = dark;
  for (let row = 0; row < count; row++) {
    for (let col = 0; col < count; col++) {
      if (modules[row][col]) {
        ctx.fillRect((col + margin) * cellSize, (row + margin) * cellSize, cellSize, cellSize);
      }
    }
  }
  return canvas.toDataURL('image/png');
}
