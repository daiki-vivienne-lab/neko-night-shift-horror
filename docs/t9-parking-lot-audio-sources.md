# T9 駐車場の環境音

`ParkingLotWind.wav` は本プロジェクト用の自作合成音です。外部録音・素材は使用していません。帯域を抑えた擬似風音に緩い揺れをつけ、鈴虫をイメージした3回の小さな鳴きを正弦波から合成して重ねた6秒のモノラル PCM ループです。リポジトリのルートで Python 3 の標準ライブラリだけで再生成できます。鳴きは 4.73〜4.86 kHz の狭い帯域に置き、強さと間隔の異なる短い羽音をまとめてトリルにしています。各トリルの細かな羽音を連続させ、ひと鳴きの中で強さを3回ゆっくり膨らませます。最後の山は低くして、余韻を柔らかく残します。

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
# Each trill has a single carrier and a sequence of wing strokes.
# Stroke times are relative to the call start, with time in seconds.
calls = (
    (0.52, 4790, 0.0145, (0.000, 0.039, 0.083, 0.128, 0.168, 0.216, 0.266, 0.321)),
    (2.19, 4860, 0.0140, (0.000, 0.038, 0.078, 0.122, 0.163, 0.207, 0.254, 0.300, 0.353, 0.411)),
    (4.37, 4730, 0.0125, (0.000, 0.043, 0.086, 0.133, 0.182, 0.238, 0.297)),
)
stroke_length = 0.065
trill_stretch = 1.42
frames = bytearray()
for sample in range(rate * duration):
    t = sample / rate
    wind = sum(level * math.sin(math.tau * hz * t + phase)
               for hz, level, phase in partials)
    swell = 0.70 + 0.16 * math.cos(math.tau * t / duration)
    swell += 0.08 * math.sin(3 * math.tau * t / duration)
    insects = 0.0
    for onset, pitch, gain, strokes in calls:
        age = (t - onset) / trill_stretch
        if not 0 <= age < strokes[-1] + stroke_length:
            continue
        amplitude = 0.0
        for index, stroke in enumerate(strokes):
            u = (age - stroke) / stroke_length
            if 0 <= u < 1:
                # Rounded attack, then a longer decay in each wing stroke.
                shape = math.sin(math.pi * u ** 0.72) ** 2
                weight = 0.84 + 0.16 * math.sin(1.9 * index + 0.3)
                if index >= len(strokes) - 2:
                    weight *= (0.66, 0.36)[index - len(strokes) + 2]
                if index == 0:
                    weight *= 0.65
                amplitude += weight * shape
        real_age = t - onset
        phase = math.tau * pitch * real_age + 0.08 * math.sin(math.tau * 6.3 * real_age)
        position = age / (strokes[-1] + stroke_length)
        swell_three_times = 0.48
        for center, width, strength in ((0.18, 0.080, 0.63),
                                        (0.44, 0.088, 0.78),
                                        (0.70, 0.091, 0.48)):
            swell_three_times += strength * math.exp(-0.5 * ((position - center) / width) ** 2)
        insects += 0.905 * gain * amplitude * swell_three_times * math.sin(phase)
    frames.extend(struct.pack("<h", round(32768 * (1.65 * wind * swell + insects))))

with wave.open("Assets/Audio/ParkingLotWind.wav", "wb") as wav:
    wav.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    wav.writeframes(frames)
```


## 店内と駐車場の境界

入口の外端（ワールド座標 Z = −7 m）を基準に、カメラが駐車場側へ進む最初の 0.85 m で音量が滑らかに立ち上がります。屋外側では、街灯の音源からの距離でさらに減衰します（Unity の Linear ロールオフ、最小距離 4 m、最大距離 14 m）。異変中はこの音源全体がミュートされます。
