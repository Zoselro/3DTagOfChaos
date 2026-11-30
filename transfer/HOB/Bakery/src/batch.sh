cd /tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/bk
F="grep -E -i 'loft|props|blade|flag|drip|wheat|\[s3\]|error|trace'"
for k in ${@:-Fruit Jam Mill Apple Almond Orange Choco}; do
  echo "== $k"; rm -f ../cloud/work/$k.blend
  python3 crun.py s2.py $k | grep -E -i "loft|error|trace" | cut -c1-140
  python3 crun.py props.py $k | grep -E "props|Error"
  case $k in
    Fruit) python3 crun.py flag.py Fruit "BOX=(-2.95,-1.0,-0.5,0.1,11.55,13.0)" "FLAG=(-2.84,-0.2,11.78,12.85,1.62)" XCLEAR=-2.74 | grep -E "flag|Error";;
    Mill) python3 crun.py blades.py Mill "HUB=(-3.29,-3.31,14.3)" "NRM=(0,-1,0)" "DR=(-0.17,0.45)" "DLOOSE=(-0.45,0.7)" RMAX=5.1 | grep -E "blade|Error"
          python3 crun.py wheat.py Mill "ZONES=[(-11.8,-6.3,-8.0,-3.7,3.8),(4.6,10.8,-8.0,-3.7,4.6)]" | grep -E "wheat|Error";;
    Apple) python3 crun.py blades.py Apple "HUB=(8.19,0.44,5.79)" "NRM=(0.707,-0.707,0.03)" "DR=(-0.2,0.5)" "DLOOSE=(-0.5,0.7)" RMAX=2.45 | grep -E "blade|Error";;
    Choco) python3 crun.py drips.py Choco "CEN=(0.01,0.0)" "TIERS=[(13.95,22,0.5,1.4),(16.1,15,0.4,1.0),(11.15,40,0.6,1.5)]" | grep -E "drip|Error";;
  esac
  python3 crun.py s3.py $k | grep -E -i "\[s3\]|error|trace"
done
