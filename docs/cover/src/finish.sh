#!/usr/bin/env bash
# Turns a raw 3840x2160 picture into NAME.png (1920x1080) and NAME-1280x720.png (256 colours, for About/Preview.png).
# Usage: finish.sh [--title] SHOT NAME       e.g. finish.sh --title title1 4-title-text-a
# --title writes "SWARM QUEEN" on it. Existing pictures are never overwritten.
# Environment: RAW (default docs/cover/raw), OUT (default docs/cover), FONT
set -euo pipefail

here=$(cd "$(dirname "$0")" && pwd)
raw=${RAW:-$here/../raw}
out=${OUT:-$here/..}
font=${FONT:-$HOME/.local/share/fonts/r/RimWordFont4.ttf}

title=
if [[ ${1:-} == --title ]]; then title=1; shift; fi
[[ $# == 2 ]] || { sed -n '2,5s/^# //p' "$0" >&2; exit 2; }

in=$raw/$1.png
full=$out/$2.png
small=$out/$2-1280x720.png
[[ -f $in ]] || { echo "No such picture: $in" >&2; exit 1; }
for f in "$full" "$small"; do
  [[ ! -e $f ]] || { echo "Already exists: $f" >&2; exit 1; }
done

prepare="[0]null"
if [[ $title ]]; then
  [[ -f $font ]] || { echo "Font not found: $font (set FONT)" >&2; exit 1; }
  text="drawtext=fontfile=$font:text='SWARM QUEEN':fontsize=375:x=(w-tw)/2"
  # More contrast, a blurred shadow, then the white text with a dark border.
  prepare="[0]eq=contrast=1.06:saturation=1.1,format=rgb24[a];\
color=black@0:s=3840x2160:d=1,format=rgba,$text:y=384:fontcolor=black@0.85:borderw=30:bordercolor=black@0.85,gblur=sigma=26[shadow];\
[a][shadow]overlay,$text:y=370:fontcolor=white:borderw=14:bordercolor=0x15181a"
fi

ffmpeg -v error -n -i "$in" -filter_complex "$prepare,split[x][y];\
[x]scale=1920:1080:flags=area[full];\
[y]scale=1280:720:flags=area,format=rgb24,split[p][q];\
[p]palettegen=max_colors=256:stats_mode=single[pal];[q][pal]paletteuse=dither=sierra2_4a[small]" \
  -map "[full]" -frames:v 1 "$full" -map "[small]" -frames:v 1 "$small"
ls -l "$full" "$small"
