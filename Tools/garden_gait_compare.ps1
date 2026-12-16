$pair="[0:v]crop=1080:1320:0:340,scale=720:880:flags=lanczos,pad=724:944:0:64:color=0x19222c,drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='原版   ·   0.5×':x=(w-text_w)/2:y=14:fontsize=30:fontcolor=white[a];[1:v]crop=1080:1320:0:340,scale=720:880:flags=lanczos,pad=724:944:4:64:color=0x19222c,drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='新版   ·   0.5×':x=(w-text_w)/2:y=14:fontsize=30:fontcolor=white[b];[a][b]hstack,setpts=2*PTS,fps=30,tpad=stop_mode=clone:stop=2[v]"
ffmpeg -v error -y -t 6 -i Docs/MiniatureGarden/Finales/Leaders.mp4 -t 6 -i Docs/MiniatureGarden/Gait/Leaders.mp4 -filter_complex $pair -map '[v]' -an -r 30 -t 12 -pix_fmt yuv420p -c:v libx264 -crf 15 -preset fast -movflags +faststart Docs/MiniatureGarden/Gait/Lady.mp4
if($LASTEXITCODE){throw "comparison failed"}


