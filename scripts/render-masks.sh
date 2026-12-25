#!/bin/sh
# Renders docs/masks/*/*.svg to the mask PNGs the game loads. Needs librsvg and ImageMagick.
set -eu
cd "$(dirname "$0")/.."

render() {
    out="$2/Textures/Things/Pawn/Mechanoid/AllegianceOverlays"
    mkdir -p "$out"
    for side in north east south; do
        rsvg-convert "docs/masks/$1/$side.svg" | magick - -alpha off -strip "PNG24:$out/MQ_MechMilitorQueen_$side.png"
    done
}

render vanilla .
render biotech-mech-retexture Mods/BiotechMechRetexture
