@echo off
cd /d "C:\Unity\TTT\Tick Tock Trouble\Presentation\video"
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot5b.blend" --python "rset.py" -a > "shot5b.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot6.blend" --python "rset.py" -a > "shot6.log" 2>&1
echo done > ALLDONE.txt