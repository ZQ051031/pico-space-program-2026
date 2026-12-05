"""Regenerate original ambient loops and the project's OFL font subset."""

import argparse
import math
from pathlib import Path
import random
import re
import struct
import wave


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets/StudyRoom/Art"


def write_loop(name, seed, tone_hz, decay):
    rng = random.Random(seed)
    rate = 22050
    duration = 12
    frames = rate * duration
    harmonics = sorted(rng.sample(range(24, 32000), 180))
    bands = [(2 * math.pi * h / frames, rng.uniform(0, math.tau), (h / 12) ** decay)
             for h in harmonics]
    normalizer = sum(amplitude ** 2 for _, _, amplitude in bands) ** 0.5
    data = bytearray(frames * 2)
    for i in range(frames):
        noise = sum(amplitude * math.sin(step * i + phase)
                    for step, phase, amplitude in bands) / normalizer
        swell = 0.7 + 0.13 * math.sin(math.tau * i / frames)
        tone = math.sin(math.tau * tone_hz * i / rate) * 0.035
        value = max(-1, min(1, noise * swell * 0.35 + tone))
        struct.pack_into("<h", data, i * 2, round(value * 32767))
    with wave.open(str(ART / (name + ".wav")), "wb") as output:
        output.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        output.writeframes(data)


def write_font(source, full_coverage):
    from fontTools import subset
    from fontTools.ttLib import TTFont
    from fontTools.varLib.instancer import instantiateVariableFont

    characters = set(range(32, 127))
    for source_file in (ROOT / "Assets/StudyRoom").rglob("*.cs"):
        characters.update(map(ord, re.findall(r"[^\x00-\x7f]", source_file.read_text(encoding="utf-8"))))
    font = instantiateVariableFont(TTFont(source), {"wght": 500}, inplace=True)
    if not full_coverage:
        options = subset.Options()
        options.name_IDs = ["*"]
        subsetter = subset.Subsetter(options=options)
        subsetter.populate(unicodes=characters)
        subsetter.subset(font)
    for record in font["name"].names:
        replacement = {
            1: "Study Room Sans", 2: "Regular", 3: "StudyRoomSans-Regular",
            4: "Study Room Sans Regular", 6: "StudyRoomSans-Regular",
            16: "Study Room Sans", 17: "Regular", 18: "Study Room Sans Regular",
            20: "StudyRoomSans-Regular", 21: "Study Room Sans", 22: "Regular",
            25: "StudyRoomSans",
        }.get(record.nameID)
        if replacement:
            record.string = replacement.encode(record.getEncoding())
    font.save(ART / "StudyRoomSans.ttf")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--font", type=Path, help="Upstream Noto Sans SC variable TTF")
    parser.add_argument("--font-only", action="store_true")
    parser.add_argument("--full-font", action="store_true", help="Keep upstream glyph coverage for user-entered text")
    args = parser.parse_args()
    if args.font:
        write_font(args.font, args.full_font)
    if not args.font_only:
        write_loop("Rain", 106, 96, -0.24)
        write_loop("Breeze", 205, 62, -0.78)


if __name__ == "__main__":
    main()
