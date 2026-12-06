"""Offscreen rendering helpers (stills and GIFs) for the MuJoCo model."""
import mujoco
import numpy as np
from PIL import Image


def camera(lookat=(0.0, 0.6, 0.35), distance=3.2, azimuth=135.0, elevation=-22.0):
    cam = mujoco.MjvCamera()
    cam.type = mujoco.mjtCamera.mjCAMERA_FREE
    cam.lookat[:] = lookat
    cam.distance, cam.azimuth, cam.elevation = distance, azimuth, elevation
    return cam


class Recorder:
    def __init__(self, model, width=560, height=315, cam=None):
        self.r = mujoco.Renderer(model, height=height, width=width)
        self.cam = cam or camera()
        self.opt = mujoco.MjvOption()
        self.opt.geomgroup[3] = 0                 # hide the hold walls (group 3) so the camera can see in
        self.frames = []

    def snap(self, data):
        self.r.update_scene(data, camera=self.cam, scene_option=self.opt)
        img = Image.fromarray(self.r.render())
        self.frames.append(img)
        return img

    def save_gif(self, path, ms=50):
        pal = [f.convert("P", palette=Image.ADAPTIVE, colors=128) for f in self.frames]
        pal[0].save(path, save_all=True, append_images=pal[1:], duration=ms, loop=0, optimize=True)
        return path
