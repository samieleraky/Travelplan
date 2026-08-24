// Deterministisk farve pr. buslinje, så man kan se på kortet og i
// rejseoversigten hvilken linje der er hvilken — uden at kollidere med de
// faste farver for tram, gang eller den røde primærfarve.
const LINE_COLOR_PALETTE = [
  "#7c3aed", // violet
  "#0891b2", // cyan
  "#ea580c", // orange
  "#16a34a", // grøn
  "#c026d3", // magenta
  "#2563eb", // blå
  "#ca8a04", // amber
  "#db2777", // pink
  "#059669", // smaragd
  "#4f46e5", // indigo
];

export function getLineColor(line?: string): string {
  if (!line) return LINE_COLOR_PALETTE[0];

  let hash = 0;
  for (let i = 0; i < line.length; i++) {
    hash = (hash * 31 + line.charCodeAt(i)) >>> 0;
  }

  return LINE_COLOR_PALETTE[hash % LINE_COLOR_PALETTE.length];
}
