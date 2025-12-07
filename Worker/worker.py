import os
import argparse
# Patch for Pillow 10+ compatibility with MoviePy 1.x
import PIL.Image
if not hasattr(PIL.Image, 'ANTIALIAS'):
    PIL.Image.ANTIALIAS = PIL.Image.LANCZOS

from moviepy.editor import (
    ImageClip, AudioFileClip, concatenate_videoclips, CompositeVideoClip, vfx
)

def create_video(image_files, audio_file, output_file, total_duration, format_type):
    print(f"Processing {len(image_files)} images...")
    print(f"Audio: {audio_file}")
    print(f"Output: {output_file}")
    print(f"Duration: {total_duration}s")
    print(f"Format: {format_type}")

    # Target resolution
    if format_type == 'vertical':
        TARGET_WIDTH = 1080
        TARGET_HEIGHT = 1920
    else: # horizontal
        TARGET_WIDTH = 1920
        TARGET_HEIGHT = 1080
    
    # Calculate duration per image
    fade_duration = 1.0
    # Ensure we have enough duration for fades
    if total_duration < len(image_files) * fade_duration:
        print("Warning: Total duration is too short for the number of images and fade effects.")
    
    clip_duration = (total_duration / len(image_files)) + fade_duration

    clips = []
    
    for img_path in image_files:
        try:
            # 1. Create ImageClip
            clip = ImageClip(img_path).set_duration(clip_duration)
            
            # 2. Resize and Crop
            img_w, img_h = clip.size
            ratio_w = TARGET_WIDTH / img_w
            ratio_h = TARGET_HEIGHT / img_h
            scale_factor = max(ratio_w, ratio_h)
            
            clip = clip.resize(scale_factor)
            
            # Center Crop
            clip = clip.crop(
                x_center=clip.w / 2, 
                y_center=clip.h / 2, 
                width=TARGET_WIDTH, 
                height=TARGET_HEIGHT
            )
            
            # 3. Add Crossfade
            clip = clip.crossfadein(fade_duration)
            
            clips.append(clip)
        except Exception as e:
            print(f"Error processing image {img_path}: {e}")

    if not clips:
        print("No valid clips created.")
        return

    # 4. Combine Clips
    final_video = concatenate_videoclips(clips, method="compose", padding=-fade_duration)

    # 5. Add Audio
    try:
        audio = AudioFileClip(audio_file)
        if audio.duration < total_duration:
            audio = audio.loop(duration=total_duration)
        else:
            audio = audio.subclip(0, total_duration)
            
        final_video = final_video.set_audio(audio)
    except Exception as e:
        print(f"Error processing audio {audio_file}: {e}")
        return
    
    # 6. Trim to exact requested duration
    final_video = final_video.set_duration(total_duration)

    # 7. Write Output
    try:
        final_video.write_videofile(
            output_file, 
            fps=30, 
            codec="libx264", 
            audio_codec="aac",
            logger=None # Suppress moviepy verbose output if needed, or keep it
        )
        print(f"SUCCESS: Video saved to {output_file}")
    except Exception as e:
        print(f"Error writing video file: {e}")
    finally:
        # Cleanup to prevent WinError 6 on Windows
        try:
            final_video.close()
            if 'audio' in locals(): audio.close()
            for clip in clips: clip.close()
        except:
            pass

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="AutoVideoBot Worker")
    parser.add_argument("--images", nargs='+', required=True, help="List of image file paths")
    parser.add_argument("--audio", required=True, help="Path to audio file")
    parser.add_argument("--output", required=True, help="Output video file path")
    parser.add_argument("--duration", type=float, default=15.0, help="Total video duration in seconds")
    parser.add_argument("--format", choices=['vertical', 'horizontal'], default='vertical', help="Video format")

    args = parser.parse_args()
    
    create_video(args.images, args.audio, args.output, args.duration, args.format)
