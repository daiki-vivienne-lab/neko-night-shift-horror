# T9 駐車場の環境音

`ParkingLotWind.wav` は本プロジェクト用の自作合成音です。外部録音・素材は使用していません。帯域を抑えた擬似風音に緩い揺れをつけ、鈴虫をイメージした3回の小さな鳴きを正弦波から合成して重ねた6秒のモノラル PCM ループです。リポジトリのルートで Python 3 の標準ライブラリだけで再生成できます。鳴きは約2 kHzの細い共鳴を軸に、数粒に分かれて緩やかに立ち上がり、余韻を残して減衰します。

```python
import math
import random
import struct
import wave

rate, duration = 24000, 6
rng = random.Random(901)
partials = [(rng.randint(390, 1860) / duration,
             rng.uniform(0.0018, 0.006), rng.uniform(0, math.tau))
            for _ in range(48)]
# Start, length, carrier frequency, gain, pulse rate, and phase offset.
calls = (
    (0.67, 0.57, 1975, 0.011, 7.6, 0.20),
    (2.51, 0.69, 2010, 0.0115, 6.8, 0.36),
    (4.40, 0.52, 1955, 0.0095, 8.0, 0.10),
)
frames = bytearray()
for sample in range(rate * duration):
    t = sample / rate
    wind = sum(level * math.sin(math.tau * hz * t + phase)
               for hz, level, phase in partials)
    swell = 0.70 + 0.16 * math.cos(math.tau * t / duration)
    swell += 0.08 * math.sin(3 * math.tau * t / duration)
    insects = 0.0
    for onset, length, pitch, gain, pulse_rate, offset in calls:
        age = t - onset
        if 0 <= age < length:
            attack = min(age / 0.075, 1)
            release = min((length - age) / 0.24, 1)
            shape = math.sin(math.pi * attack / 2) ** 2
            shape *= math.sin(math.pi * release / 2) ** 2
            grains = 0.56 + 0.44 * math.sin(math.pi * (pulse_rate * age + offset)) ** 2
            phase = math.tau * pitch * age + 0.12 * math.sin(math.tau * 4.1 * age)
            resonances = math.sin(phase) + 0.16 * math.sin(phase + math.tau * 17 * age)
            insects += gain * shape * grains * resonances
    frames.extend(struct.pack("<h", round(32768 * (1.65 * wind * swell + insects))))

with wave.open("Assets/Audio/ParkingLotWind.wav", "wb") as wav:
    wav.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    wav.writeframes(frames)
```


## 店内と駐車場の境界

入口の外端（ワールド座標 Z = −7 m）を基準に、カメラが駐車場側へ進む最初の 0.85 m で音量が滑らかに立ち上がります。屋外側では、街灯の音源からの距離でさらに減衰します（Unity の Linear ロールオフ、最小距離 4 m、最大距離 14 m）。異変中はこの音源全体がミュートされます。
