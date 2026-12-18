"""Generate original, compact procedural music placeholders for M12-A.

No external samples, recordings, or third-party libraries are used.
"""
from pathlib import Path
import math
import wave

RATE = 22050
SECONDS = 12
ROOT = Path(__file__).resolve().parents[1] / "Assets/_Project/Audio/Resources/Audio/Music"

TRACKS = {
    "menu": (196, [0, 4, 7, 12, 7, 4, 2, 7], 0.09, 0.00),
    "greenlands": (220, [0, 7, 4, 12, 9, 7, 4, 2], 0.12, 0.02),
    "frostlands": (174.61, [0, 3, 7, 10, 7, 3, 5, 2], 0.06, 0.00),
    "ashlands": (146.83, [0, 3, 5, 7, 6, 3, 2, 0], 0.07, 0.05),
    "boss": (130.81, [0, 1, 3, 6, 0, 6, 3, 1], 0.08, 0.09),
}


def make_track(name, root_hz, notes, pluck_gain, drum_gain):
    count = RATE * SECONDS
    samples = [0.0] * count
    beat = SECONDS / len(notes)
    for i in range(count):
        t = i / RATE
        phase = 2 * math.pi * root_hz * t
        # A soft two-harmonic drone, deliberately quieter than gameplay cues.
        sample = .055 * math.sin(phase) + .024 * math.sin(phase * 1.5)
        step = min(len(notes) - 1, int(t / beat))
        local = t - step * beat
        hz = root_hz * 2 ** (notes[step] / 12)
        envelope = math.exp(-3.8 * local)
        sample += pluck_gain * envelope * (
            math.sin(2 * math.pi * hz * local)
            + .32 * math.sin(4 * math.pi * hz * local)
            + .14 * math.sin(6 * math.pi * hz * local)
        )
        if drum_gain:
            pulse = local % (beat / 2)
            sample += drum_gain * math.exp(-35 * pulse) * math.sin(2 * math.pi * 72 * pulse)
        # A short wrap crossfade removes the hard boundary from this prototype loop.
        edge = min(t, SECONDS - t)
        sample *= min(1, edge / .08)
        samples[i] = max(-.8, min(.8, sample))
    ROOT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(ROOT / (name + ".wav")), "wb") as output:
        output.setnchannels(1)
        output.setsampwidth(2)
        output.setframerate(RATE)
        output.writeframes(b"".join(int(s * 32767).to_bytes(2, "little", signed=True) for s in samples))


if __name__ == "__main__":
    for title, definition in TRACKS.items():
        make_track(title, *definition)
