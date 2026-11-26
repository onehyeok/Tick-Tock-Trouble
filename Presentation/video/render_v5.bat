@echo off
cd /d "C:\Unity\TTT\Tick Tock Trouble\Presentation\video"
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot6.blend" --python "rset.py" -a > "shot6.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot1.blend" --python "rset.py" -a > "shot1.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot2.blend" --python "rset.py" -a > "shot2.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot3.blend" --python "rset.py" -a > "shot3.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot4.blend" --python "rset.py" -a > "shot4.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot5.blend" --python "rset.py" -a > "shot5.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot7.blend" --python "rset.py" -a > "shot7.log" 2>&1
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b "shot8.blend" --python "rset.py" -a > "shot8.log" 2>&1
echo done > ALLDONE.txt
