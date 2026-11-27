export function getInitials(fullName: string): string {
  const cleaned = fullName.split(",")[0]?.trim() ?? "";
  if (!cleaned) return "CA";
  const parts = cleaned
    .split(/\s+/)
    .map((p) => p.replace(/[^a-zA-Z0-9\u4e00-\u9fff]/g, ""))
    .filter(Boolean);
  if (parts.length === 0) return "CA";
  if (parts.length === 1) {
    return Array.from(parts[0]).slice(0, 2).join("").toUpperCase();
  }
  const firstChar = Array.from(parts[0])[0] ?? "";
  const secondChar = Array.from(parts[1])[0] ?? "";
  return `${firstChar}${secondChar}`.toUpperCase();
}

export function resizeImageToAvatarDataUrl(file: File, targetSize = 160): Promise<string> {
  return new Promise((resolve, reject) => {
    if (!file.type.startsWith("image/")) {
      reject(new Error("NOT_IMAGE"));
      return;
    }

    const reader = new FileReader();
    reader.onerror = () => reject(new Error("READ_FAILED"));
    reader.onload = () => {
      const img = new Image();
      img.onerror = () => reject(new Error("DECODE_FAILED"));
      img.onload = () => {
        const canvas = document.createElement("canvas");
        canvas.width = targetSize;
        canvas.height = targetSize;
        const ctx = canvas.getContext("2d");
        if (!ctx) {
          reject(new Error("CANVAS_UNAVAILABLE"));
          return;
        }

        const side = Math.min(img.width, img.height);
        const sx = Math.max(0, (img.width - side) / 2);
        const sy = Math.max(0, (img.height - side) / 2);
        ctx.drawImage(img, sx, sy, side, side, 0, 0, targetSize, targetSize);

        const webp = canvas.toDataURL("image/webp", 0.84);
        if (webp.startsWith("data:image/webp") && webp.length <= 180_000) {
          resolve(webp);
          return;
        }
        const jpeg = canvas.toDataURL("image/jpeg", 0.82);
        if (jpeg.length <= 180_000) {
          resolve(jpeg);
          return;
        }
        resolve(canvas.toDataURL("image/jpeg", 0.65));
      };
      img.src = String(reader.result ?? "");
    };
    reader.readAsDataURL(file);
  });
}
