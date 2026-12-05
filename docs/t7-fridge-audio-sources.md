# T7 冷蔵ケース音の出典

`FridgeHumNormal.wav` は本プロジェクト用に 60・120・240 Hz の正弦波を合成した、2秒のモノラル PCM ループです。`FridgeHumAltered.wav` は通常音の低い持続音に、間隔と長さの異なるうなりを加えた8秒のループです。うなりは 73・81 Hz を中心に、一般的な小型スピーカーでも再生しやすいよう 149・227・311 Hz の成分を含みます。さらに、約2秒ごとに短い金属のきしみを重ねています。主な発音開始は 0.45・2.32・4.34・6.42 秒で、最後からループ先頭への間隔を含む最大間隔は 2.08 秒です。きしみの主成分は約 470〜790 Hz で、約 1.6 kHz までの倍音に滑らかな強弱を付けています。いずれも外部の録音、サンプル、ライブラリを使っていません。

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

# (onset, length, start Hz, end Hz, gain)
creaks = (
    (0.45, 0.42, 510, 745, 0.062),
    (0.96, 0.18, 720, 595, 0.040),
    (2.32, 0.34, 695, 480, 0.065),
    (4.34, 0.46, 495, 785, 0.065),
    (4.91, 0.17, 770, 620, 0.037),
    (6.42, 0.31, 660, 470, 0.063),
)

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
    base = hum * (1 - 0.12 * envelope) + growl * envelope
    creak = 0.0
    duck = 0.0
    for onset, length, start_hz, end_hz, gain in creaks:
        age = t - onset
        if 0 <= age < length:
            u = age / length
            shape = math.sin(math.pi * u) ** 2
            phase = math.tau * age * (start_hz + (end_hz - start_hz) * u / 2)
            resonance = (0.28 + 0.13 * math.cos(math.tau * u)) * math.sin(2 * phase + 0.5)
            grain = 0.8 + 0.2 * math.sin(math.tau * 34 * age)
            creak += gain * shape * grain * (math.sin(phase) + resonance)
            duck += 0.23 * shape
    mix = base * (1 - duck) + creak
    knee = 0.165
    if abs(mix) > knee:
        mix = math.copysign(knee + 0.035 * math.tanh((abs(mix) - knee) / 0.035), mix)
    pcm.extend(struct.pack("<h", round(mix * 32768)))

with wave.open(directory + "FridgeHumAltered.wav", "wb") as altered:
    altered.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    altered.writeframes(pcm)
```
