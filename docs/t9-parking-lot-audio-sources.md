# T9 駐車場の環境音

`ParkingLotWind.wav` は本プロジェクト用の自作合成音です。外部録音・素材は使用していません。帯域を抑えた擬似風音に緩い揺れをつけ、短い虫の鳴き声を正弦波から合成して重ねた6秒のモノラル PCM ループです。リポジトリのルートで Python 3 の標準ライブラリだけで再生成できます。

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
chirps = (
    (0.68, 0.12, 1410, 0.025), (0.87, 0.10, 1470, 0.019),
    (2.52, 0.13, 1300, 0.022), (2.75, 0.11, 1380, 0.019),
    (4.07, 0.10, 1510, 0.021), (4.27, 0.14, 1420, 0.025),
    (4.52, 0.10, 1450, 0.017),
)
frames = bytearray()
for sample in range(rate * duration):
    t = sample / rate
    wind = sum(level * math.sin(math.tau * hz * t + phase)
               for hz, level, phase in partials)
    swell = 0.70 + 0.16 * math.cos(math.tau * t / duration)
    swell += 0.08 * math.sin(3 * math.tau * t / duration)
    insects = 0.0
    for onset, length, pitch, gain in chirps:
        age = t - onset
        if 0 <= age < length:
            shape = math.sin(math.pi * age / length) ** 2
            angle = math.tau * age * (pitch + 55 * age / length)
            insects += gain * shape * (0.8 + 0.2 * math.sin(math.tau * 27 * age)) * math.sin(angle)
    frames.extend(struct.pack("<h", round(32768 * (1.65 * wind * swell + insects))))

with wave.open("Assets/Audio/ParkingLotWind.wav", "wb") as wav:
    wav.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    wav.writeframes(frames)
```


## 店内と駐車場の境界

入口の外端（ワールド座標 Z = −7 m）を基準に、カメラが駐車場側へ進む最初の 0.85 m で音量が滑らかに立ち上がります。屋外側では、街灯の音源からの距離でさらに減衰します（Unity の Linear ロールオフ、最小距離 4 m、最大距離 14 m）。異変中はこの音源全体がミュートされます。
