# Third-party notices

## Silero VAD

- Datei: `src/MeetingNotes.Core/Segmentation/Models/silero_vad.onnx` (eingebettete Ressource)
- Quelle: https://github.com/snakers4/silero-vad, Release-Tag `v6.3`, Pfad `src/silero_vad/data/silero_vad.onnx`
- SHA-256: `f6f4407b41e05e277e7f5cfd9b9ae957b1dfe763c6076a934734c0b448e09b31`
- Lizenz: MIT

```text
MIT License

Copyright (c) 2020-present Silero Team

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## WeSpeaker ResNet34-LM (VoxCeleb)

- Datei: `src/MeetingNotes.Core/Speakers/Models/voxceleb_resnet34_LM.onnx` (eingebettete Ressource)
- Quelle: https://huggingface.co/Wespeaker/wespeaker-voxceleb-resnet34-LM, Revision `f0c48c298fd835726c27956a5d617bad7115627e`, Datei `voxceleb_resnet34_LM.onnx`
- SHA-256: `7bb2f06e9df17cdf1ef14ee8a15ab08ed28e8d0ef5054ee135741560df2ec068`
- Lizenz des Modells: Creative Commons Attribution 4.0 International (CC BY 4.0), https://creativecommons.org/licenses/by/4.0/; trainiert auf VoxCeleb (https://www.robots.ox.ac.uk/~vgg/data/voxceleb/)
- Lizenz des Toolkits WeSpeaker (https://github.com/wenet-e2e/wespeaker): Apache License 2.0, https://www.apache.org/licenses/LICENSE-2.0
- Urheber: WeSpeaker-Team (Hongji Wang, Chengdong Liang, Shuai Wang, Zhengyang Chen, Binbin Zhang, Xu Xiang, Yanlei Deng, Yanmin Qian), „WeSpeaker: A Research and Production Oriented Speaker Embedding Learning Toolkit“, ICASSP 2023
- Änderungen: keine; die Merkmale (Fbank) berechnet die App in eigenem Code.

## FlaUI.UIA3

- Paket: `FlaUI.UIA3` 5.0.0 (mit `FlaUI.Core`), https://github.com/FlaUI/FlaUI; liest das Teams-Fenster über UI Automation
- Lizenz: MIT, Copyright (c) 2016 Roman Roemer und Mitwirkende; Lizenztext: https://github.com/FlaUI/FlaUI/blob/master/LICENSE
