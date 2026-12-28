import { writeFileSync } from "node:fs";

const width = 1280;
const height = 720;
const offset = 54;
const picture = Buffer.alloc(offset + width * height * 3);

picture.write("BM", 0, "ascii");
picture.writeUInt32LE(picture.length, 2);
picture.writeUInt32LE(offset, 10);
picture.writeUInt32LE(40, 14);
picture.writeInt32LE(width, 18);
picture.writeInt32LE(height, 22);
picture.writeUInt16LE(1, 26);
picture.writeUInt16LE(24, 28);

for (let y = 0; y < height; y++) {
  for (let x = 0; x < width; x++) {
    picture.set([90 + (120 * y) / height, 60 + (90 * x) / width, 40 + (60 * (x + y)) / (width + height)], offset + (y * width + x) * 3);
  }
}

writeFileSync(process.argv[2], picture);
