"""Compare projectile staging allocation outside Unity, using actual mesh-building code."""
from pathlib import Path
import os, re, shutil, subprocess, sys, tempfile

here = Path(__file__).resolve().parent
repo = here.parents[2]
combat = Path("Assets/_Game/Scripts/Combat")

def source(revision, file):
    path = combat / file
    if revision == "WORKTREE":
        return (repo / path).read_text(encoding="utf-8")
    sha = subprocess.check_output(["git","-C",str(repo),"rev-parse","--verify",revision+"^{commit}"], text=True).strip()
    return subprocess.check_output(["git","-C",str(repo),"show",f"{sha}:{path.as_posix()}"]).decode("utf-8")

def extract(revision, f):
    s = source(revision, "CombatProjectile.cs")
    hostile = source(revision, "CombatProjectile.HostileEffects.cs")
    head='using System.Collections.Generic; using UnityEngine;\nnamespace FamilyPortrait.Combat { sealed partial class CombatProjectile {\n'
    setup='''private enum Motion { Flight, Impact, Surge }
    private const float ImpactTime = .32f;
    private const float SurgeTime = .85f;
    private Motion motion;
    private readonly Mesh mesh = new();
    private Light surgeGlow;
    private Vector3 castPosition;
    private float shotHeight, muzzleLift, arcHeight;
    private static Color Ink(Color color,float alpha)=>new(color.r,color.g,color.b,alpha);
    private float size, travel, phase, range, glowPeak;
    private bool hostile, overloaded, distorted, subPulse, hitBody, admitImpactFlash;
    private bool secondaryEmitter, expansionExtra, balancedBodyContact, defeatAccent;
    private ProjectilePool pool;
    private bool ReducedFlashes => AccessibilitySettings.FlashIntensity < .65f;
    private float drawnFlash, drawnDensity, drawnContrast;
    private AccessibilityColorMode drawnPalette;
    private HostileShot hostileStyle;
    public void Frame(int kind, int mode, float time, bool balance=false, bool kill=false){
       balancedBodyContact=balance; defeatAccent=kill;
       phase=time; range=8f; travel=1.1f+time*5f; size=.41f;
       hostile=kind<6;
       hostileStyle=(HostileShot)(kind%6);
       shotHeight=.78f; muzzleLift=.25f; arcHeight=(kind%3)*.10f; castPosition=Vector3.up*HostileHeight(travel);
       distorted=kind%2==0;
       overloaded=kind%3==0;
       subPulse=kind%4==0;
       admitImpactFlash=!distorted;
       hitBody=overloaded;
       motion=(Motion)mode;
       Draw();
    }
    public static bool NewAccent => ''' + str('private void DrawDefeatAccent(' in s).lower() + ''';
    public int V=>vertices.Count;
    public int I=>triangles.Count;
    public int VertexCapacity=>vertices.Capacity;
    public int IndexCapacity=>triangles.Capacity;
    public int Hash=>mesh.Hash;
    '''
    lists=s[s.index('        // A draw fills') if 'internal sealed class DrawingBuffer' in s else s.index('        private readonly List<Vector3> vertices'):s.index('        private Mesh mesh;')]
    if 'internal sealed class DrawingBuffer' in lists:
        setup+='internal CombatProjectile(DrawingBuffer shared) { drawBuffer=shared; }'
    else:
        setup+='public sealed class DrawingBuffer {} internal CombatProjectile(DrawingBuffer shared) {}'
    height=s[s.index('        private float HostileHeight('):s.index('        private bool FindContact(')]
    draw=s[s.index('        private void Draw()'):s.index('        private void OnDisable()')]
    draw=draw.replace('            using var sample = MeshSample.Auto();\n','')
    hostile = hostile[hostile.index('namespace'):]
    if 'private void DrawDeadPixels' in hostile:
        # Draw frozen shots, but do not compile engine time or pooled GameObject state.
        start = hostile.index('        private float deadPixelsSince')
        end = hostile.index('        private void DrawDeadPixels')
        hostile = hostile[:start] + '        private float deadPixelsUntil; private int deadPixelsFrame;\n' + hostile[end:]
    (f/'Geometry.cs').write_text(head+setup+lists+height+draw+'}\n}\n'+hostile)

if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        raise SystemExit("Usage: python compare.py <before revision> [<after revision>|WORKTREE]")
    outputs = []
    for revision in (sys.argv[1], sys.argv[2] if len(sys.argv) == 3 else "WORKTREE"):
        with tempfile.TemporaryDirectory(prefix="fp-projectile-staging-") as directory:
            folder = Path(directory)
            for name in ("Probe.csproj", "NuGet.Config", "Program.cs"):
                shutil.copyfile(here / name, folder / name)
            extract(revision, folder)
            sdk = os.getenv("DOTNET", "dotnet")
            probe = subprocess.run([sdk, "run", "--project", str(folder / "Probe.csproj"), "-c", "Release", "-p:DisableTransitiveFrameworkReferenceDownloads=true"],
                      env={**os.environ, "DOTNET_TieredCompilation":"0", "DOTNET_NOLOGO":"1", "DOTNET_CLI_HOME":str(folder)}, capture_output=True, text=True)
            if probe.returncode:
                raise SystemExit(probe.stdout + probe.stderr)
            output = probe.stdout
            print(revision, output, sep=":\n")
            outputs.append(re.search(r"checksum (-?\d+), V=(\d+) I=(\d+)", output).groups())
    if outputs[0] != outputs[1]:
        raise SystemExit("Geometry stream differs from baseline")
