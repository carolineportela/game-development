"""
Gerador de áudio do Sugar Rush Girl: efeitos sonoros e trilhas chiptune
sintetizados por código (numpy). Todo o áudio é ORIGINAL.
Uso: python gen_audio.py <pasta_destino>
"""
import os
import sys
import wave
import numpy as np

OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
SR = 44100
rng = np.random.default_rng(42)


def write(name, sig, vol=0.6):
    os.makedirs(OUT, exist_ok=True)
    sig = np.clip(sig * vol, -1, 1)
    data = (sig * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def t_of(dur):
    return np.arange(int(SR * dur)) / SR


def square(freq, t, duty=0.5):
    phase = np.cumsum(np.broadcast_to(freq, t.shape) / SR)
    return np.where((phase % 1.0) < duty, 1.0, -1.0)


def triangle(freq, t):
    phase = np.cumsum(np.broadcast_to(freq, t.shape) / SR)
    return 2 * np.abs(2 * (phase % 1.0) - 1) - 1


def env(t, attack=0.005, decay=None):
    dur = t[-1] if len(t) else 0
    e = np.minimum(1, t / max(attack, 1e-4))
    if decay is None:
        decay = dur
    e *= np.clip(1 - (t - attack) / max(decay, 1e-4), 0, 1)
    return e


def note(f, dur, wave_fn=square, duty=0.5, vol=1.0):
    t = t_of(dur)
    if f <= 0:
        return np.zeros_like(t)
    s = wave_fn(f, t, duty) if wave_fn is square else wave_fn(f, t)
    return s * env(t, 0.004, dur * 0.95) * vol


def seq(notes, wave_fn=square, duty=0.5):
    return np.concatenate([note(f, d, wave_fn, duty) for f, d in notes])


def hz(n):
    """Nota MIDI -> frequência."""
    return 440.0 * 2 ** ((n - 69) / 12)


# ---------------- Efeitos sonoros ----------------
def sfx():
    t = t_of(0.18)
    write("jump", square(np.linspace(320, 760, len(t)), t, 0.25) * env(t, 0.003, 0.18), 0.35)
    t = t_of(0.2)
    write("double_jump", square(np.linspace(520, 1150, len(t)), t, 0.125) * env(t, 0.003, 0.2), 0.32)
    write("star", seq([(hz(83), 0.06), (hz(88), 0.16)], duty=0.25), 0.3)
    write("gem", seq([(hz(84), 0.05), (hz(88), 0.05), (hz(91), 0.05), (hz(96), 0.2)], duty=0.25), 0.3)
    write("heart", seq([(hz(72), 0.07), (hz(76), 0.07), (hz(79), 0.07), (hz(84), 0.25)], triangle), 0.55)
    write("powerup", seq([(hz(n), 0.06) for n in (72, 76, 79, 84, 76, 79, 84, 88)] + [(hz(91), 0.35)], duty=0.25), 0.3)
    t = t_of(0.35)
    hurt = square(np.linspace(420, 110, len(t)), t, 0.5) * 0.6 + rng.uniform(-1, 1, len(t)) * 0.4
    write("hurt", hurt * env(t, 0.003, 0.35), 0.35)
    t = t_of(0.14)
    write("stomp", (triangle(np.linspace(220, 60, len(t)), t) + rng.uniform(-1, 1, len(t)) * 0.3) * env(t, 0.002, 0.14), 0.7)
    t = t_of(0.5)
    boo = triangle(300 + 40 * np.sin(2 * np.pi * 6 * t), t) * env(t, 0.08, 0.5)
    write("ghost", boo, 0.35)
    t = t_of(0.25)
    write("bounce", triangle(np.linspace(150, 600, len(t)), t) * env(t, 0.003, 0.25), 0.6)
    write("checkpoint", seq([(hz(79), 0.08), (hz(84), 0.08), (hz(88), 0.3)], triangle), 0.55)
    write("level_complete", seq([(hz(n), d) for n, d in ((72, .1), (76, .1), (79, .1), (84, .2), (79, .1), (84, .45))], duty=0.25), 0.35)
    write("game_over", seq([(hz(n), d) for n, d in ((72, .2), (67, .2), (64, .2), (60, .6))], triangle), 0.6)
    write("click", seq([(hz(96), 0.03)], duty=0.25), 0.25)
    t = t_of(0.4)
    write("fall", square(np.linspace(900, 120, len(t)), t, 0.5) * env(t, 0.003, 0.4), 0.25)


# ---------------- Música ----------------
def render_track(melody, bass, bpm, bars_repeat=1, duty=0.25, drums=True):
    beat = 60 / bpm
    step = beat / 2  # colcheias

    def render(line, fn, d, vol):
        out = []
        for n, steps in line:
            dur = steps * step
            out.append(note(hz(n) if n else 0, dur, fn, d, vol))
        return np.concatenate(out)

    mel = render(melody, square, duty, 0.5)
    bas = render(bass, triangle, 0.5, 0.8)
    n = min(len(mel), len(bas))
    mix = mel[:n] * 0.55 + bas[:n] * 0.6
    if drums:
        step_len = int(step * SR)
        kick_t = t_of(0.08)
        kick = np.sin(2 * np.pi * np.cumsum(np.linspace(150, 45, len(kick_t))) / SR) * env(kick_t, 0.001, 0.08)
        hat_t = t_of(0.03)
        hat = rng.uniform(-1, 1, len(hat_t)) * env(hat_t, 0.001, 0.03) * 0.35
        for i in range(n // step_len):
            pos = i * step_len
            piece = kick if i % 4 == 0 else hat
            end = min(n, pos + len(piece))
            mix[pos:end] += piece[: end - pos] * 0.5
    mix = np.tile(mix, bars_repeat)
    return mix


def music():
    # Tema das fases: alegre, Dó maior, 140 BPM (16 compassos)
    C, D, E, F, G, A, B = 72, 74, 76, 77, 79, 81, 83
    phrase_a = [(E, 2), (G, 2), (C + 12, 2), (G, 2), (A, 2), (G, 1), (E, 1), (D, 2), (E, 2),
                (F, 2), (A, 2), (C + 12, 2), (A, 2), (G, 3), (E, 1), (C, 4)]
    phrase_b = [(E, 1), (F, 1), (G, 2), (G, 2), (A, 1), (G, 1), (E, 2), (C, 2), (D, 2), (E, 2),
                (F, 1), (E, 1), (D, 2), (B - 12, 2), (C, 2), (D, 2), (E, 4), (0, 2)]
    phrase_c = [(A, 2), (C + 12, 2), (B, 2), (A, 2), (G, 2), (E, 2), (C, 4),
                (D, 2), (F, 2), (E, 2), (D, 2), (C, 8)]
    melody = phrase_a + phrase_b + phrase_a + phrase_c
    roots = [48, 48, 53, 55, 48, 48, 53, 55, 45, 45, 50, 55, 53, 55, 48, 48]
    bass = []
    for r in roots:
        bass += [(r, 2), (r + 7, 2), (r + 12, 2), (r + 7, 2)]
    track = render_track(melody, bass, 140)
    write("music_level", track, 0.5)

    # Tema do menu: mais calmo, 100 BPM, sem bateria
    melody_m = [(E, 4), (G, 2), (A, 2), (G, 4), (E, 4), (D, 4), (E, 2), (F, 2), (E, 8),
                (C, 4), (D, 2), (E, 2), (G, 4), (A, 4), (G, 4), (F, 2), (D, 2), (C, 8)]
    roots_m = [48, 45, 53, 55, 48, 45, 53, 48]
    bass_m = []
    for r in roots_m:
        bass_m += [(r, 4), (r + 7, 4)]
    write("music_menu", render_track(melody_m, bass_m, 100, duty=0.5, drums=False), 0.45)

    # Tema do castelo (fase final): Lá menor, 150 BPM
    Am = [69, 72, 76, 72, 69, 72, 76, 79, 77, 76, 74, 72, 74, 71, 67, 71,
          69, 72, 76, 81, 79, 76, 72, 76, 74, 72, 71, 69, 71, 68, 69, 0]
    melody_c = [(n, 2) for n in Am]
    roots_c = [45, 45, 50, 52, 45, 45, 50, 52]
    bass_c = []
    for r in roots_c:
        bass_c += [(r, 2), (r + 12, 2), (r + 7, 2), (r + 12, 2)]
    write("music_castle", render_track(melody_c, bass_c, 150), 0.5)


if __name__ == "__main__":
    sfx()
    music()
    print("Áudios gerados em", OUT)
