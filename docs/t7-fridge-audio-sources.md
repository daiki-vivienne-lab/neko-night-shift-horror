# T7 冷蔵ケース音の出典

`FridgeHumNormal.wav` は本プロジェクト用に 60・120・240 Hz の正弦波を合成した、2秒のモノラル PCM ループです。`FridgeHumAltered.wav` は通常音の低い持続音に、間隔と長さの異なるうなりを加えた8秒のループです。うなりは 73・81 Hz を中心に、一般的な小型スピーカーでも再生しやすいよう 149・227・311 Hz の成分を含みます。この持続音の奥に、約 74〜81 Hz の基音（中心を 87 Hz から約 77.51 Hz へ、2半音下げています）と、約 280・515・790 Hz の共鳴を持つ低いうめきを重ねています。倍音と弱い息の成分を滑らかに膨らませ、1回の山がおよそ1.5〜2.6秒かけて盛衰します。外部の録音、声サンプル、ライブラリは使っていません。

## 変調音の再生成

リポジトリのルートで、Python 3 の標準ライブラリを使います。

```python
import math
import struct
import wave

directory = "Assets/Audio/"
with wave.open(directory + "FridgeHumNormal.wav", "rb") as normal:
    assert (normal.getnchannels(), normal.getsampwidth(), normal.getframerate()) == (1, 2, 24000)
    baseline = tuple(sample for (sample,) in struct.iter_unpack("<h", normal.readframes(normal.getnframes())))

rate = 24000
duration = 8
surges = ((0.95, 0.73, 0.82), (3.0, 1.05, 1.0), (4.35, 0.58, 0.64), (6.42, 1.12, 0.9))
partials = ((73, 0.038, 0.0), (81, 0.022, 0.9), (149, 0.019, 1.8),
            (227, 0.014, 2.3), (311, 0.008, 0.4))

# Slow swells, with smaller residual voicing in the middle of the loop.
voice_levels = (
    (0.0, 0.0), (1.08, 0.90), (2.32, 0.16), (3.37, 0.72),
    (4.46, 0.22), (5.58, 1.0), (6.88, 0.44), (8.0, 0.0),
)
formants = ((280, 90, 0.70), (515, 120, 0.49), (790, 140, 0.23))
breath = (197.375, 248.625, 303.0, 361.125, 433.75, 489.375, 571.625, 647.0)
pitch_ratio = 2 ** (-2 / 12)
segment = 0
pcm = bytearray()
for i in range(rate * duration):
    t = i / rate
    envelope = 0.0
    for center, radius, strength in surges:
        distance = abs((t - center + duration / 2) % duration - duration / 2)
        if distance < radius:
            envelope += strength * (0.5 + 0.5 * math.cos(math.pi * distance / radius))
    growl = sum(gain * math.sin(math.tau * hz * t + phase) for hz, gain, phase in partials)
    hum = baseline[i % len(baseline)] / 32768
    bed = hum * (1 - 0.12 * envelope) + growl * envelope

    if t >= voice_levels[segment + 1][0]:
        segment += 1
    start, level = voice_levels[segment]
    end, next_level = voice_levels[segment + 1]
    blend = (1 - math.cos(math.pi * (t - start) / (end - start))) / 2
    level += (next_level - level) * blend

    # Periodic, shallow pitch drift. Integrate frequency to keep phase continuous.
    phase = math.tau * 87 * t - 2.55 / 0.5 * math.cos(math.tau * 0.5 * t)
    phase -= 1.25 / 0.625 * math.cos(math.tau * 0.625 * t + 0.9)
    frequency = 87 + 2.55 * math.sin(math.tau * 0.5 * t)
    frequency += 1.25 * math.sin(math.tau * 0.625 * t + 0.9)
    # Keep the formants at the same frequencies as the voiced pitch drops.
    phase *= pitch_ratio
    frequency *= pitch_ratio
    voiced = 0.0
    for harmonic in range(1, 13):
        energy = sum(gain * math.exp(-0.5 * ((frequency * harmonic - center) / width) ** 2)
                     for center, width, gain in formants)
        if harmonic == 1:
            energy += 0.32
        voiced += energy / math.sqrt(harmonic) * math.sin(harmonic * phase + 0.23 * harmonic)

    breath_texture = sum(math.sin(math.tau * hz * t + 0.7 * j * j)
                         for j, hz in enumerate(breath)) / len(breath)
    voice = level * (0.086 * voiced + 0.011 * breath_texture)
    mix = bed * (1 - 0.15 * level) + voice
    knee = 0.155
    if abs(mix) > knee:
        mix = math.copysign(knee + 0.025 * math.tanh((abs(mix) - knee) / 0.025), mix)
    pcm.extend(struct.pack("<h", round(mix * 32768)))

with wave.open(directory + "FridgeHumAltered.wav", "wb") as altered:
    altered.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    altered.writeframes(pcm)
```
