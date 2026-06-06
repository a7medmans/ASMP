import sharp from "sharp";
import { readFileSync } from "fs";
import { join, dirname } from "path";
import { fileURLToPath } from "url";

const __dirname = dirname(fileURLToPath(import.meta.url));
const root = join(__dirname, "..");
const svg = readFileSync(join(root, "public/icons/icon.svg"));

const sizes = [72, 96, 128, 144, 152, 180, 192, 384, 512];
for (const size of sizes) {
  await sharp(svg).resize(size, size).png().toFile(join(root, `public/icons/icon-${size}.png`));
  console.log(`icon-${size}.png`);
}

await sharp(svg).resize(512, 512).png().toFile(join(root, "public/icons/apple-touch-icon.png"));
console.log("apple-touch-icon.png");
