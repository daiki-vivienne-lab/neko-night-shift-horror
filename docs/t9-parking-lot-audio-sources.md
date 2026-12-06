# T9 駐車場の環境音

`ParkingLotWind.wav` は本プロジェクト用の自作合成音です。外部録音・素材は使用していません。帯域を抑えた擬似風音に緩い揺れをつけ、鈴虫をイメージした3連の鳴きを3組を正弦波から合成して重ねた6秒のモノラル PCM ループです。リポジトリのルートで Python 3 の標準ライブラリだけで再生成できます。鳴きは 4.73〜4.86 kHz の狭い帯域に置き、短い羽音を約 0.12 秒の「リン」にまとめ、約 0.18 秒ごとに3回鳴らします。各組は鳴き始めと強さを少しずつ変え、最後の羽音を弱めています。

周波数の参考は、前翅の共鳴を約 4.6 kHz と報告した鈴虫の研究の要旨です。試作用の周波数とリズムは合成時に設定しました。 [Saga ほか、Research Square プレプリント](https://sciety.org/articles/activity/10.21203/rs.3.rs-9751662/v1)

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
# Each group has three calls: (relative onset, pitch, gain, wing strokes).
stroke_length = 0.052
groups = (
    (0.52, ((0.000, 4790, 0.0135, (0.000, 0.035, 0.070)),
            (0.174, 4790, 0.0150, (0.000, 0.032, 0.074)),
            (0.359, 4790, 0.0115, (0.000, 0.034, 0.067)))),
    (2.22, ((0.000, 4860, 0.0125, (0.000, 0.036, 0.071)),
            (0.188, 4860, 0.0140, (0.000, 0.035, 0.077)),
            (0.365, 4860, 0.0105, (0.000, 0.032, 0.071)))),
    (4.41, ((0.000, 4730, 0.0130, (0.000, 0.039, 0.070)),
            (0.179, 4730, 0.0145, (0.000, 0.032, 0.067)),
            (0.371, 4730, 0.0105, (0.000, 0.037, 0.065)))),
)
calls = [(start + offset, pitch, gain, strokes)
         for start, group in groups for offset, pitch, gain, strokes in group]
frames = bytearray()
for sample in range(rate * duration):
    t = sample / rate
    wind = sum(level * math.sin(math.tau * hz * t + phase)
               for hz, level, phase in partials)
    swell = 0.70 + 0.16 * math.cos(math.tau * t / duration)
    swell += 0.08 * math.sin(3 * math.tau * t / duration)
    insects = 0.0
    for onset, pitch, gain, strokes in calls:
        age = t - onset
        if not 0 <= age < strokes[-1] + stroke_length:
            continue
        amplitude = 0.0
        for index, stroke in enumerate(strokes):
            u = (age - stroke) / stroke_length
            if 0 <= u < 1:
                # Rounded attack, then a longer decay in each wing stroke.
                shape = math.sin(math.pi * u ** 0.72) ** 2
                weight = (0.72, 1.0, 0.46)[index]
                amplitude += weight * shape
        phase = math.tau * pitch * age + 0.08 * math.sin(math.tau * 6.3 * age)
        insects += gain * amplitude * math.sin(phase)
    frames.extend(struct.pack("<h", round(32768 * (1.65 * wind * swell + insects))))

with wave.open("Assets/Audio/ParkingLotWind.wav", "wb") as wav:
    wav.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    wav.writeframes(frames)
```


## 店内と駐車場の境界

入口の外端（ワールド座標 Z = −7 m）を基準に、カメラが駐車場側へ進む最初の 0.85 m で音量が滑らかに立ち上がります。屋外側では、街灯の音源からの距離でさらに減衰します（Unity の Linear ロールオフ、最小距離 4 m、最大距離 14 m）。異変中はこの音源全体がミュートされます。
