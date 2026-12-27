# Third-party notices

Gantry and Signs Tool's own code is under the MIT License ([LICENSE](LICENSE)). Guide signs build on the work below,
each under its own license.

## Sign Builder for Cities: Skylines II, by Andy Smith

https://github.com/andyjsmith/CS2-SignBuilder

The guide sign design format and layout rules (`src/Guide/GuideRenderer.cs`) follow Sign Builder's renderer, and the
theme data and templates in `Resources/Guide/` come from it, adapted for Cities: Skylines 1. Thank you, Andy!

```
MIT License

Copyright (c) 2026 Andy Smith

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

## Roadgeek 2014 fonts, by Sammi De Guzman

`tools/guide/fonts/RG2014*.ttf`, baked into `Resources/Guide/us/*.gbf`. MIT License, see
`tools/guide/fonts/LICENSE-roadgeek.txt`.

## Canadian shields

`tools/guide/ca/ontario.svg`, `quebec.svg` and `tch.svg`, baked into `Resources/Guide/ca/*.gim`, come from Sign Builder's
Canadian theme, where they were drawn for Sign Builder and released under CC0.

## British Columbia HOV and bus lane pictograms

`tools/guide/ca/hov-bus.png`, `hov-car.png`, `hov-diamond.png` and `hov-van.png`, baked into `Resources/Guide/ca/`, are
taken from the British Columbia Ministry of Transportation and Infrastructure's regulatory sign catalogue, so that the
B.C. signs match the official designs. Copyright Province of British Columbia.

## OpenStreetMap Americana shield icons

`tools/guide/interstate.svg` and `us_route.svg`, baked into `Resources/Guide/us/*.gim`. CC0 1.0.
https://github.com/osm-americana/openstreetmap-americana

## Washington State route marker

`tools/guide/wa_route.svg`, baked into `Resources/Guide/us/wa_route.gim`, is the outline of the state route marker for guide
signs (M1-5A) in the Washington State Department of Transportation's Sign Fabrication Manual, M 55-05, with its number
sizes, so that Washington signs match the official design.

## Transport and Motorway fonts

The UK guide signs use Transport Medium, Transport Heavy and Motorway Permanent from https://www.roads.org.uk/fonts.
Crown Copyright. These fonts contain public sector information licensed under the Open Government Licence v1.0
(http://www.nationalarchives.gov.uk/doc/open-government-licence/).

## Alte DIN 1451 Mittelschrift

The Europe (German style) guide signs use "Alte DIN 1451 Mittelschrift" by Peter Wiegel, under the SIL Open Font License 1.1
(`tools/guide/de/fonts/OFL-AlteDIN1451.txt`). DIN 1451 itself is in the public domain.

## Noto Sans KR

The South Korean guide signs use Noto Sans KR Bold by Google (`tools/guide/ko/fonts/NotoSansKR-Bold.otf`, from
https://github.com/notofonts/noto-cjk), baked with its Latin letters and the 2,350 common Hangul syllables into
`Resources/Guide/ko/NotoSansKR.gbf`. SIL Open Font License 1.1, see `tools/guide/ko/fonts/OFL-NotoSansKR.txt`. The Korean
expressway shield is the OpenStreetMap Americana shield above (CC0), which has the same shape and colours.

## Noto Sans SC and Noto Sans JP

The Chinese guide signs, and Chinese and Japanese letters on any sign, use Noto Sans SC Bold and Noto Sans JP Bold by
Google (`tools/guide/zh/fonts/`, from https://github.com/notofonts/noto-cjk), baked into `Resources/Guide/zh/*.gbf`. SIL
Open Font License 1.1, see `tools/guide/zh/fonts/OFL-NotoSansCJK.txt`. The Chinese signs' layouts, colours and shields
were drawn for this mod after China's sign standard, GB 5768.2.

## Spanish signs

The Spanish guide signs use the UK's Transport Medium and Transport Heavy (see above); Spain's own lettering was adapted
from Transport. `Resources/Guide/es/TransportMediumEs.gbf` is Transport Medium with accented letters built from Transport
Heavy's accents (`tools/guide/es/make_font.py`). Colours, route plates and the exit symbol follow Spain's sign standard,
Norma 8.1-IC, as drawn on Wikimedia Commons.

## Everything else

The other shields, symbols and pictures in `tools/guide/` (including the US and Ontario HOV and bus pictures, the B.C.,
New Zealand, German and UK symbols, and the lane ends arrows) were drawn for this mod and are under its MIT License.
