"use strict";
/* PNG files from cells and back (GM4 step B4): grey at 8 or 16 bits, or a byte a cell into a table of colours. A grey row's
   filter is the one with the smallest sum of steps, so the same cells give the same bytes (with the same zlib). */
const zlib = require("node:zlib");
const TABLE = Int32Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c; });
const crc = buffer => { let c = -1; for (const byte of buffer) c = TABLE[(c ^ byte) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
function chunk(type, data) {
  const out = Buffer.alloc(12 + data.length); out.writeUInt32BE(data.length, 0); out.write(type, 4, "latin1"); data.copy(out, 8); out.writeUInt32BE(crc(out.subarray(4, 8 + data.length)), 8 + data.length); return out;
}
function encode(width, height, cells, { bits = 8, palette = null } = {}) {
  const bpp = bits / 8, stride = width * bpp, raw = Buffer.alloc((stride + 1) * height), rows = [0, 1, 2, 3, 4].map(() => Buffer.alloc(stride));
  let before = Buffer.alloc(stride), row = Buffer.alloc(stride);
  for (let y = 0; y < height; y++) {
    if (bits === 16) for (let x = 0; x < width; x++) row.writeUInt16BE(cells[y * width + x], x * 2); else for (let x = 0; x < width; x++) row[x] = cells[y * width + x];
    let best = 0;
    if (!palette) {
      const sums = [0, 0, 0, 0, 0];
      for (let i = 0; i < stride; i++) {
        const v = row[i], a = i >= bpp ? row[i - bpp] : 0, b = before[i], c = i >= bpp ? before[i - bpp] : 0, p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c);
        const values = [v, v - a, v - b, v - ((a + b) >> 1), v - (pa <= pb && pa <= pc ? a : pb <= pc ? b : c)];
        for (let f = 0; f < 5; f++) { const d = values[f] & 255; rows[f][i] = d; sums[f] += d < 128 ? d : 256 - d; }
      }
      for (let f = 1; f < 5; f++) if (sums[f] < sums[best]) best = f;
    } else row.copy(rows[0]);
    raw[y * (stride + 1)] = best; rows[best].copy(raw, y * (stride + 1) + 1);
    [before, row] = [row, before];
  }
  const head = Buffer.alloc(13); head.writeUInt32BE(width, 0); head.writeUInt32BE(height, 4); head[8] = bits; head[9] = palette ? 3 : 0;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk("IHDR", head), ...(palette ? [chunk("PLTE", Buffer.from(palette.flat()))] : []), chunk("IDAT", zlib.deflateSync(raw, { level: 9, memLevel: 9 })), chunk("IEND", Buffer.alloc(0))]);
}
/** What encode wrote: width, height, the cells, and the colours of a table. */
function decode(file) {
  let at = 8, head = null, palette = null; const data = [];
  while (at < file.length) { const length = file.readUInt32BE(at), type = file.toString("latin1", at + 4, at + 8), body = file.subarray(at + 8, at + 8 + length); at += 12 + length; if (type === "IHDR") head = body; else if (type === "PLTE") palette = body; else if (type === "IDAT") data.push(body); }
  const width = head.readUInt32BE(0), height = head.readUInt32BE(4), bpp = head[8] / 8, stride = width * bpp, raw = zlib.inflateSync(Buffer.concat(data)), out = Buffer.alloc(stride * height);
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)], from = y * (stride + 1) + 1, to = y * stride;
    for (let i = 0; i < stride; i++) {
      const a = i >= bpp ? out[to + i - bpp] : 0, b = y ? out[to + i - stride] : 0, c = y && i >= bpp ? out[to + i - stride - bpp] : 0, p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c);
      out[to + i] = raw[from + i] + [0, a, b, (a + b) >> 1, pa <= pb && pa <= pc ? a : pb <= pc ? b : c][filter];
    }
  }
  const cells = bpp === 2 ? Uint16Array.from({ length: width * height }, (_, i) => out.readUInt16BE(i * 2)) : new Uint8Array(out);
  return { width, height, cells, palette: palette && Array.from({ length: palette.length / 3 }, (_, k) => [...palette.subarray(k * 3, k * 3 + 3)]) };
}

module.exports = { encode, decode };
