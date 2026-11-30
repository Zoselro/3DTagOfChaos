# B안(문 7 m) 재료 건물 4채: s2 → props → (밀 날개·밀밭, 초콜릿 흐름) → s3. 배율 7/2.7 = 2.593(cfgk BSCALE)로 특수 좌표도 키움.
cd /tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/bk
for k in ${@:-Jam Almond Choco Mill}; do
  echo "== $k"; rm -f ../cloud/work/$k.blend
  python3 crun.py s2.py $k | grep -E -i "door P|loft|error|trace" | cut -c1-170
  python3 crun.py props.py $k | grep -E "props|Error"
  case $k in
    Mill) python3 crun.py blades.py Mill "HUB=(-8.53,-8.581,37.074)" "NRM=(0,-1,0)" "DR=(-0.441,1.167)" "DLOOSE=(-1.167,1.815)" RMAX=13.22 | grep -E "blade|Error"
          python3 crun.py wheat.py Mill "ZONES=[(-30.593,-16.333,-20.741,-9.593,9.852),(11.926,28.0,-20.741,-9.593,11.926)]" | grep -E "wheat|Error";;
    Choco) python3 crun.py drips.py Choco "CEN=(0.026,0.0)" "TIERS=[(36.17,35,1.3,3.63),(41.74,24,1.04,2.59),(28.91,64,1.56,3.89)]" | grep -E "drip|Error";;
  esac
  python3 crun.py s3.py $k | grep -E -i "\[s3\]|error|trace"
done
