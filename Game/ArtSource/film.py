"""
Turns the frames FilmTrial saved into videos, one for each action, with the video maker built into Blender.

    blender -b --factory-startup -P film.py -- <folder of folders of frames> <folder for the videos> [frames a second] [share, of how many]

Tools/film.ps1 runs it.
"""
import bpy, os, sys

given = sys.argv[sys.argv.index("--") + 1:]
frames, videos, rate, share, shares = given + ["60", "0", "1"][len(given) - 2:]
os.makedirs(videos, exist_ok=True)
scene = bpy.context.scene
scene.view_settings.view_transform = "Standard"
render = scene.render
render.fps = int(float(rate))
render.resolution_percentage = 100
render.use_sequencer = True
render.image_settings.media_type = "VIDEO"
render.image_settings.file_format = "FFMPEG"
render.ffmpeg.format = "MPEG4"
render.ffmpeg.codec = "H264"
render.ffmpeg.constant_rate_factor = "HIGH"
render.ffmpeg.ffmpeg_preset = "GOOD"
# A whole picture often enough that a browser can step back and forth.
render.ffmpeg.gopsize = 6
render.ffmpeg.audio_codec = "NONE"

for name in sorted(os.listdir(frames))[int(share)::int(shares)]:
    folder = os.path.join(frames, name)
    shots = sorted(f for f in os.listdir(folder) if f.endswith(".jpg")) if os.path.isdir(folder) else []
    if not shots:
        continue
    editor = scene.sequence_editor or scene.sequence_editor_create()
    for strip in list(editor.strips):
        editor.strips.remove(strip)
    strip = editor.strips.new_image("film", os.path.join(folder, shots[0]), channel=1, frame_start=1)
    for shot in shots[1:]:
        strip.elements.append(shot)
    strip.frame_final_duration = len(shots)
    first = strip.elements[0]
    size = bpy.data.images.load(os.path.join(folder, shots[0])).size
    render.resolution_x, render.resolution_y = int(size[0]) // 2 * 2, int(size[1]) // 2 * 2
    scene.frame_start, scene.frame_end = 1, len(shots)
    render.filepath = os.path.join(videos, name + ".mp4")
    bpy.ops.render.render(animation=True)
    print("FILM", name, len(shots), "frames")
