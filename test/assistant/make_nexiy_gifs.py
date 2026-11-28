"""Nexiy's acts as GIFs for the docs and the website, drawn by the plug-in's own art (NexiyArt.Png) in a live Rhino, so the GIFs
always match what Nexiy really looks like. Writes:
  docs/img/assistant/nexiy-acts.gif   the grid of acts (idle, dance, wave, coffee, sushi, onigiri, typing, reading, thinking, party,
                                      cry, sleep, cool, look), 1050 x 330, 70 frames (4.2 s: the onigiri act; the others loop in it)
  docs/img/assistant/nexiy-<act>.gif  one act, 140 x 150 (typing, sushi, onigiri, thinking, party, cry, dance)
usage: python test/assistant/make_nexiy_gifs.py [out dir]   (needs Rhino with NextraRhinoGh running)"""
import json, os, sys, tempfile
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402
from PIL import Image, ImageDraw, ImageFont  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "..", "..", "docs", "img", "assistant")
FRAMES, MS = 30, 60                       # 1.8 s loop
BG = (238, 243, 234)
ACTS = ["idle", "dance", "wave", "coffee", "sushi", "onigiri", "typing", "reading", "thinking", "party", "cry", "sleep", "cool", "look"]
SINGLE = ["typing", "sushi", "onigiri", "thinking", "party", "cry", "dance"]
LONG = {"onigiri": 70}                    # frames of acts longer than the 1.8 s loop (onigiri: 4.2 s)

# one frame of one act: the same formulas as StatusDot.Look / Apply (sec = seconds into the 1.8 s loop, t = 0..1)
CS = r'''
var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var LookT = asm.GetType("Nextra.Host.NexiyLook"); var ArtT = asm.GetType("Nextra.Host.NexiyArt");
var FaceT = asm.GetType("Nextra.Host.NexiyFace"); var PropT = asm.GetType("Nextra.Host.NexiyProp");
var png = ArtT.GetMethod("Png", BF);
object Col(string n) => ArtT.GetField(n, BF).GetValue(null);
string dir = (string)AppDomain.CurrentDomain.GetData("nextra.args"); dir = System.Text.Json.JsonDocument.Parse(dir).RootElement.GetProperty("dir").GetString();
string[] acts = { ACTS };
int N = FRAMES, size = SIZE;
foreach (var act in acts)
  for (int i = 0; i < N; i++)
  {
    double t = (double)i / N, sec = t * 1.8, w = sec * Math.PI * 2 / 1.8;
    var k = Activator.CreateInstance(LookT, true);
    void F(string n, object v) => LookT.GetField(n, BF).SetValue(k, v);
    object Face(string n) => Enum.Parse(FaceT, n); object Prop(string n) => Enum.Parse(PropT, n);
    F("Phase", sec);
    switch (act)
    {
      case "idle": if (sec > 0.9 && sec < 1.02) F("Face", Face("Blink")); break;
      case "dance": F("ArmL", (float)(Math.Max(0, Math.Sin(w * 2)) * 10)); F("ArmR", (float)(Math.Max(0, -Math.Sin(w * 2)) * 10));
                    F("LegL", (float)(Math.Max(0, Math.Sin(w * 2)) * 4)); F("LegR", (float)(Math.Max(0, -Math.Sin(w * 2)) * 4)); F("Dy", -(float)Math.Abs(Math.Sin(w * 2)) * 4); break;
      case "wave": F("ArmR", (sec * 4) % 1 < .5 ? 14f : 10f); F("EyesDx", 2f); break;
      case "coffee": F("Prop", Prop("Cup")); F("Phase", t); break;
      case "sushi": F("Prop", Prop("Snack")); F("Face", Face("Eat")); F("Phase", t * 2); F("Dy", -(float)Math.Abs(Math.Sin(sec * 9)) * 1.5f); break;
      case "typing": F("Prop", Prop("Laptop")); break;
      case "reading": F("Prop", Prop("Glasses")); F("EyesDx", (float)(2.5 * Math.Sin(w))); break;
      case "thinking": F("Body", Col("Purple")); F("Prop", Prop("Cup")); F("ThinkDots", true); F("DotsLit", (sec * 2.2) % 1 < .5); F("Phase", t); break;
      case "party": F("Prop", Prop("Confetti")); F("Dy", (float)(-12 * Math.Abs(Math.Sin(Math.PI * t * 3)))); F("ArmL", 12f); F("ArmR", 12f); break;
      case "cry": F("Body", Col("Red")); F("Face", Face("Cry")); F("Dx", (float)(1.5 * Math.Sin(sec * 30))); break;
      case "sleep": F("Body", Col("Amber")); F("Face", Face("Asleep")); F("Zzz", true); F("Phase", t); break;
      case "cool": F("Prop", Prop("Sunglasses")); F("Dy", -(float)Math.Abs(Math.Sin(w)) * 2); break;
      case "look": F("EyesDx", sec % 1.8 < 0.9 ? 3f : -3f); F("Flip", sec % 1.8 >= 0.9); break;
      case "onigiri": F("Prop", Prop("Onigiri")); F("Phase", t); if (t >= .55) F("Face", Face("Eat")); else F("Dy", (float)(Math.Abs(Math.Sin(t / .55 * Math.PI * 3)) * 1.2)); break;
    }
    var bytes = (byte[])png.Invoke(null, new object[] { size, k });
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, act + "_" + i.ToString("00") + ".png"), bytes);
  }
Console.WriteLine("frames written");
'''


def render(size, acts, folder, frames=FRAMES):
    code = CS.replace("{ ACTS }", "{ " + ", ".join(json.dumps(a) for a in acts) + " }").replace("FRAMES", str(frames)).replace("SIZE", str(size))
    res = nx.call("run", {"lang": "cs", "code": code, "args": {"dir": folder}, "label": "nexiy gifs", "quiet": True}, log=False)[0]
    if not res.get("ok"):
        raise RuntimeError(res.get("text", "")[:800])


def frame(folder, act, i):
    return Image.open(os.path.join(folder, f"{act}_{i:02d}.png")).convert("RGBA")


def save(frames, path):
    pal = [f.convert("RGB").quantize(colors=96, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for f in frames]
    pal[0].save(path, save_all=True, append_images=pal[1:], duration=MS, loop=0, disposal=1, optimize=False)
    print(path, os.path.getsize(path) // 1024, "KB")


def main():
    os.makedirs(OUT, exist_ok=True)
    big = tempfile.mkdtemp(prefix="nexiy_")
    render(80, [a for a in ACTS if a not in LONG], big)
    for a, n in LONG.items():
        render(80, [a], big, n)
    count = lambda a: LONG.get(a, FRAMES)
    font = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 15)
    cw, ch, cols = 150, 165, 7
    grid = []
    for i in range(max(LONG.values())):
        img = Image.new("RGBA", (cw * cols, ch * 2), BG + (255,))
        d = ImageDraw.Draw(img)
        for n, act in enumerate(ACTS):
            x0, y0 = (n % cols) * cw, (n // cols) * ch
            f = frame(big, act, i % count(act))
            img.alpha_composite(f, (x0 + (cw - f.width) // 2, y0 + 8))
            tw = d.textlength(act, font=font)
            d.text((x0 + (cw - tw) / 2, y0 + ch - 30), act, fill=(70, 72, 68), font=font)
        grid.append(img)
    save(grid, os.path.join(OUT, "nexiy-acts.gif"))
    for act in SINGLE:
        frames = []
        for i in range(count(act)):
            img = Image.new("RGBA", (140, 150), BG + (255,))
            f = frame(big, act, i)
            img.alpha_composite(f, ((140 - f.width) // 2, (150 - f.height) // 2 + 4))
            frames.append(img)
        save(frames, os.path.join(OUT, f"nexiy-{act}.gif"))


if __name__ == "__main__":
    main()
